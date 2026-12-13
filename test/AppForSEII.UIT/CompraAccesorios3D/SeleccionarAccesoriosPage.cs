namespace AppForSEII.UIT.ComprasAccesoriosUIT;

/// Fila del catálogo tal como la ve el usuario 
internal sealed record AccesorioVisible(string Nombre, string Categoria, string Compatibilidad,
    int CantidadDisponible, decimal Precio);

/// Fila del carrito de compra
internal sealed record LineaCarritoVisible(string Accesorio, int Cantidad, decimal PrecioUnidad, decimal Subtotal);

/// Page Object de la página de selección de accesorios 
internal sealed class SeleccionarAccesoriosPage(IWebDriver driver, ITestOutputHelper output)
    : CompraAccesoriosPageObject(driver, output)
{
    private static readonly By Finalizar = By.Id("finalizar-compra");
    private static readonly By FilasCatalogo = By.CssSelector("#tabla-accesorios tbody tr");
    private static readonly By FilasCarrito = By.CssSelector("#tabla-carrito tbody tr");

    internal void AbrirDesdeMenu() => Pulsar(By.CssSelector("a[href='comprasaccesorios/seleccionar']"));

    internal bool EstaEnSeleccion() =>
        Ruta(_driver).Equals("/comprasaccesorios/seleccionar", StringComparison.OrdinalIgnoreCase);

    internal void Buscar(string nombre, string categoria)
    {
        Escribir(By.Id("filtro-nombre"), nombre);
        new SelectElement(Visible(By.Id("filtro-categoria"))).SelectByText(categoria);
        Pulsar(By.Id("buscar-accesorios"));
    }

    internal AccesorioVisible[] LeerCatalogo(int cantidadEsperada)
    {
        if (cantidadEsperada == 0)
            Visible(By.Id("catalogo-sin-resultados"));
        else
            Esperar(_driver, driver => driver.FindElements(FilasCatalogo).Count == cantidadEsperada);

        return _driver.FindElements(FilasCatalogo).Select(fila =>
        {
            var celdas = fila.FindElements(By.TagName("td"));
            return new AccesorioVisible(celdas[0].Text, celdas[1].Text, celdas[2].Text,
                int.Parse(celdas[3].Text), Importe(celdas[4].Text));
        }).ToArray();
    }

    internal string MensajeSinResultados() => Visible(By.Id("catalogo-sin-resultados")).Text;

    /// Escribe las unidades en la fila del accesorio y pulsa Añadir/Actualizar
    internal void Anadir(string accesorio, int unidades = 1)
    {
        Escribir(By.XPath($"{FilaCatalogo(accesorio)}//input"), unidades.ToString());
        Pulsar(By.XPath($"{FilaCatalogo(accesorio)}//button"));
    }

    internal string ErrorDeCantidad(string accesorio) =>
        Visible(By.XPath($"{FilaCatalogo(accesorio)}//div[contains(@class,'text-danger')]")).Text;

    /// Identificador interno del accesorio (se obtiene del id del botón Añadir).
    internal int IdDe(string accesorio) =>
        int.Parse(Visible(By.XPath($"{FilaCatalogo(accesorio)}//button")).GetAttribute("id")!
            .Replace("anadir-accesorio-", ""));

    internal void Quitar(string accesorio) =>
        Pulsar(By.XPath($"//table[@id='tabla-carrito']//tr[td[1][normalize-space(.)='{accesorio}']]//button"));

    internal LineaCarritoVisible[] LeerCarrito(int cantidadEsperada)
    {
        Esperar(_driver, driver => driver.FindElements(FilasCarrito).Count == cantidadEsperada);
        return _driver.FindElements(FilasCarrito).Select(fila =>
        {
            var celdas = fila.FindElements(By.TagName("td"));
            return new LineaCarritoVisible(celdas[0].Text, int.Parse(celdas[1].Text),
                Importe(celdas[2].Text), Importe(celdas[3].Text));
        }).ToArray();
    }

    internal string AvisoDeStock() => Visible(By.Id("aviso-stock-insuficiente")).Text;

    internal bool PuedeFinalizar() => Visible(Finalizar).Enabled;

    internal decimal Total() => Importe(Visible(By.Id("total-carrito")).Text);

    internal void EsperarTotal(decimal total) =>
        Esperar(_driver, driver => Importe(driver.FindElement(By.Id("total-carrito")).Text) == total);

    internal void FinalizarCompra() => Pulsar(Finalizar);

    private static string FilaCatalogo(string accesorio) =>
        $"//table[@id='tabla-accesorios']//tr[td[1][normalize-space(.)='{accesorio}']]";
}
