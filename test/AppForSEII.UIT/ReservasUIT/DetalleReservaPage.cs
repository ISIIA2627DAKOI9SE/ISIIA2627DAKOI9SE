namespace AppForSEII.UIT.ReservasUIT;

internal sealed record DatosDetalleVisible(string Cliente, string Direccion, string MetodoPago);

internal sealed record LineaDetalleVisible(ImpresoraVisible Impresora, string Duracion, decimal Subtotal);

internal sealed class DetalleReservaPage(IWebDriver driver, ITestOutputHelper output)
    : ReservaPageObject(driver, output)
{
    internal DatosDetalleVisible LeerFacturacion()
    {
        var datos = Visible(By.Id("datos-reserva")).FindElements(By.TagName("dd"));
        return new DatosDetalleVisible(datos[1].Text, datos[2].Text, datos[3].Text);
    }

    internal LineaDetalleVisible[] LeerImpresoras() =>
        Visible(By.Id("tabla-detalle-reserva")).FindElements(By.CssSelector("tbody tr"))
            .Select(fila =>
            {
                var celdas = fila.FindElements(By.TagName("td"));
                var impresora = new ImpresoraVisible(celdas[0].Text, celdas[1].Text, celdas[2].Text,
                    celdas[3].Text, Importe(celdas[5].Text), Importe(celdas[6].Text));
                return new LineaDetalleVisible(impresora, celdas[4].Text, Importe(celdas[7].Text));
            }).ToArray();

    internal decimal Total() => Importe(Visible(By.Id("total-reserva")).Text);

    internal string Ruta() => new Uri(_driver.Url).AbsolutePath;
}