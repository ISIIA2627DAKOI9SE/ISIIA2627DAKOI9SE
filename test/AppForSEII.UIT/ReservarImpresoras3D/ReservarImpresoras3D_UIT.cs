using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReservarImpresoras3D;

public class ReservarImpresoras3D_UIT : UC_UIT
{
    private static readonly Uri UrlWeb = new("http://localhost:5174/");

    private const string prusa = "Prusa MK4";
    private const string prusaModelo = "MK4";
    private const string prusaTipo = "Filamento";
    private const string prusaDescripcion = "Impresora 3D de filamento para reservas";

    private const string elegoo = "Elegoo Mars";
    private const string elegooModelo = "Mars 4";
    private const string elegooTipo = "Resina";
    private const string elegooDescripcion = "Impresora 3D de resina para piezas de alta precisión";

    private const string nombre = "Peter";
    private const string apellidos = "Jackson";
    private const string direccion = "Calle Mayor 12, Albacete";

    private SeleccionarImpresoras_PO seleccion;
    private CrearReserva_PO crearReserva;
    private DetalleReserva_PO detalle;

    public ReservarImpresoras3D_UIT(ITestOutputHelper output) : base(output)
    {
        seleccion = new SeleccionarImpresoras_PO(_driver, _output);
        crearReserva = new CrearReserva_PO(_driver, _output);
        detalle = new DetalleReserva_PO(_driver, _output);
    }

    // los importes se muestran con el formato del equipo (por ejemplo "8,25 €")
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

    private void InitialStepsForReservarImpresoras_UIT()
    {
        Precondition_perform_login();
        seleccion.AbrirDesdeMenu();
    }

    private void SeleccionarPrusaYReservar()
    {
        InitialStepsForReservarImpresoras_UIT();
        seleccion.Anadir(prusa);
        seleccion.Reservar();
    }

    [Fact]
    [Trait("LevelTesting", "Funcional Testing")]
    public void RI_FlujoBasico_ReservaDosImpresoras()
    {
        //Arrange
        var lineasEsperadas = new List<string[]> {
            new string[] { prusa, prusaModelo, prusaTipo, prusaDescripcion, "1 hora", Precio(0.25m), Precio(8m), Precio(8.25m) },
            new string[] { elegoo, elegooModelo, elegooTipo, elegooDescripcion, "1 hora", Precio(0.30m), Precio(10m), Precio(10.30m) },
        };

        //Act
        InitialStepsForReservarImpresoras_UIT();
        seleccion.Anadir(prusa);
        seleccion.Anadir(elegoo);
        seleccion.Reservar();
        crearReserva.RellenarDatos(nombre, apellidos, direccion, "Bizum");
        crearReserva.Confirmar();

        //Assert
        Assert.True(detalle.CheckDetalleReserva($"{nombre} {apellidos}", direccion, "Bizum", Precio(18.55m)),
            "Error: los datos de la reserva no son los esperados");
        Assert.True(detalle.CheckListaImpresoras(lineasEsperadas),
            "Error: las impresoras reservadas no son las esperadas");
    }

    [Fact]
    [Trait("LevelTesting", "Funcional Testing")]
    public void RI_FA2_1_AvisoSinImpresorasDisponibles()
    {
        //Act
        InitialStepsForReservarImpresoras_UIT();
        seleccion.Filtrar("NoExiste", "Todos");

        //Assert
        Assert.True(seleccion.CheckAvisoSinImpresoras(), "Debe avisar de que no hay impresoras");
    }

    [Theory]
    [InlineData("Prusa", "Todos", prusa, prusaModelo, prusaTipo, prusaDescripcion)]
    [InlineData("", "Resina", elegoo, elegooModelo, elegooTipo, elegooDescripcion)]
    [InlineData("Prusa", "Filamento", prusa, prusaModelo, prusaTipo, prusaDescripcion)]
    [Trait("LevelTesting", "Funcional Testing")]
    public void RI_FA2_2_FiltrarPorNombreYTipo(string filtroNombre, string filtroTipo,
        string impresora, string modelo, string tipo, string descripcion)
    {
        //Arrange
        var impresorasEsperadas = new List<string[]> { new string[] { impresora, modelo, tipo, descripcion } };

        //Act
        InitialStepsForReservarImpresoras_UIT();
        seleccion.Filtrar(filtroNombre, filtroTipo);

        //Assert
        Assert.True(seleccion.CheckListaImpresoras(impresorasEsperadas));
    }

