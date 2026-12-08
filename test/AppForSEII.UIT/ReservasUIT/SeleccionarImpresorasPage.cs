namespace AppForSEII.UIT.ReservasUIT;

internal sealed record ImpresoraVisible(string Nombre, string Modelo, string Tipo,
    string Descripcion, decimal PrecioHora, decimal PrecioReserva);

internal sealed record LineaCarritoVisible(string Impresora, string Duracion, decimal Subtotal);

internal sealed class SeleccionarImpresorasPage(IWebDriver driver, ITestOutputHelper output)
    : ReservaPageObject(driver, output)
{
    private static readonly By Continuar = By.Id("continuar-reserva");
    private static readonly By FilasCatalogo = By.CssSelector("#tabla-impresoras tbody tr");
    private static readonly By FilasCarrito = By.CssSelector("#tabla-carrito tbody tr");

    internal void AbrirDesdeMenu() => Pulsar(By.CssSelector("a[href='reservas/seleccionar']"));

    internal void Buscar(string nombre, string tipo)
    {
        Escribir(By.Id("filtro-nombre"), nombre);
        new SelectElement(Visible(By.Id("filtro-tipo"))).SelectByText(tipo);
        Pulsar(By.Id("buscar-impresoras"));
    }

    internal ImpresoraVisible[] LeerCatalogo(int cantidadEsperada)
    {
        if (cantidadEsperada == 0)
            Visible(By.Id("catalogo-sin-resultados"));
        else
            Esperar(_driver, driver => driver.FindElements(FilasCatalogo).Count == cantidadEsperada);

        return _driver.FindElements(FilasCatalogo).Select(fila =>
        {
            var celdas = fila.FindElements(By.TagName("td"));
            return new ImpresoraVisible(celdas[0].Text, celdas[1].Text, celdas[2].Text, celdas[3].Text,
                Importe(celdas[4].Text), Importe(celdas[5].Text));
        }).ToArray();
    }

    internal void Anadir(string impresora) => Pulsar(BotonDeImpresora("tabla-impresoras", impresora));

    internal void Quitar(string impresora) => Pulsar(BotonDeImpresora("tabla-carrito", impresora));

    internal LineaCarritoVisible[] LeerCarrito(int cantidadEsperada)
    {
        Esperar(_driver, driver => driver.FindElements(FilasCarrito).Count == cantidadEsperada);
        return _driver.FindElements(FilasCarrito).Select(fila =>
        {
            var celdas = fila.FindElements(By.TagName("td"));
            return new LineaCarritoVisible(celdas[0].Text, celdas[1].Text, Importe(celdas[2].Text));
        }).ToArray();
    }

    internal string AvisoDeImpresorasRetiradas() =>
        Visible(By.Id("aviso-impresoras-no-disponibles")).Text;

    internal bool PuedeContinuar() => Visible(Continuar).Enabled;

    internal decimal Total() => Importe(Visible(By.Id("total-carrito")).Text);

    internal void Reservar() => Pulsar(Continuar);

    private static By BotonDeImpresora(string tabla, string impresora) =>
        By.XPath($"//table[@id='{tabla}']//tr[td[1][normalize-space(.)='{impresora}']]//button");
}