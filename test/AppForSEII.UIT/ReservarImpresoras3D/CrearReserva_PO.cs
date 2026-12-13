using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReservarImpresoras3D;

// Página de confirmación de la reserva: pasos 5 y 6 del caso de uso.
public class CrearReserva_PO : PageObject
{
    private By _nombreBy = By.Id("nombre-cliente");
    private By _apellidosBy = By.Id("apellidos-cliente");
    private By _direccionBy = By.Id("direccion-facturacion");
    private By _metodoPagoBy = By.Id("metodo-pago");
    private By _totalBy = By.Id("total-confirmar-reserva");
    private By _confirmarBy = By.Id("confirmar-reserva");
    private By _modificarSeleccionBy = By.Id("modificar-seleccion");
    private By _tablaBy = By.Id("tabla-confirmar-reserva");

    public CrearReserva_PO(IWebDriver driver, ITestOutputHelper output) : base(driver, output)
    {
    }

    public void RellenarDatos(string nombre, string apellidos, string direccion, string metodoPago)
    {
        WaitForBeingVisible(_nombreBy);
        _driver.FindElement(_nombreBy).SendKeys(nombre);
        _driver.FindElement(_apellidosBy).SendKeys(apellidos);
        _driver.FindElement(_direccionBy).SendKeys(direccion);

        SelectElement selectElement = new SelectElement(_driver.FindElement(_metodoPagoBy));
        selectElement.SelectByText(metodoPago);
    }

    public void CambiarDuracion(string impresora, string duracion)
    {
        SelectElement selectElement = new SelectElement(_driver.FindElement(SelectorDuracion(impresora)));
        selectElement.SelectByText(duracion);
        //esperamos 1 segundo a que se recalcule el total
        System.Threading.Thread.Sleep(1000);
    }

    public void Confirmar()
    {
        Pulsar(_confirmarBy);
    }

    public void ModificarSeleccion()
    {
        Pulsar(_modificarSeleccionBy);
    }

    public List<string> DuracionesDisponibles(string impresora)
    {
        WaitForBeingVisible(SelectorDuracion(impresora));
        SelectElement selectElement = new SelectElement(_driver.FindElement(SelectorDuracion(impresora)));
        return selectElement.Options.Select(opcion => opcion.Text).ToList();
    }

    public string ErrorDelCampo(string idCampo)
    {
        By error = By.CssSelector($"#{idCampo} ~ .validation-message");
        WaitForBeingVisible(error);
        return _driver.FindElement(error).Text;
    }

    public bool CheckNombre(string nombre)
    {
        WaitForBeingVisible(_nombreBy);
        return _driver.FindElement(_nombreBy).GetDomProperty("value") == nombre;
    }

    public bool CheckListaImpresoras(List<string[]> impresorasEsperadas)
    {
        return CheckBodyTable(impresorasEsperadas, _tablaBy);
    }

    public bool CheckTotal(string total)
    {
        WaitForBeingVisible(_totalBy);
        return _driver.FindElement(_totalBy).Text.Contains(total);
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

    private static By SelectorDuracion(string impresora) =>
        By.XPath($"//table[@id='tabla-confirmar-reserva']//tr[td[1]='{impresora}']//select");
}
