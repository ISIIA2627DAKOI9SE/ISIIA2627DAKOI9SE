using System.Net.Http.Json;

namespace AppForSEII.UIT.ComprasAccesoriosUIT;

/// Acceso directo a la API real para simular que otro cliente compra unidades
/// mientras el usuario está en la confirmación (FA 7.3).
internal static class ApiRealComprasAccesorios
{
    private static Uri UrlApi =>
        new("http://localhost:5180/");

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
