namespace AppForSEII.UIT.ComprasAccesoriosUIT;

/// Datos del formulario del paso 5. MetodoPago es el value del select,
internal sealed record DatosCompraVisible(string Nombre, string Apellidos, string DireccionEnvio,
    string Telefono, string MetodoPago);

/// Línea de compra con todas sus columnas (confirmación y detalle).
internal sealed record LineaCompraVisible(string Nombre, string Categoria, string Compatibilidad,
    int Cantidad, decimal PrecioUnidad, decimal Subtotal);

/// Page Object de la página de confirmación de la compra (UI Create).
internal sealed class ConfirmarCompraAccesoriosPage(IWebDriver driver, ITestOutputHelper output)
    : CompraAccesoriosPageObject(driver, output)
{
    private static readonly By Nombre = By.Id("nombre-cliente");
    private static readonly By Apellidos = By.Id("apellidos-cliente");
    private static readonly By Direccion = By.Id("direccion-envio");
    private static readonly By Telefono = By.Id("telefono-cliente");
    private static readonly By MetodoPago = By.Id("metodo-pago");
    private static readonly By TotalCompra = By.Id("total-confirmar-compra");
    private static readonly By FilasCompra = By.CssSelector("#tabla-confirmar-compra tbody tr");

    internal void Rellenar(DatosCompraVisible datos)
    {
        Escribir(Nombre, datos.Nombre);
        Escribir(Apellidos, datos.Apellidos);
        Escribir(Direccion, datos.DireccionEnvio);
        Escribir(Telefono, datos.Telefono);
        new SelectElement(Visible(MetodoPago)).SelectByValue(datos.MetodoPago);
    }

    internal DatosCompraVisible LeerDatos() =>
        new(Valor(Nombre), Valor(Apellidos), Valor(Direccion), Valor(Telefono), Valor(MetodoPago));

    internal string ErrorDelCampo(string id) =>
        Visible(By.CssSelector($"#{id} ~ .validation-message")).Text;

    internal LineaCompraVisible[] LeerLineas(int cantidadEsperada)
    {
        Esperar(_driver, driver => driver.FindElements(FilasCompra).Count == cantidadEsperada);
        return _driver.FindElements(FilasCompra).Select(fila =>
        {
            var celdas = fila.FindElements(By.TagName("td"));
            var cantidad = int.Parse(celdas[3].FindElement(By.TagName("input")).GetDomProperty("value")!);
            return new LineaCompraVisible(celdas[0].Text, celdas[1].Text, celdas[2].Text, cantidad,
                Importe(celdas[4].Text), Importe(celdas[5].Text));
        }).ToArray();
    }

    /// FA 5: cambia las unidades de un accesorio del carrito.
    internal void CambiarCantidad(string accesorio, int unidades) =>
        Escribir(By.XPath($"{Fila(accesorio)}//input"), unidades.ToString());

    internal decimal SubtotalDe(string accesorio) =>
        Importe(Visible(By.XPath($"{Fila(accesorio)}/td[last()]")).Text);

    internal void EsperarTotal(decimal total) =>
        Esperar(_driver, driver => Importe(driver.FindElement(TotalCompra).Text) == total);

    internal decimal Total() => Importe(Visible(TotalCompra).Text);

    internal void ModificarAccesorios() => Pulsar(By.Id("modificar-seleccion"));

    internal void ConfirmarYPagar() => Pulsar(By.Id("confirmar-compra"));

    internal bool EstaEnConfirmacion() =>
        Ruta(_driver).Equals("/comprasaccesorios/crear", StringComparison.OrdinalIgnoreCase);

    private static string Fila(string accesorio) =>
        $"//table[@id='tabla-confirmar-compra']//tr[td[1][normalize-space(.)='{accesorio}']]";
}
