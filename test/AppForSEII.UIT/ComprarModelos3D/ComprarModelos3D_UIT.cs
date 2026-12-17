using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ComprarModelos3D;

public class ComprarModelos3D_UIT : UC_UIT
{
    private static readonly Uri UrlWeb = new("http://localhost:5174/");

    private const string dragon = "Dragon Medieval";
    private const string dragonCategoria = "Miniaturas";
    private const string dragonFormato = "STL";
    private const string dragonLicencias = "Licencia Personal, Licencia Comercial";

    private const string torre = "Torre Medieval";
    private const string torreCategoria = "Arquitectura";
    private const string torreFormato = "OBJ";
    private const string torreLicencias = "Licencia Comercial";

    private const string nombre = "Peter";
    private const string apellidos = "Jackson";
    private const string correo = "peter@uclm.es";
    private const string direccion = "Calle Mayor 12, Albacete";
    private const string descripcion = "Compra de prueba";

    private SeleccionarModelos3D_PO seleccion;
    private DatosCompraModelos3D_PO datosCompra;
    private DetalleCompraModelos3D_PO detalle;

    public ComprarModelos3D_UIT(ITestOutputHelper output) : base(output)
    {
        seleccion = new SeleccionarModelos3D_PO(_driver, _output);
        datosCompra = new DatosCompraModelos3D_PO(_driver, _output);
        detalle = new DetalleCompraModelos3D_PO(_driver, _output);
    }

    // los importes se muestran con el formato del equipo (por ejemplo "9,99 €")
    private static string Precio(decimal precio) => $"{precio:0.00} €";

    private void Precondition_perform_login()
    {
        _driver.Navigate().GoToUrl(new Uri(UrlWeb, "Account/Login"));
        _driver.FindElement(By.Name("Input.Email")).SendKeys("peter@uclm.es");
        _driver.FindElement(By.Name("Input.Password")).SendKeys("OtherPass12$");
        _driver.FindElement(By.CssSelector("form button[type='submit'].btn-primary")).Click();

        //esperamos a que termine el inicio de sesión
        var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
        wait.Until(d => !d.Url.Contains("Account/Login"));
    }

    private void InitialStepsForComprarModelos3D_UIT()
    {
        Precondition_perform_login();
        seleccion.AbrirDesdeMenu();
    }

    [Fact]
    [Trait("LevelTesting", "Funcional Testing")]
    public void CM_FlujoBasico_CompraDosModelos()
    {
        //Arrange
        var lineasEsperadas = new List<string[]> {
            new string[] { dragon, dragonCategoria, dragonFormato, "1", Precio(9.99m), Precio(9.99m) },
            new string[] { torre, torreCategoria, torreFormato, "1", Precio(14.99m), Precio(14.99m) },
        };

        //Act
        InitialStepsForComprarModelos3D_UIT();
        seleccion.Anadir(dragon);
        seleccion.Anadir(torre);
        datosCompra.RellenarDatos(nombre, apellidos, correo, direccion, descripcion, "PayPal");
        datosCompra.Confirmar();

        //Assert
        Assert.True(detalle.CheckDetalleCompra($"{nombre} {apellidos}", correo, "PayPal", Precio(24.98m)),
            "Error: los datos de la compra no son los esperados");
        Assert.True(detalle.CheckListaModelos(lineasEsperadas),
            "Error: los modelos comprados no son los esperados");
    }

    [Theory]
    [InlineData("Dragon", "", dragon, dragonCategoria, dragonFormato, dragonLicencias)]
    [InlineData("", "Arquitectura", torre, torreCategoria, torreFormato, torreLicencias)]
    [InlineData("Torre", "Arquitectura", torre, torreCategoria, torreFormato, torreLicencias)]
    [Trait("LevelTesting", "Funcional Testing")]
    public void CM_FA2_1_FiltrarPorNombreYCategoria(string filtroNombre, string filtroCategoria,
        string modelo, string categoria, string formato, string licencias)
    {
        //Arrange
        var modelosEsperados = new List<string[]> { new string[] { modelo, categoria, formato, licencias } };

        //Act
        InitialStepsForComprarModelos3D_UIT();
        seleccion.Filtrar(filtroNombre, filtroCategoria);

        //Assert
        Assert.True(seleccion.CheckListaModelos(modelosEsperados));
    }

