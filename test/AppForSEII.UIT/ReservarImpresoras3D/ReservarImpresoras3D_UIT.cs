using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReservarImpresoras3D;

public class ReservarImpresoras3D_UIT : UC_UIT
{
    private const string Prusa = "Prusa MK4";
    private const string Elegoo = "Elegoo Mars";

    private static readonly ImpresoraVisible PrusaEsperada =
        new(Prusa, "MK4", "Filamento", "Impresora 3D de filamento para reservas", 0.25m, 8m);

    private static readonly ImpresoraVisible ElegooEsperada =
        new(Elegoo, "Mars 4", "Resina", "Impresora 3D de resina para piezas de alta precisión", 0.30m, 10m);

    private static readonly DatosFacturacionVisible Facturacion =
        new("Peter", "Jackson", "Calle Mayor 12, Albacete", "Bizum");

    private readonly SeleccionarImpresoras_PO _seleccion;
    private readonly CrearReserva_PO _crearReserva;
    private readonly DetalleReserva_PO _detalle;

    private static readonly Uri UrlWeb = new("http://localhost:5174/");

    public ReservarImpresoras3D_UIT(ITestOutputHelper output) : base(output)
    {
        _seleccion = new SeleccionarImpresoras_PO(_driver, _output);
        _crearReserva = new CrearReserva_PO(_driver, _output);
        _detalle = new DetalleReserva_PO(_driver, _output);
    }

