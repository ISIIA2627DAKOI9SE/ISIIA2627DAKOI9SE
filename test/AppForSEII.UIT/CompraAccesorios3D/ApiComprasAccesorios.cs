using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AppForSEII.UIT.ComprasAccesoriosUIT;

/// API de prueba (puerto 5181) que devuelve un catálogo sin accesorios con stock.
/// Se usa solo en el FA 2.1, porque con la API real siempre hay accesorios disponibles.
/// La Web "controlada" (puerto 5175) debe apuntar a esta API.
internal sealed class ApiAccesoriosSinStock(WebApplication app) : IAsyncDisposable
{
    internal static async Task<ApiAccesoriosSinStock> IniciarAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        var app = builder.Build();
        app.Urls.Add("http://127.0.0.1:5181");
        app.MapGet("/api/Accesorios/GetAccesoriosParaCompra", () => Results.Json(Array.Empty<object>()));

        try
        {
            await app.StartAsync();
            return new ApiAccesoriosSinStock(app);
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    public ValueTask DisposeAsync() => app.DisposeAsync();
}

/// Acceso directo a la API real para simular que otro cliente compra unidades
/// mientras el usuario está en la confirmación (FA 7.3).
internal static class ApiRealComprasAccesorios
{
    private static Uri UrlApi =>
        new(Environment.GetEnvironmentVariable("COMPRAS_UI_API_URL") ?? "http://localhost:5180/");

    internal static async Task ComprarAsync(string clienteId, int accesorioId, int cantidad)
    {
        using var http = new HttpClient { BaseAddress = UrlApi };
        var compra = new
        {
            clienteId,
            nombreCliente = "Elena",
            apellidosCliente = "Navarro Martínez",
            direccionEnvio = "Calle Ancha 5, Albacete",
            numeroTelefono = "600000000",
            metodoPago = "PayPal",
            lineasCompraAccesorio = new[] { new { accesorioId, cantidad } }
        };

        var respuesta = await http.PostAsJsonAsync("api/ComprasAccesorios/CreateCompraAccesorio", compra);
        Assert.True(respuesta.IsSuccessStatusCode,
            $"No se pudo preparar el FA 7.3: {(int)respuesta.StatusCode} {await respuesta.Content.ReadAsStringAsync()}");
    }
}
