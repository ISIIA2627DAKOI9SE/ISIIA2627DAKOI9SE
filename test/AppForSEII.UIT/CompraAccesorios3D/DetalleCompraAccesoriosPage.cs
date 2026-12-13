namespace AppForSEII.UIT.ComprasAccesoriosUIT;

/// Datos del cliente que muestra el detalle.
internal sealed record DatosDetalleVisible(string Nombre, string Apellidos, string DireccionEnvio,
    string Telefono, string MetodoPago);

/// Page Object de la página de detalle de la compra 
internal sealed class DetalleCompraAccesoriosPage(IWebDriver driver, ITestOutputHelper output)
    : CompraAccesoriosPageObject(driver, output)
{
    internal DatosDetalleVisible LeerDatos()
    {
        Visible(By.Id("datos-compra"));
        return new DatosDetalleVisible(Texto("detalle-nombre"), Texto("detalle-apellidos"),
            Texto("detalle-direccion"), Texto("detalle-telefono"), Texto("detalle-metodo-pago"));
    }

    internal string Fecha() => Texto("detalle-fecha");

    internal LineaCompraVisible[] LeerLineas() =>
        Visible(By.Id("tabla-detalle-compra")).FindElements(By.CssSelector("tbody tr"))
            .Select(fila =>
            {
                var celdas = fila.FindElements(By.TagName("td"));
                return new LineaCompraVisible(celdas[0].Text, celdas[1].Text, celdas[2].Text,
                    int.Parse(celdas[3].Text), Importe(celdas[4].Text), Importe(celdas[5].Text));
            }).ToArray();

    internal decimal Total() => Importe(Visible(By.Id("total-compra")).Text);

    internal string Ruta() => Ruta(_driver);

    private string Texto(string id) => Visible(By.Id(id)).Text;
}