    // Precondición: el cliente ha iniciado sesión.
    private void Precondition_perform_login()
    {
        _driver.Navigate().GoToUrl(new Uri(UrlWeb, "/Account/Login"));
        _driver.FindElement(By.Name("Input.Email")).SendKeys("peter@uclm.es");
        _driver.FindElement(By.Name("Input.Password")).SendKeys("OtherPass12$");
        _driver.FindElement(By.CssSelector("form button[type='submit'].btn-primary")).Click();

        // Se espera a que termine el inicio de sesión antes de usar el menú.
        new WebDriverWait(_driver, TimeSpan.FromSeconds(30))
            .Until(d => !d.Url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase));
    }

    // Paso 1: el cliente selecciona "Reservar impresora" en el menú principal.
    private void IniciarSesionYAbrirReserva()
    {
        Precondition_perform_login();
        _seleccion.AbrirDesdeMenu();
    }

    private void SeleccionarPrusaYContinuar()
    {
        IniciarSesionYAbrirReserva();
        _seleccion.Anadir(Prusa);
        _seleccion.LeerCarrito(1);
        _seleccion.Reservar();
    }

    [Fact]
    [Trait("LevelTesting", "Pruebas funcionales")]
    public void RI_FlujoBasico_ReservaDosImpresoras()
    {
        // Arrange
        var catalogoEsperado = new[] { ElegooEsperada, PrusaEsperada };
        var datosEsperados = new DatosDetalleVisible("Peter Jackson", Facturacion.Direccion, "Bizum");
        var lineasEsperadas = new List<LineaDetalleVisible>
        {
            new(ElegooEsperada, "1 hora", 10.30m),
            new(PrusaEsperada, "1 hora", 8.25m)
        };

        // Act
        IniciarSesionYAbrirReserva();
        var catalogo = _seleccion.LeerCatalogo(2);
        _seleccion.Anadir(Prusa);
        _seleccion.Anadir(Elegoo);
        _seleccion.LeerCarrito(2);
        _seleccion.Reservar();
        _crearReserva.RellenarDatos(Facturacion);
        _crearReserva.Confirmar();

        // Assert
        Assert.Equal(catalogoEsperado, catalogo);
        Assert.Equal(datosEsperados, _detalle.LeerDatos());
        Assert.Equal(lineasEsperadas, _detalle.LeerImpresoras());
        Assert.Equal(18.55m, _detalle.Total());
    }

    [Fact]
    [Trait("LevelTesting", "Pruebas funcionales")]
    public void RI_FA2_1_AvisoSinImpresorasDisponibles()
    {
        // Act: un filtro sin coincidencias deja el catálogo sin impresoras disponibles.
        IniciarSesionYAbrirReserva();
        _seleccion.LeerCatalogo(2);
        _seleccion.Filtrar("NoExiste", "Todos");

        // Assert
        Assert.True(_seleccion.MuestraAvisoSinImpresoras());
    }

    [Theory]
    [InlineData("Prusa", "Todos", Prusa)]
    [InlineData("", "Resina", Elegoo)]
    [InlineData("Prusa", "Filamento", Prusa)]
    [Trait("LevelTesting", "Pruebas funcionales")]
    public void RI_FA2_2_FiltrarPorNombreYTipo(string nombre, string tipo, string impresoraEsperada)
    {
        // Arrange
        var esperado = new[] { impresoraEsperada == Prusa ? PrusaEsperada : ElegooEsperada };

        // Act
        IniciarSesionYAbrirReserva();
        _seleccion.LeerCatalogo(2);
        _seleccion.Filtrar(nombre, tipo);

        // Assert
        Assert.Equal(esperado, _seleccion.LeerCatalogo(1));
    }

    [Fact]
    [Trait("LevelTesting", "Pruebas funcionales")]
    public void RI_FA5_ReservarDesactivadoConCarritoVacio()
    {
        // Act
        IniciarSesionYAbrirReserva();
        _seleccion.LeerCatalogo(2);

        // Assert: con el carrito vacío no se puede continuar.
        Assert.False(_seleccion.BotonReservarActivo());
    }

    [Theory]
    [InlineData("nombre-cliente", "Introduce tu nombre.")]
    [InlineData("apellidos-cliente", "Introduce tus apellidos.")]
    [InlineData("direccion-facturacion", "Introduce la dirección de facturación.")]
    [InlineData("metodo-pago", "Selecciona un método de pago.")]
    [Trait("LevelTesting", "Pruebas funcionales")]
    public void RI_FA7_1_DatosObligatoriosVacios(string campo, string errorEsperado)
    {
        // Arrange
        var datos = campo switch
        {
            "nombre-cliente" => Facturacion with { Nombre = "" },
            "apellidos-cliente" => Facturacion with { Apellidos = "" },
            "direccion-facturacion" => Facturacion with { Direccion = "" },
            _ => Facturacion with { MetodoPago = "" }
        };

        // Act
        SeleccionarPrusaYContinuar();
        _crearReserva.RellenarDatos(datos);
        _crearReserva.Confirmar();

        // Assert: se muestra el error, se sigue en el paso 5 y se conservan los datos.
        Assert.Equal(errorEsperado, _crearReserva.ErrorDelCampo(campo));
        Assert.True(_crearReserva.EstaEnConfirmacion());
        Assert.Equal(datos, _crearReserva.LeerDatos());
    }

    [Fact]
    [Trait("LevelTesting", "Pruebas funcionales")]
    public void RI_FA7_2_ModificarImpresorasSeleccionadas()
    {
        // Act: se vuelve al paso 2, se añade otra impresora y se regresa a la confirmación.
        SeleccionarPrusaYContinuar();
        _crearReserva.RellenarDatos(Facturacion);
        _crearReserva.ModificarSeleccion();
        _seleccion.Anadir(Elegoo);
        _seleccion.LeerCarrito(2);
        _seleccion.Reservar();

        // Assert: los datos introducidos no se pierden y el total incluye las dos impresoras.
        Assert.Equal(Facturacion, _crearReserva.LeerDatos());
        Assert.Equal(18.55m, _crearReserva.Total());
    }

    [Fact]
    [Trait("LevelTesting", "Pruebas funcionales")]
    public void RI_FA7_3_CambiarTiempoDeReserva()
    {
        // Arrange: duraciones válidas y total de la Prusa (8 € + 0,25 €/hora).
        var duracionesEsperadas = new[] { "1 hora", "2 horas", "3 horas", "4 horas", "5 horas", "1 día", "2 días" };

        // Act
        SeleccionarPrusaYContinuar();
        var duraciones = _crearReserva.DuracionesDisponibles(Prusa);
        _crearReserva.CambiarDuracion(Prusa, "1 día", 14.00m);

        // Assert
        Assert.Equal(duracionesEsperadas, duraciones);
        Assert.Equal(14.00m, _crearReserva.Total());
    }
}