    [Fact]
    [Trait("LevelTesting", "Funcional Testing")]
    public void CM_FA2_2_AvisoSinModelos()
    {
        //Act
        InitialStepsForComprarModelos3D_UIT();
        seleccion.Filtrar("NoExiste", "");

        //Assert
        Assert.True(seleccion.CheckAvisoSinModelos(), "Debe avisar de que no hay modelos");
    }

    [Fact]
    [Trait("LevelTesting", "Funcional Testing")]
    public void CM_FA5_ComprarDesactivadoConCarritoVacio()
    {
        //Act
        InitialStepsForComprarModelos3D_UIT();

        //Assert
        Assert.True(datosCompra.CheckConfirmarDesactivado(), "El botón de confirmar debe estar desactivado");
    }

    [Theory]
    [InlineData("", apellidos, correo, direccion)]
    [InlineData(nombre, "", correo, direccion)]
    [InlineData(nombre, apellidos, "", direccion)]
    [InlineData(nombre, apellidos, correo, "")]
    [Trait("LevelTesting", "Funcional Testing")]
    public void CM_FA7_1_DatosObligatoriosVacios(string nombreCliente, string apellidosCliente,
        string correoCliente, string direccionCliente)
    {
        //Act
        InitialStepsForComprarModelos3D_UIT();
        seleccion.Anadir(dragon);
        datosCompra.RellenarDatos(nombreCliente, apellidosCliente, correoCliente, direccionCliente, descripcion, "PayPal");
        datosCompra.Confirmar();

        //Assert
        Assert.Equal("Debes completar todos los datos obligatorios.", datosCompra.GetMensajeError());
    }

    [Fact]
    [Trait("LevelTesting", "Funcional Testing")]
    public void CM_FA7_2_ModificarSeleccionSinPerderDatos()
    {
        //Arrange
        var carritoEsperado = new List<string[]> { new string[] { torre, Precio(14.99m) } };

        //Act
        InitialStepsForComprarModelos3D_UIT();
        seleccion.Anadir(dragon);
        datosCompra.RellenarDatos(nombre, apellidos, correo, direccion, descripcion, "PayPal");
        seleccion.Eliminar(dragon);
        seleccion.Anadir(torre);

        //Assert: cambia el carrito y se conservan los datos escritos
        Assert.True(seleccion.CheckCarrito(carritoEsperado));
        Assert.True(datosCompra.CheckNombre(nombre));
    }

    [Fact]
    [Trait("LevelTesting", "Funcional Testing")]
    public void CM_FA7_3_CambiarCantidadLicencias()
    {
        //Act
        InitialStepsForComprarModelos3D_UIT();
        seleccion.Anadir(dragon);
        datosCompra.CambiarCantidad(dragon, 3);

        //Assert: 9,99 € x 3 licencias
        Assert.True(datosCompra.CheckTotal(Precio(29.97m)));
    }
    [Fact]
    [Trait("LevelTesting", "Funcional Testing")]
    public void CM_PruebaSprint3()
    {
        //Arrange
        var lineasEsperadas = new List<string[]> {
            new string[] { torre, torreCategoria, torreFormato, "1", Precio(14.99m), Precio(14.99m) },
        };

        //Act
        InitialStepsForComprarModelos3D_UIT();
        seleccion.Filtrar("Dragon","");
        seleccion.Anadir(dragon);

        _driver.FindElement(By.Id("filtro-nombre")).SendKeys(Keys.Control+"a");
        _driver.FindElement(By.Id("filtro-nombre")).SendKeys(Keys.Backspace);

        System.Threading.Thread.Sleep(1000);

        seleccion.Filtrar("","Arquitectura");
        seleccion.Anadir(torre);

        System.Threading.Thread.Sleep(1000);

        seleccion.Eliminar(dragon);
        datosCompra.RellenarDatos(nombre, apellidos, correo, direccion, descripcion, "PayPal");
        datosCompra.Confirmar();

        //Assert
        Assert.True(detalle.CheckDetalleCompra($"{nombre} {apellidos}", correo, "PayPal", Precio(14.99m)),
            "Error: los datos de la compra no son los esperados");
        Assert.True(detalle.CheckListaModelos(lineasEsperadas),
            "Error: los modelos comprados no son los esperados");


    }



}
