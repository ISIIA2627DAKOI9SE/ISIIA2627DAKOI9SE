using System.Globalization;
using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReservarImpresoras3D;

public record DatosDetalleVisible(string Cliente, string Direccion, string MetodoPago);

public record LineaDetalleVisible(ImpresoraVisible Impresora, string Duracion, decimal Subtotal);

// Página de detalle de la reserva: paso 7 del caso de uso.
public class DetalleReserva_PO : PageObject
{
    private readonly By _datos = By.Id("datos-reserva");
    private readonly By _tabla = By.Id("tabla-detalle-reserva");
    private readonly By _total = By.Id("total-reserva");

    public DetalleReserva_PO(IWebDriver driver, ITestOutputHelper output) : base(driver, output)
    {
    }

    public DatosDetalleVisible LeerDatos()
    {
        return Esperar(d =>
        {
            var datos = d.FindElement(_datos).FindElements(By.TagName("dd"));
            return new DatosDetalleVisible(datos[1].Text, datos[2].Text, datos[3].Text);
        });
    }

    // Las líneas se devuelven ordenadas por nombre para poder compararlas con la lista esperada.
    public List<LineaDetalleVisible> LeerImpresoras()
    {
        return Esperar(d => d.FindElement(_tabla).FindElements(By.CssSelector("tbody tr"))
            .Select(fila =>
            {
                var celdas = fila.FindElements(By.TagName("td"));
                var impresora = new ImpresoraVisible(celdas[0].Text, celdas[1].Text, celdas[2].Text,
                    celdas[3].Text, Importe(celdas[5].Text), Importe(celdas[6].Text));
                return new LineaDetalleVisible(impresora, celdas[4].Text, Importe(celdas[7].Text));
            })
            .OrderBy(linea => linea.Impresora.Nombre)
            .ToList());
    }

    public decimal Total()
    {
        return (decimal)Esperar<object?>(d => Importe(d.FindElement(_total).Text))!;
    }

    // Espera de hasta 30 s que reintenta si Blazor sustituye el elemento mientras se lee.
    private T Esperar<T>(Func<IWebDriver, T> condicion)
    {
        var espera = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
        espera.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException),
            typeof(ArgumentOutOfRangeException), typeof(FormatException));
        return espera.Until(condicion);
    }

    private static decimal Importe(string texto) =>
        decimal.Parse(texto.Split(':')[^1].Replace("€", "").Trim().Replace(',', '.'), CultureInfo.InvariantCulture);
}
