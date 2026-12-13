using System.Globalization;
using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReservarImpresoras3D;

public record DatosFacturacionVisible(string Nombre, string Apellidos, string Direccion, string MetodoPago);

// Página de confirmación de la reserva: pasos 5 y 6 del caso de uso.
public class CrearReserva_PO : PageObject
{
    private readonly By _nombre = By.Id("nombre-cliente");
    private readonly By _apellidos = By.Id("apellidos-cliente");
    private readonly By _direccion = By.Id("direccion-facturacion");
    private readonly By _metodoPago = By.Id("metodo-pago");
    private readonly By _total = By.Id("total-confirmar-reserva");
    private readonly By _confirmar = By.Id("confirmar-reserva");
    private readonly By _modificarSeleccion = By.Id("modificar-seleccion");

    public CrearReserva_PO(IWebDriver driver, ITestOutputHelper output) : base(driver, output)
    {
    }

    public void RellenarDatos(DatosFacturacionVisible datos)
    {
        Escribir(_nombre, datos.Nombre);
        Escribir(_apellidos, datos.Apellidos);
        Escribir(_direccion, datos.Direccion);
        Esperar(d =>
        {
            new SelectElement(d.FindElement(_metodoPago)).SelectByValue(datos.MetodoPago);
            return true;
        });
    }

    public DatosFacturacionVisible LeerDatos() =>
        new(Valor(_nombre), Valor(_apellidos), Valor(_direccion), Valor(_metodoPago));

    public string ErrorDelCampo(string idCampo)
    {
        var error = By.CssSelector($"#{idCampo} ~ .validation-message");
        return Esperar(d => d.FindElement(error).Text);
    }

    public string[] DuracionesDisponibles(string impresora) =>
        Esperar(_ => SelectorDuracion(impresora).Options.Select(opcion => opcion.Text).ToArray());

    public void CambiarDuracion(string impresora, string duracion, decimal totalEsperado)
    {
        Esperar(_ =>
        {
            SelectorDuracion(impresora).SelectByText(duracion);
            return true;
        });
        Esperar(d => Importe(d.FindElement(_total).Text) == totalEsperado);
    }

    public string DuracionDe(string impresora) => Esperar(_ => SelectorDuracion(impresora).SelectedOption.Text);

    public decimal Total()
    {
        return (decimal)Esperar<object?>(d => Importe(d.FindElement(_total).Text))!;
    }

    public void ModificarSeleccion() => Pulsar(_modificarSeleccion);

    public void Confirmar() => Pulsar(_confirmar);

    public bool EstaEnConfirmacion() => new Uri(_driver.Url).AbsolutePath == "/reservas/crear";

    private void Escribir(By selector, string valor)
    {
        WaitForBeingVisible(selector);
        Esperar(d =>
        {
            var campo = d.FindElement(selector);
            campo.Clear();
            if (valor.Length > 0)
                campo.SendKeys(valor);
            return true;
        });
    }

    private string Valor(By selector)
    {
        return Esperar(d => d.FindElement(selector).GetDomProperty("value") ?? "");
    }

    private SelectElement SelectorDuracion(string impresora)
    {
        var selector = By.XPath(
            $"//table[@id='tabla-confirmar-reserva']//tr[td[1][normalize-space(.)='{impresora}']]//select");
        WaitForBeingVisible(selector);
        return new SelectElement(_driver.FindElement(selector));
    }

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
