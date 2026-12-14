using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ComprarModelos3D;

// Selección de modelos 3D: pasos 1 a 4 del caso de uso.
public class SeleccionarModelos3D_PO : PageObject
{
    private By _menuComprarBy = By.CssSelector("a[href='compras-modelos3d/crear']");
    private By _filtroNombreBy = By.Id("filtro-nombre");
    private By _filtroCategoriaBy = By.Id("filtro-categoria");
    private By _buscarBy = By.Id("buscar-modelos");
    private By _tablaModelosBy = By.Id("tabla-modelos");
    private By _tablaCarritoBy = By.Id("tabla-carrito");
    private By _sinModelosBy = By.Id("sin-modelos");
    private By _totalBy = By.Id("total-compra");

    public SeleccionarModelos3D_PO(IWebDriver driver, ITestOutputHelper output) : base(driver, output)
    {
    }

    public void AbrirDesdeMenu()
    {
        Pulsar(_menuComprarBy);
        WaitForBeingVisible(_tablaModelosBy);
    }

    public void Filtrar(string nombre, string categoria)
    {
        WaitForBeingVisible(_filtroNombreBy);
        _driver.FindElement(_filtroNombreBy).SendKeys(nombre);
        _driver.FindElement(_filtroCategoriaBy).SendKeys(categoria);

        Pulsar(_buscarBy);
        //esperamos 2 segundos a que se recargue la tabla con la respuesta de la API
        System.Threading.Thread.Sleep(2000);
    }

    public void Anadir(string modelo)
    {
        Pulsar(BotonDeModelo("tabla-modelos", modelo));
        //esperamos a que el modelo aparezca en el carrito antes de seguir
        WaitForBeingVisible(By.XPath($"//table[@id='tabla-carrito']//tr[td[1]='{modelo}']"));
    }

    public void Eliminar(string modelo)
    {
        Pulsar(BotonDeModelo("tabla-carrito", modelo));
    }

    public bool CheckListaModelos(List<string[]> modelosEsperados)
    {
        return CheckBodyTable(modelosEsperados, _tablaModelosBy);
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

    public bool CheckAvisoSinModelos()
    {
        WaitForBeingVisible(_sinModelosBy);
        return _driver.FindElement(_sinModelosBy).Displayed;
    }

    //Blazor puede recolocar la página mientras se pulsa: se baja hasta el botón y,
    //si otro elemento lo tapa, se pulsa con JavaScript
    private void Pulsar(By botonBy)
    {
        WaitForBeingClickable(botonBy);
        var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
        wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
        wait.Until(d =>
        {
            IWebElement boton = d.FindElement(botonBy);
            ((IJavaScriptExecutor)d).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", boton);
            try
            {
                boton.Click();
            }
            catch (ElementClickInterceptedException)
            {
                ((IJavaScriptExecutor)d).ExecuteScript("arguments[0].click();", boton);
            }
            return true;
        });
    }

    private static By BotonDeModelo(string tabla, string modelo) =>
        By.XPath($"//table[@id='{tabla}']//tr[td[1]='{modelo}']//button");
}
