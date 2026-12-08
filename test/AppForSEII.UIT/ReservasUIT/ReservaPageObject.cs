using System.Globalization;
using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReservasUIT;

internal abstract class ReservaPageObject(IWebDriver driver, ITestOutputHelper output) : PageObject(driver, output)
{
    internal static void Esperar(IWebDriver driver, Func<IWebDriver, bool> condicion) =>
        CrearEspera(driver).Until(condicion);

    protected IWebElement Visible(By selector) => CrearEspera(_driver).Until(driver =>
    {
        var elemento = driver.FindElement(selector);
        return elemento.Displayed ? elemento : null;
    })!;

    protected void Pulsar(By selector) => Esperar(_driver, driver =>
    {
        var elemento = driver.FindElement(selector);
        if (!elemento.Displayed || !elemento.Enabled)
            return false;

        var js = (IJavaScriptExecutor)driver;
        js.ExecuteScript(
            "arguments[0].scrollIntoView({block: 'center', inline: 'nearest', behavior: 'instant'});",
            elemento);
        try
        {
            elemento.Click();
            return true;
        }
        catch (ElementClickInterceptedException)
        {
            return false;
        }
    });

    protected void Escribir(By selector, string valor)
    {
        var elemento = Visible(selector);
        elemento.Clear();
        if (valor.Length > 0)
            elemento.SendKeys(valor);
    }

    protected static decimal Importe(string texto)
    {
        var precio = texto.Split(':')[^1].Replace("€", "").Trim().Replace(',', '.');
        return decimal.Parse(precio, CultureInfo.InvariantCulture);
    }

    private static WebDriverWait CrearEspera(IWebDriver driver)
    {
        var espera = new WebDriverWait(driver, TimeSpan.FromSeconds(15));
        espera.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
        return espera;
    }
}

internal sealed class AccesoReservaPage(IWebDriver driver, ITestOutputHelper output) : ReservaPageObject(driver, output)
{
    private static readonly By Email = By.Name("Input.Email");
    private static readonly By Password = By.Name("Input.Password");

    internal void IniciarSesion(Uri url, string email, string password)
    {
        Abrir(url, "/Account/Login");
        Escribir(Email, email);
        Escribir(Password, password);
        Pulsar(By.CssSelector("form button[type='submit'].btn-primary"));
    }

    internal void Abrir(Uri url, string ruta) => _driver.Navigate().GoToUrl(new Uri(url, ruta));

    internal bool SolicitaSesion()
    {
        Visible(Email);
        return new Uri(_driver.Url).AbsolutePath.Equals("/Account/Login", StringComparison.OrdinalIgnoreCase);
    }

    internal bool MuestraContenidoProtegido() =>
        _driver.FindElements(By.CssSelector("#tabla-impresoras, #tabla-confirmar-reserva, #datos-reserva"))
            .Any(elemento => elemento.Displayed);
}