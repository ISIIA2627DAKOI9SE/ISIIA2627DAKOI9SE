using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReservasUIT;

public sealed class CrearReserva_UIT(ITestOutputHelper output) : UC_UIT(output)
{
    private const string Prusa = "Prusa MK4";
    private const string Elegoo = "Elegoo Mars";

    private static readonly DatosFacturacionVisible Facturacion =
        new("Peter", "Jackson", "Calle Mayor 12, Albacete", "Bizum");

    private static readonly ImpresoraVisible PrusaEsperada =
        new(Prusa, "MK4", "Filamento", "Impresora 3D de filamento para reservas", 0.25m, 8m);

    private static readonly ImpresoraVisible ElegooEsperada =
        new(Elegoo, "Mars 4", "Resina", "Impresora 3D de resina para piezas de alta precisión", 0.30m, 10m);

    private AccesoReservaPage Acceso => new(_driver, _output);
    private SeleccionarImpresorasPage Seleccion => new(_driver, _output);
    private ConfirmarReservaPage Confirmacion => new(_driver, _output);
    private DetalleReservaPage Detalle => new(_driver, _output);

    private static Uri UrlWeb => new(Environment.GetEnvironmentVariable("RESERVAS_UI_URL") ?? "http://localhost:5174/");

    [Theory]
    [Trait("Caso", "RES-00")]
    [InlineData("/reservas/seleccionar")]
    [InlineData("/reservas/crear")]
    [InlineData("/reservas/detalle/1")]
    public void RES_00_LasRutasDeReservaRequierenSesion(string ruta)
    {
        Acceso.Abrir(UrlWeb, ruta);

        Assert.True(Acceso.SolicitaSesion());
        Assert.False(Acceso.MuestraContenidoProtegido());
    }

    [Fact]
    [Trait("Caso", "RES-01")]
    public void RES_01_ReservaDosImpresorasYMuestraSuDetalle()
    {
        AbrirCatalogoConSesion();
        var catalogo = Seleccion.LeerCatalogo(2);
        Assert.True(ElegooEsperada.Equals(catalogo[0]));
        Assert.True(PrusaEsperada.Equals(catalogo[1]));

        Seleccion.Anadir(Prusa);
        Seleccion.Anadir(Elegoo);
        var carrito = Seleccion.LeerCarrito(2);
        Assert.Contains(new LineaCarritoVisible(Prusa, "1 hora", 8.25m), carrito);
        Assert.Contains(new LineaCarritoVisible(Elegoo, "1 hora", 10.30m), carrito);
        Assert.Equal(18.55m, Seleccion.Total());

        Seleccion.Reservar();
        Assert.Equal(18.55m, Confirmacion.Total());
        Confirmacion.Rellenar(Facturacion);
        Confirmacion.Confirmar();

        var facturacionEsperada = new DatosDetalleVisible("Peter Jackson", Facturacion.Direccion, "Bizum");
        Assert.True(facturacionEsperada.Equals(Detalle.LeerFacturacion()));
        Assert.Matches(@"/reservas/detalle/[1-9][0-9]*$", Detalle.Ruta());
        var impresoras = Detalle.LeerImpresoras();
        Assert.Equal(2, impresoras.Length);
        Assert.True(new LineaDetalleVisible(PrusaEsperada, "1 hora", 8.25m)
            .Equals(Assert.Single(impresoras, linea => linea.Impresora.Nombre == Prusa)));
        Assert.True(new LineaDetalleVisible(ElegooEsperada, "1 hora", 10.30m)
            .Equals(Assert.Single(impresoras, linea => linea.Impresora.Nombre == Elegoo)));
        Assert.Equal(18.55m, Detalle.Total());
    }

