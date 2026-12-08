namespace AppForSEII.UIT.ReservasUIT;

internal sealed record DatosFacturacionVisible(string Nombre, string Apellidos, string Direccion, string MetodoPago);

internal sealed class ConfirmarReservaPage(IWebDriver driver, ITestOutputHelper output)
    : ReservaPageObject(driver, output)
{
    private static readonly By Nombre = By.Id("nombre-cliente");
    private static readonly By Apellidos = By.Id("apellidos-cliente");
    private static readonly By Direccion = By.Id("direccion-facturacion");
    private static readonly By MetodoPago = By.Id("metodo-pago");
    private static readonly By TotalReserva = By.Id("total-confirmar-reserva");

    internal void Rellenar(DatosFacturacionVisible datos)
    {
        Escribir(Nombre, datos.Nombre);
        Escribir(Apellidos, datos.Apellidos);
        Escribir(Direccion, datos.Direccion);
        new SelectElement(Visible(MetodoPago)).SelectByValue(datos.MetodoPago);
    }

    internal DatosFacturacionVisible LeerFacturacion() =>
        new(Valor(Nombre), Valor(Apellidos), Valor(Direccion), Valor(MetodoPago));

    internal string ErrorDelCampo(string id) =>
        Visible(By.CssSelector($"#{id} ~ .validation-message")).Text;

    internal string[] DuracionesDisponibles(string impresora) =>
        SelectorDuracion(impresora).Options.Select(opcion => opcion.Text).ToArray();

    internal void CambiarDuracion(string impresora, string duracion) =>
        SelectorDuracion(impresora).SelectByText(duracion);

    internal string DuracionDe(string impresora) => SelectorDuracion(impresora).SelectedOption.Text;

    internal void EsperarTotal(decimal total) =>
        Esperar(_driver, driver => Importe(driver.FindElement(TotalReserva).Text) == total);

    internal decimal Total() => Importe(Visible(TotalReserva).Text);

    internal decimal SubtotalDe(string impresora) =>
        Importe(Visible(By.XPath($"{Fila(impresora)}/td[last()]")).Text);

    internal void ModificarSeleccion() => Pulsar(By.Id("modificar-seleccion"));

    internal void Confirmar() => Pulsar(By.Id("confirmar-reserva"));

    internal bool EstaEnConfirmacion() => new Uri(_driver.Url).AbsolutePath == "/reservas/crear";

    private string Valor(By selector) => Visible(selector).GetDomProperty("value") ?? "";

    private SelectElement SelectorDuracion(string impresora) =>
        new(Visible(By.XPath($"{Fila(impresora)}//select")));

    private static string Fila(string impresora) =>
        $"//table[@id='tabla-confirmar-reserva']//tr[td[1][normalize-space(.)='{impresora}']]";
}