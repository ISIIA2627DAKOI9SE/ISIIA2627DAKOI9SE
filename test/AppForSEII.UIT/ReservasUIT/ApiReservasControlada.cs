using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AppForSEII.UIT.ReservasUIT;

internal sealed class ApiReservasControlada(WebApplication app) : IAsyncDisposable
{
    private static readonly object[] Impresoras =
    [
        new
        {
            id = 1, nombre = "Prusa MK4", modelo = "MK4", tipo = "Filamento",
            descripcion = "Impresora 3D de filamento para reservas",
            precioKilovatioHora = 0.25m, precioReserva = 8m
        },
        new
        {
            id = 2, nombre = "Elegoo Mars", modelo = "Mars 4", tipo = "Resina",
            descripcion = "Impresora 3D de resina para piezas de alta precisión",
            precioKilovatioHora = 0.30m, precioReserva = 10m
        }
    ];

    private int cantidad;
    private readonly TaskCompletionSource<int[]> rechazo =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal Task<int[]> ImpresorasRechazadas => rechazo.Task;

    internal static async Task<ApiReservasControlada> IniciarAsync(bool catalogoVacio)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        var app = builder.Build();
        app.Urls.Add("http://127.0.0.1:5181");

        var api = new ApiReservasControlada(app) { cantidad = catalogoVacio ? 0 : Impresoras.Length };
        app.MapGet("/api/Impresoras/GetImpresorasParaReserva",
            () => Results.Json(Impresoras.Take(Volatile.Read(ref api.cantidad)).ToArray()));
        app.MapPost("/api/Reservas/CreateReserva", api.RechazarSiFaltaImpresora);
        try
        {
            await app.StartAsync();
            return api;
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    internal void RetirarElegoo() => Volatile.Write(ref cantidad, 1);

    private IResult RechazarSiFaltaImpresora(JsonElement solicitud)
    {
        var ids = solicitud.GetProperty("lineasReserva").EnumerateArray()
            .Select(linea => linea.GetProperty("impresora3DId").GetInt32()).ToArray();

        var ausentes = ids.Where(id => id < 1 || id > Volatile.Read(ref cantidad)).ToArray();
        if (ausentes.Length == 0)
            return Results.Problem("Esta API de prueba solo acepta el escenario de impresora desaparecida.");

        rechazo.TrySetResult(ausentes);
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["LineasReserva"] = ausentes.Select(id => $"La impresora con identificador {id} ya no existe.")
                .ToArray()
        });
    }

    public ValueTask DisposeAsync() => app.DisposeAsync();
}