    [Theory]
    [InlineData("RES-03a", "Prusa", "Todos", Prusa)]
    [InlineData("RES-03b", "", "Resina", Elegoo)]
    [InlineData("RES-03c", "Prusa", "Resina", null)]
    public void RES_03_FiltrarPorNombreYTipo(string caso, string nombre, string tipo, string? esperada)
    {
        _output.WriteLine(caso);
        AbrirCatalogoConSesion();
        Seleccion.LeerCatalogo(2);
        Seleccion.Buscar(nombre, tipo);

        var catalogo = Seleccion.LeerCatalogo(esperada is null ? 0 : 1);
        Assert.Equal(esperada is null ? [] : new[] { esperada }, catalogo.Select(item => item.Nombre));
    }

    [Fact]
    [Trait("Caso", "RES-04")]
    public void RES_04_UnCarritoVacioImpideContinuar()
    {
        AbrirCatalogoConSesion();
        Assert.False(Seleccion.PuedeContinuar());
        Seleccion.Anadir(Prusa);
        Seleccion.LeerCarrito(1);
        Assert.True(Seleccion.PuedeContinuar());

        Seleccion.Quitar(Prusa);

        Assert.Empty(Seleccion.LeerCarrito(0));
        Assert.False(Seleccion.PuedeContinuar());
        Assert.Equal(0m, Seleccion.Total());
    }

    [Theory]
    [InlineData("RES-05a", "nombre-cliente", "Introduce tu nombre.")]
    [InlineData("RES-05b", "apellidos-cliente", "Introduce tus apellidos.")]
    [InlineData("RES-05c", "direccion-facturacion", "Introduce la dirección de facturación.")]
    [InlineData("RES-05d", "metodo-pago", "Selecciona un método de pago.")]
    public void RES_05_UnCampoObligatorioVacioConservaElBorrador(string caso, string campo, string mensaje)
    {
        _output.WriteLine(caso);
        AbrirConfirmacionConPrusa();
        var borrador = campo switch
        {
            "nombre-cliente" => Facturacion with { Nombre = "" },
            "apellidos-cliente" => Facturacion with { Apellidos = "" },
            "direccion-facturacion" => Facturacion with { Direccion = "" },
            "metodo-pago" => Facturacion with { MetodoPago = "" },
            _ => throw new ArgumentOutOfRangeException(nameof(campo))
        };
        Confirmacion.Rellenar(borrador);
        Confirmacion.Confirmar();

        Assert.Equal(mensaje, Confirmacion.ErrorDelCampo(campo));
        Assert.True(Confirmacion.EstaEnConfirmacion());
        Assert.True(borrador.Equals(Confirmacion.LeerFacturacion()));
        Assert.Equal("1 hora", Confirmacion.DuracionDe(Prusa));
        Assert.Equal(8.25m, Confirmacion.Total());
    }

    [Fact]
    [Trait("Caso", "RES-06")]
    public void RES_06_ModificarSeleccionConservaLosDatosYLaDuracion()
    {
        AbrirConfirmacionConPrusa();
        Confirmacion.CambiarDuracion(Prusa, "3 horas");
        Confirmacion.EsperarTotal(8.75m);
        Confirmacion.Rellenar(Facturacion);

        Confirmacion.ModificarSeleccion();
        Seleccion.Anadir(Elegoo);
        Seleccion.LeerCarrito(2);
        Seleccion.Reservar();

        Assert.True(Facturacion.Equals(Confirmacion.LeerFacturacion()));
        Assert.Equal("3 horas", Confirmacion.DuracionDe(Prusa));
        Assert.Equal("1 hora", Confirmacion.DuracionDe(Elegoo));
        Assert.Equal(19.05m, Confirmacion.Total());
    }

