using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ComprarModelos3D;

// Detalle de la compra: paso 7 del caso de uso.
public class DetalleCompraModelos3D_PO : PageObject
{
    public DetalleCompraModelos3D_PO(IWebDriver driver, ITestOutputHelper output) : base(driver, output)
    {
    }

    public bool CheckDetalleCompra(string cliente, string correo, string metodoPago, string total)
    {
        WaitForBeingVisible(By.Id("datos-compra"));
        string datos = _driver.FindElement(By.Id("datos-compra")).Text;
        bool result = true;
        result = result && datos.Contains(cliente);
        result = result && datos.Contains(correo);
        result = result && datos.Contains(metodoPago);
        result = result && _driver.FindElement(By.Id("total-compra")).Text.Contains(total);
        return result;
    }

    public bool CheckListaModelos(List<string[]> lineasEsperadas)
    {
        return CheckBodyTable(lineasEsperadas, By.Id("tabla-detalle-compra"));
    }
}