    [Fact]
    [Trait("LevelTesting", "Funcional Testing")]
    public void RI_FA5_ReservarDesactivadoConCarritoVacio()
    {
        //Act
        InitialStepsForReservarImpresoras_UIT();

        //Assert
        Assert.True(seleccion.CheckReservarDesactivado(), "El botón Reservar debe estar desactivado");
    }

    [Theory]
    [InlineData("", apellidos, direccion, "Bizum", "nombre-cliente", "Introduce tu nombre.")]
    [InlineData(nombre, "", direccion, "Bizum", "apellidos-cliente", "Introduce tus apellidos.")]
    [InlineData(nombre, apellidos, "", "Bizum", "direccion-facturacion", "Introduce la dirección de facturación.")]
    [InlineData(nombre, apellidos, direccion, "Selecciona un método", "metodo-pago", "Selecciona un método de pago.")]
    [Trait("LevelTesting", "Funcional Testing")]
    public void RI_FA7_1_DatosObligatoriosVacios(string nombreCliente, string apellidosCliente,
        string direccionCliente, string metodoPago, string campo, string errorEsperado)
    {
        //Act
        SeleccionarPrusaYReservar();
        crearReserva.RellenarDatos(nombreCliente, apellidosCliente, direccionCliente, metodoPago);
        crearReserva.Confirmar();

        //Assert
        Assert.Equal(errorEsperado, crearReserva.ErrorDelCampo(campo));
    }

    [Fact]
    [Trait("LevelTesting", "Funcional Testing")]
    public void RI_FA7_2_ModificarImpresorasSeleccionadas()
    {
        //Arrange
        var impresorasEsperadas = new List<string[]> {
            new string[] { prusa, prusaModelo, prusaTipo, prusaDescripcion },
            new string[] { elegoo, elegooModelo, elegooTipo, elegooDescripcion },
        };

        //Act
        SeleccionarPrusaYReservar();
        crearReserva.RellenarDatos(nombre, apellidos, direccion, "Bizum");
        crearReserva.ModificarSeleccion();
        seleccion.Anadir(elegoo);
        seleccion.Reservar();

        //Assert: se añade la impresora y se conservan los datos introducidos
        Assert.True(crearReserva.CheckListaImpresoras(impresorasEsperadas));
        Assert.True(crearReserva.CheckTotal(Precio(18.55m)));
        Assert.True(crearReserva.CheckNombre(nombre));
    }

    [Fact]
    [Trait("LevelTesting", "Funcional Testing")]
    public void RI_FA7_3_CambiarTiempoDeReserva()
    {
        //Arrange
        var duracionesEsperadas = new List<string> { "1 hora", "2 horas", "3 horas", "4 horas", "5 horas", "1 día", "2 días" };

        //Act
        SeleccionarPrusaYReservar();
        var duraciones = crearReserva.DuracionesDisponibles(prusa);
        crearReserva.CambiarDuracion(prusa, "1 día");

        //Assert: 8 € de reserva + 0,25 € por hora durante 24 horas
        Assert.Equal(duracionesEsperadas, duraciones);
        Assert.True(crearReserva.CheckTotal(Precio(14m)));
    }


[Fact]
[Trait("LevelTesting", "Funcional Testing")]
public void RI_ReservaImpresoraYBorrar()
{
//Arrange
var lineasEsperadas = new List<string[]>  {
new string[] { prusa, prusaModelo, prusaTipo, prusaDescripcion, "1 hora", Precio(0.25m), Precio(8m), Precio(8.25m) },
};

//Act
InitialStepsForReservarImpresoras_UIT();

seleccion.Filtrar("Elegoo", "Todos");
seleccion.Anadir(elegoo);

System.Threading.Thread.Sleep(1000);

seleccion.Filtrar("", "Filamento");
seleccion.Anadir(prusa);

System.Threading.Thread.Sleep(1000);



seleccion.Reservar();

System.Threading.Thread.Sleep(1000);

crearReserva.ModificarSeleccion();

seleccion.Quitar(elegoo);
seleccion.Reservar();
System.Threading.Thread.Sleep(1000);

crearReserva.RellenarDatos(nombre, apellidos, direccion, "Bizum");
crearReserva.Confirmar();

//Assert
Assert.True(detalle.CheckDetalleReserva($"{nombre} {apellidos}", direccion, "Bizum", Precio(8.25m)),
"Error: los datos de la reserva no son los esperados");
Assert.True(detalle.CheckListaImpresoras(lineasEsperadas),
"Error: las impresoras reservadas no son las esperadas");
}
}