    [Fact]
    [Trait("Caso", "RES-07")]
    public void RES_07_LasDuracionesValidasActualizanLosImportes()
    {
        (string Duracion, decimal Total)[] casos =
        [
            ("1 hora", 8.25m), ("2 horas", 8.50m), ("3 horas", 8.75m), ("4 horas", 9.00m),
            ("5 horas", 9.25m), ("1 día", 14.00m), ("2 días", 20.00m)
        ];
        AbrirConfirmacionConPrusa();

        Assert.Equal(casos.Select(caso => caso.Duracion), Confirmacion.DuracionesDisponibles(Prusa));
        foreach (var (duracion, total) in casos)
        {
            Confirmacion.CambiarDuracion(Prusa, duracion);
            Confirmacion.EsperarTotal(total);
            Assert.Equal(total, Confirmacion.SubtotalDe(Prusa));
            Assert.Equal(total, Confirmacion.Total());
        }

        Confirmacion.CambiarDuracion(Prusa, "3 horas");
        Confirmacion.EsperarTotal(8.75m);
        Confirmacion.Rellenar(Facturacion);
        Confirmacion.Confirmar();

        Assert.True(new LineaDetalleVisible(PrusaEsperada, "3 horas", 8.75m)
            .Equals(Assert.Single(Detalle.LeerImpresoras())));
        Assert.Equal(8.75m, Detalle.Total());
    }

    [Fact]
    [Trait("Caso", "RES-02")]
    [Trait("Entorno", "Controlado")]
    public async Task RES_02_UnCatalogoVacioMuestraElAviso()
    {
        await using var api = await ApiReservasControlada.IniciarAsync(catalogoVacio: true);
        AbrirCatalogoConSesion(UrlWebControlada, desdeMenu: false);

        Assert.Empty(Seleccion.LeerCatalogo(0));
        Assert.False(Seleccion.PuedeContinuar());
        Assert.Equal(0m, Seleccion.Total());
    }

    [Fact]
    [Trait("Caso", "RES-08")]
    [Trait("Entorno", "Controlado")]
    public async Task RES_08_UnaImpresoraRetiradaDevuelveAlCatalogo()
    {
        await using var api = await ApiReservasControlada.IniciarAsync(catalogoVacio: false);
        AbrirCatalogoConSesion(UrlWebControlada);
        Seleccion.Anadir(Prusa);
        Seleccion.Anadir(Elegoo);
        Seleccion.LeerCarrito(2);
        Seleccion.Reservar();
        Confirmacion.CambiarDuracion(Prusa, "3 horas");
        Confirmacion.EsperarTotal(19.05m);
        Confirmacion.Rellenar(Facturacion);

        api.RetirarElegoo();
        Confirmacion.Confirmar();

        Assert.Equal(new[] { 2 }, await api.ImpresorasRechazadas.WaitAsync(TimeSpan.FromSeconds(15)));
        Assert.Contains("ya no están disponibles", Seleccion.AvisoDeImpresorasRetiradas());
        Assert.True(PrusaEsperada.Equals(Assert.Single(Seleccion.LeerCatalogo(1))));
        Assert.Equal(new LineaCarritoVisible(Prusa, "3 horas", 8.75m), Assert.Single(Seleccion.LeerCarrito(1)));
        Seleccion.Reservar();

        Assert.True(Facturacion.Equals(Confirmacion.LeerFacturacion()));
        Assert.Equal("3 horas", Confirmacion.DuracionDe(Prusa));
        Assert.Equal(8.75m, Confirmacion.Total());
    }

    private static Uri UrlWebControlada =>
        new(Environment.GetEnvironmentVariable("RESERVAS_UI_CONTROLADA_URL") ?? "http://localhost:5175/");

    private void AbrirCatalogoConSesion(Uri? url = null, bool desdeMenu = true)
    {
        var email = Environment.GetEnvironmentVariable("RESERVAS_UI_EMAIL") ?? "peter@uclm.es";
        var password = Environment.GetEnvironmentVariable("RESERVAS_UI_PASSWORD");
        Assert.False(string.IsNullOrWhiteSpace(password),
            "Configura RESERVAS_UI_PASSWORD con la contraseña del usuario de pruebas.");

        var destino = url ?? UrlWeb;
        Acceso.IniciarSesion(destino, email, password!);
        if (desdeMenu)
            Seleccion.AbrirDesdeMenu();
        else
            Acceso.Abrir(destino, "/reservas/seleccionar");
    }

    private void AbrirConfirmacionConPrusa()
    {
        AbrirCatalogoConSesion();
        Seleccion.Anadir(Prusa);
        Seleccion.Reservar();
    }
}