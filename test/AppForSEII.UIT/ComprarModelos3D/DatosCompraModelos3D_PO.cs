using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ComprarModelos3D;

// Datos de la compra: pasos 5 y 6 del caso de uso.
public class DatosCompraModelos3D_PO : PageObject
{
    private By _nombreBy = By.Id("nombre-cliente");
    private By _apellidosBy = By.Id("apellidos-cliente");
    private By _correoBy = By.Id("correo-electronico");
    private By _direccionBy = By.Id("direccion-facturacion");
    private By _descripcionBy = By.Id("descripcion");
    private By _metodoPagoBy = By.Id("metodo-pago");
    private By _confirmarBy = By.Id("confirmar-compra");
    private By _errorBy = By.Id("error-compra");
    private By _totalBy = By.Id("total-compra");

    public DatosCompraModelos3D_PO(IWebDriver driver, ITestOutputHelper output) : base(driver, output)
    {
    }

    public void RellenarDatos(string nombre, string apellidos, string correo, string direccion,
        string descripcion, string metodoPago)
    {
        WaitForBeingVisible(_nombreBy);
        _driver.FindElement(_nombreBy).SendKeys(nombre);
        _driver.FindElement(_apellidosBy).SendKeys(apellidos);
        _driver.FindElement(_correoBy).SendKeys(correo);
        _driver.FindElement(_direccionBy).SendKeys(direccion);
        _driver.FindElement(_descripcionBy).SendKeys(descripcion);

        SelectElement selectElement = new SelectElement(_driver.FindElement(_metodoPagoBy));
        selectElement.SelectByText(metodoPago);
    }

    public void CambiarCantidad(string modelo, int cantidad)
    {
        By cantidadBy = By.XPath($"//table[@id='tabla-carrito']//tr[td[1]='{modelo}']//input");
        WaitForBeingVisible(cantidadBy);
        IWebElement campo = _driver.FindElement(cantidadBy);
        campo.SendKeys(Keys.Control + "a");
        //el tabulador hace que Blazor reciba el cambio
        campo.SendKeys(cantidad + Keys.Tab);
        //esperamos 1 segundo a que se recalcule el total
        System.Threading.Thread.Sleep(1000);
    }

    public void Confirmar()
    {
        Pulsar(_confirmarBy);
    }

    public bool CheckConfirmarDesactivado()
    {
        WaitForBeingVisible(_confirmarBy);
        return !_driver.FindElement(_confirmarBy).Enabled;
    }

    public string GetMensajeError()
    {
        WaitForBeingVisible(_errorBy);
        return _driver.FindElement(_errorBy).Text;
    }

    public bool CheckNombre(string nombre)
    {
        WaitForBeingVisible(_nombreBy);
        return _driver.FindElement(_nombreBy).GetDomProperty("value") == nombre;
    }

    public bool CheckTotal(string total)
    {
        WaitForBeingVisible(_totalBy);
        return _driver.FindElement(_totalBy).Text.Contains(total);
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
}
