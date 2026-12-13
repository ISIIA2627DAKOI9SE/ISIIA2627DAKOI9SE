using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReservarImpresoras3D;

// Página de detalle de la reserva: paso 7 del caso de uso.
public class DetalleReserva_PO : PageObject
{
    public DetalleReserva_PO(IWebDriver driver, ITestOutputHelper output) : base(driver, output)
    {
    }

    public bool CheckDetalleReserva(string cliente, string direccion, string metodoPago, string total)
    {
        WaitForBeingVisible(By.Id("total-reserva"));
        string datos = _driver.FindElement(By.Id("datos-reserva")).Text;
        bool result = true;
        result = result && datos.Contains(cliente);
        result = result && datos.Contains(direccion);
        result = result && datos.Contains(metodoPago);
        result = result && _driver.FindElement(By.Id("total-reserva")).Text.Contains(total);
        return result;
    }

    public bool CheckListaImpresoras(List<string[]> lineasEsperadas)
    {
        return CheckBodyTable(lineasEsperadas, By.Id("tabla-detalle-reserva"));
    }
}
