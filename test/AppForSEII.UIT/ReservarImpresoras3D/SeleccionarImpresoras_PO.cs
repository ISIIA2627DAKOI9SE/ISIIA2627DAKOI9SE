using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReservarImpresoras3D;

// Página de selección de impresoras: pasos 1 a 4 del caso de uso.
public class SeleccionarImpresoras_PO : PageObject
{
    private By _menuReservarBy = By.CssSelector("a[href='reservas/seleccionar']");
    private By _filtroNombreBy = By.Id("filtro-nombre");
    private By _filtroTipoBy = By.Id("filtro-tipo");
    private By _buscarBy = By.Id("buscar-impresoras");
    private By _tablaImpresorasBy = By.Id("tabla-impresoras");
    private By _tablaCarritoBy = By.Id("tabla-carrito");
    private By _sinResultadosBy = By.Id("catalogo-sin-resultados");
    private By _totalBy = By.Id("total-carrito");
    private By _reservarBy = By.Id("continuar-reserva");

    public SeleccionarImpresoras_PO(IWebDriver driver, ITestOutputHelper output) : base(driver, output)
    {
    }

    public void AbrirDesdeMenu()
    {
        Pulsar(_menuReservarBy);
        WaitForBeingVisible(_tablaImpresorasBy);
    }

    public void Filtrar(string nombre, string tipo)
    {
        WaitForBeingVisible(_filtroNombreBy);
        _driver.FindElement(_filtroNombreBy).SendKeys(nombre);

        SelectElement selectElement = new SelectElement(_driver.FindElement(_filtroTipoBy));
        selectElement.SelectByText(tipo);

        Pulsar(_buscarBy);
        //esperamos 2 segundos a que se recargue la tabla con la respuesta de la API
        _driver.FindElement(_filtroNombreBy).Clear();
        System.Threading.Thread.Sleep(2000);
    }

    public void Anadir(string impresora)
    {
        By boton = BotonDeImpresora("tabla-impresoras", impresora);
        Pulsar(boton);
        //esperamos a que la impresora aparezca en el carrito antes de seguir
        WaitForBeingVisible(By.XPath($"//table[@id='tabla-carrito']//tr[td[1]='{impresora}']"));
    }

    public void Quitar(string impresora)
    {
        By boton = BotonDeImpresora("tabla-carrito", impresora);
        Pulsar(boton);
    }

    public void Reservar()
    {
        Pulsar(_reservarBy);
    }

    public bool CheckListaImpresoras(List<string[]> impresorasEsperadas)
    {
        return CheckBodyTable(impresorasEsperadas, _tablaImpresorasBy);
    }

    public bool CheckCarrito(List<string[]> lineasEsperadas)
    {
        return CheckBodyTable(lineasEsperadas, _tablaCarritoBy);
    }

    public bool CheckTotal(string total)
    {
        WaitForBeingVisible(_totalBy);
        return _driver.FindElement(_totalBy).Text.Contains(total);
    }

    public bool CheckAvisoSinImpresoras()
    {
        WaitForBeingVisible(_sinResultadosBy);
        return _driver.FindElement(_sinResultadosBy).Displayed;
    }

    public bool CheckReservarDesactivado()
    {
        WaitForBeingVisible(_reservarBy);
        return !_driver.FindElement(_reservarBy).Enabled;
    }

    //si Blazor está recolocando la página, otro elemento puede tapar el botón un instante:
    //se reintenta el clic hasta que se pueda pulsar (máximo 30 segundos)
    private void Pulsar(By botonBy)
    {
        WaitForBeingClickable(botonBy);
        var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
        wait.IgnoreExceptionTypes(typeof(ElementClickInterceptedException), typeof(StaleElementReferenceException));
        wait.Until(d =>
        {
            IWebElement boton = d.FindElement(botonBy);
            ((IJavaScriptExecutor)d).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", boton);
            boton.Click();
            return true;
        });
    }

    private static By BotonDeImpresora(string tabla, string impresora) =>
        By.XPath($"//table[@id='{tabla}']//tr[td[1]='{impresora}']//button");
}
