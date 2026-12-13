using System.Globalization;
using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReservarImpresoras3D;

public record ImpresoraVisible(string Nombre, string Modelo, string Tipo,
    string Descripcion, decimal PrecioHora, decimal PrecioReserva);

public record LineaCarritoVisible(string Impresora, string Duracion, decimal Subtotal);

// Página de selección de impresoras: pasos 1 a 4 del caso de uso.
public class SeleccionarImpresoras_PO : PageObject
{
    private readonly By _menuReservar = By.CssSelector("a[href='reservas/seleccionar']");
    private readonly By _filtroNombre = By.Id("filtro-nombre");
    private readonly By _filtroTipo = By.Id("filtro-tipo");
    private readonly By _buscar = By.Id("buscar-impresoras");
    private readonly By _filasCatalogo = By.CssSelector("#tabla-impresoras tbody tr");
    private readonly By _filasCarrito = By.CssSelector("#tabla-carrito tbody tr");
    private readonly By _sinResultados = By.Id("catalogo-sin-resultados");
    private readonly By _total = By.Id("total-carrito");
    private readonly By _reservar = By.Id("continuar-reserva");

    public SeleccionarImpresoras_PO(IWebDriver driver, ITestOutputHelper output) : base(driver, output)
    {
    }

    public void AbrirDesdeMenu()
    {
        Pulsar(_menuReservar);
        WaitForBeingVisible(_filtroNombre);
    }

    public void Filtrar(string nombre, string tipo)
    {
        // El nombre se actualiza en cada tecla (oninput): se repite hasta que Blazor conserva el texto completo.
        Esperar(d =>
        {
            var campo = d.FindElement(_filtroNombre);
            if (campo.GetDomProperty("value") == nombre)
                return true;
            campo.Clear();
            campo.SendKeys(nombre);
            return false;
        });
        Esperar(d =>
        {
            var selector = new SelectElement(d.FindElement(_filtroTipo));
            if (selector.SelectedOption.Text == tipo)
                return true;
            selector.SelectByText(tipo);
            return false;
        });
        Pulsar(_buscar);
    }

    public ImpresoraVisible[] LeerCatalogo(int cantidadEsperada)
    {
        if (cantidadEsperada == 0)
        {
            WaitForBeingVisible(_sinResultados);
            return [];
        }

        // Se lee dentro de la espera: si Blazor vuelve a pintar la tabla a mitad de lectura, se reintenta.
        return Esperar<ImpresoraVisible[]?>(d =>
        {
            var filas = d.FindElements(_filasCatalogo);
            if (filas.Count != cantidadEsperada)
                return null;
            return filas.Select(fila =>
            {
                var celdas = fila.FindElements(By.TagName("td"));
                return new ImpresoraVisible(celdas[0].Text, celdas[1].Text, celdas[2].Text, celdas[3].Text,
                    Importe(celdas[4].Text), Importe(celdas[5].Text));
            }).ToArray();
        })!;
    }

    public bool MuestraAvisoSinImpresoras()
    {
        WaitForBeingVisible(_sinResultados);
        return _driver.FindElement(_sinResultados).Displayed;
    }

    public void Anadir(string impresora) => Pulsar(BotonDeImpresora("tabla-impresoras", impresora));

    public void Quitar(string impresora) => Pulsar(BotonDeImpresora("tabla-carrito", impresora));

    public LineaCarritoVisible[] LeerCarrito(int cantidadEsperada)
    {
        return Esperar<LineaCarritoVisible[]?>(d =>
        {
            var filas = d.FindElements(_filasCarrito);
            if (filas.Count != cantidadEsperada)
                return null;
            return filas.Select(fila =>
            {
                var celdas = fila.FindElements(By.TagName("td"));
                return new LineaCarritoVisible(celdas[0].Text, celdas[1].Text, Importe(celdas[2].Text));
            }).ToArray();
        })!;
    }

    public decimal Total()
    {
        return (decimal)Esperar<object?>(d => Importe(d.FindElement(_total).Text))!;
    }

    public bool BotonReservarActivo()
    {
        return (bool)Esperar<object?>(d => d.FindElement(_reservar).Enabled)!;
    }

    public void Reservar() => Pulsar(_reservar);

    private static By BotonDeImpresora(string tabla, string impresora) =>
        By.XPath($"//table[@id='{tabla}']//tr[td[1][normalize-space(.)='{impresora}']]//button");

    // Espera de hasta 30 s que reintenta si Blazor sustituye el elemento mientras se usa.
    private T Esperar<T>(Func<IWebDriver, T> condicion)
    {
        var espera = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
        espera.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException),
            typeof(ElementClickInterceptedException), typeof(FormatException));
        return espera.Until(condicion);
    }

    private void Pulsar(By selector) => Esperar(d =>
    {
        var elemento = d.FindElement(selector);
        if (!elemento.Displayed || !elemento.Enabled)
            return false;
        ((IJavaScriptExecutor)d).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", elemento);
        elemento.Click();
        return true;
    });

    private static decimal Importe(string texto) =>
        decimal.Parse(texto.Split(':')[^1].Replace("€", "").Trim().Replace(',', '.'), CultureInfo.InvariantCulture);
}
