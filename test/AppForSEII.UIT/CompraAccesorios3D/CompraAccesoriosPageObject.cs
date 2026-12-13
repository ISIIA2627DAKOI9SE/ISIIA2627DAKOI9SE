using System.Globalization;
using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ComprasAccesoriosUIT;

/// Métodos comunes a todas las páginas del caso de uso Comprar accesorios:
/// esperas, pulsar botones, escribir en campos y leer importes.
internal abstract class CompraAccesoriosPageObject(IWebDriver driver, ITestOutputHelper output)
    : PageObject(driver, output)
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

        ((IJavaScriptExecutor)driver).ExecuteScript(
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

    /// Sustituye el contenido del campo (seleccionar todo + borrar) y escribe el valor.
    protected void Escribir(By selector, string valor)
    {
        var elemento = Visible(selector);
        elemento.SendKeys(Keys.Control + "a");
        elemento.SendKeys(Keys.Delete);
        if (valor.Length > 0)
            elemento.SendKeys(valor);
    }

    protected string Valor(By selector) => Visible(selector).GetDomProperty("value") ?? "";

    /// Convierte textos como "Total: 18,00 €" o "5.90 €" en decimal.
    protected static decimal Importe(string texto)
    {
        var precio = texto.Split(':')[^1].Replace("€", "").Trim().Replace(',', '.');
        return decimal.Parse(precio, CultureInfo.InvariantCulture);
    }

    protected static string Ruta(IWebDriver driver) => new Uri(driver.Url).AbsolutePath;

    private static WebDriverWait CrearEspera(IWebDriver driver)
    {
        var espera = new WebDriverWait(driver, TimeSpan.FromSeconds(30));
        espera.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
        return espera;
    }
}

/// Inicio de sesión y comprobación de la precondición del caso de uso.
internal sealed class AccesoCompraAccesoriosPage(IWebDriver driver, ITestOutputHelper output)
    : CompraAccesoriosPageObject(driver, output)
{
    private static readonly By Email = By.Name("Input.Email");
    private static readonly By Password = By.Name("Input.Password");

    internal void IniciarSesion(Uri url, string email, string password)
    {
        Abrir(url, "/Account/Login");
        Escribir(Email, email);
        Escribir(Password, password);
        Pulsar(By.CssSelector("form button[type='submit'].btn-primary"));
        Esperar(_driver, driver => !Ruta(driver).Equals("/Account/Login", StringComparison.OrdinalIgnoreCase));
    }

    internal void Abrir(Uri url, string ruta) => _driver.Navigate().GoToUrl(new Uri(url, ruta));

    internal bool SolicitaSesion()
    {
        Visible(Email);
        return Ruta(_driver).Equals("/Account/Login", StringComparison.OrdinalIgnoreCase);
    }

    internal bool MuestraContenidoProtegido() =>
        _driver.FindElements(By.CssSelector("#tabla-accesorios, #tabla-confirmar-compra, #datos-compra"))
            .Any(elemento => elemento.Displayed);
}
