using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ComprasAccesoriosUIT;

/// Pruebas funcionales automatizadas del caso de uso "Comprar accesorios para impresión 3D".
/// Cada método automatiza un caso de req/CasosPruebaCompraAccesorios.md
/// o, si es un Theory, un caso por cada InlineData.
public sealed class CrearCompraAccesorios_UIT(ITestOutputHelper output) : UC_UIT(output)
{
    private const string Espatula = "Espátula de Retirada de Piezas";
    private const string Termistor = "Termistor NTC 100K";
    private const string Kit = "Kit de Limpieza de Boquillas y Agujas";
    private const string Alicate = "Alicate de Corte de Precisión";
    private const string BoquillaAcero = "Boquilla de Acero Endurecido 0.6mm";
    private const string BoquillaLaton = "Boquilla de Latón 0.4mm";
    private const string BasePei = "Base de Impresión PEI Magnética";

    private static readonly DatosCompraVisible DatosCliente =
        new("Peter", "Jackson", "Calle Mayor 12, Albacete", "600123456", "Bizum");

    private static readonly LineaCompraVisible LineaEspatula =
        new(Espatula, "Herramientas", "Universal", 2, 5.90m, 11.80m);

    private static readonly LineaCompraVisible LineaTermistor =
        new(Termistor, "Repuestos", "E3D V6 Hotend", 1, 6.20m, 6.20m);

    private AccesoCompraAccesoriosPage Acceso => new(_driver, _output);
    private SeleccionarAccesoriosPage Seleccion => new(_driver, _output);
    private ConfirmarCompraAccesoriosPage Confirmacion => new(_driver, _output);
    private DetalleCompraAccesoriosPage Detalle => new(_driver, _output);

    private static Uri UrlWeb =>
        new(Environment.GetEnvironmentVariable("COMPRAS_UI_URL") ?? "http://localhost:5174/");

    private static Uri UrlWebControlada =>
        new(Environment.GetEnvironmentVariable("COMPRAS_UI_CONTROLADA_URL") ?? "http://localhost:5175/");

    private static string Email =>
        Environment.GetEnvironmentVariable("COMPRAS_UI_EMAIL") ?? "peter@uclm.es";

    //Precondición
    [Theory]
    [Trait("Caso", "CAC-00")]
    [InlineData("/comprasaccesorios/seleccionar")]
    [InlineData("/comprasaccesorios/crear")]
    [InlineData("/comprasaccesorios/detalle/1")]
    public void CAC_00_LasPaginasDeCompraRequierenIniciarSesion(string ruta)
    {
        Acceso.Abrir(UrlWeb, ruta);

        Assert.True(Acceso.SolicitaSesion());
        Assert.False(Acceso.MuestraContenidoProtegido());
    }

    // Flujo básico
    [Fact]
    [Trait("Caso", "CAC-01")]
    public void CAC_01_FlujoBasico_CompraDosAccesoriosYMuestraElDetalle()
    {
        // Pasos 1-2: catálogo de accesorios con stock, ordenado por nombre
        AbrirCatalogoConSesion();
        var catalogo = Seleccion.LeerCatalogo(7);
        Assert.Equal(
            new[] { Alicate, BasePei, BoquillaAcero, BoquillaLaton, Espatula, Kit, Termistor },
            catalogo.Select(accesorio => accesorio.Nombre));
        Assert.True(new AccesorioVisible(Kit, "Kits de limpieza", "Universal", 45, 9.99m)
            .Equals(Assert.Single(catalogo, accesorio => accesorio.Nombre == Kit)));

        // Paso 3: añadir con cantidad y total actualizado
        Seleccion.Anadir(Espatula, 2);
        Seleccion.Anadir(Termistor, 1);
        var carrito = Seleccion.LeerCarrito(2);
        Assert.Contains(new LineaCarritoVisible(Espatula, 2, 5.90m, 11.80m), carrito);
        Assert.Contains(new LineaCarritoVisible(Termistor, 1, 6.20m, 6.20m), carrito);
        Assert.Equal(18.00m, Seleccion.Total());

        // Pasos 4-5: resumen de la compra
        Seleccion.FinalizarCompra();
        var lineas = Confirmacion.LeerLineas(2);
        Assert.True(LineaEspatula.Equals(Assert.Single(lineas, linea => linea.Nombre == Espatula)));
        Assert.True(LineaTermistor.Equals(Assert.Single(lineas, linea => linea.Nombre == Termistor)));
        Assert.Equal(18.00m, Confirmacion.Total());

        // Paso 6: datos y Confirmar y pagar
        Confirmacion.Rellenar(DatosCliente);
        Confirmacion.ConfirmarYPagar();

        // Paso 7: detalle de la compra creada
        var datosEsperados = new DatosDetalleVisible("Peter", "Jackson", "Calle Mayor 12, Albacete",
            "600123456", "Bizum");
        Assert.True(datosEsperados.Equals(Detalle.LeerDatos()));
        Assert.Matches(@"^/comprasaccesorios/detalle/[1-9][0-9]*$", Detalle.Ruta());
        Assert.StartsWith(DateTime.Now.ToString("dd/MM/yyyy"), Detalle.Fecha());
        var detalle = Detalle.LeerLineas();
        Assert.Equal(2, detalle.Length);
        Assert.True(LineaEspatula.Equals(Assert.Single(detalle, linea => linea.Nombre == Espatula)));
        Assert.True(LineaTermistor.Equals(Assert.Single(detalle, linea => linea.Nombre == Termistor)));
        Assert.Equal(18.00m, Detalle.Total());
    }

    // ---------------------------------------------------------------- FA 2.1
    [Fact]
    [Trait("Caso", "CAC-02")]
    [Trait("Entorno", "Controlado")]
    public async Task CAC_02_FA21_SinAccesoriosConStockSeNotificaAlCliente()
    {
        await using var api = await ApiAccesoriosSinStock.IniciarAsync();
        AbrirCatalogoConSesion(UrlWebControlada, desdeMenu: false);

        Assert.Empty(Seleccion.LeerCatalogo(0));
        Assert.Equal("No existen accesorios disponibles con stock en este momento.",
            Seleccion.MensajeSinResultados());
        Assert.False(Seleccion.PuedeFinalizar());
    }

    // ---------------------------------------------------------------- FA 2.2 (+ FA 2.1 con la API real)
    [Theory]
    [InlineData("CAC-03a", "boquilla", "Todas", new[] { BoquillaAcero, BoquillaLaton, Kit })]
    [InlineData("CAC-03b", "", "Herramientas", new[] { Alicate, Espatula })]
    [InlineData("CAC-03c", "boquilla", "Boquillas", new[] { BoquillaAcero, BoquillaLaton })]
    [InlineData("CAC-03d", "termistor", "Herramientas", new string[0])]
    [InlineData("CAC-03e", "ventilador", "Repuestos", new string[0])]
    public void CAC_03_FA22_FiltrarPorNombreYCategoria(string caso, string nombre, string categoria,
        string[] esperados)
    {
        _output.WriteLine(caso);
        AbrirCatalogoConSesion();
        Seleccion.LeerCatalogo(7);

        Seleccion.Buscar(nombre, categoria);

        var catalogo = Seleccion.LeerCatalogo(esperados.Length);
        Assert.Equal(esperados, catalogo.Select(accesorio => accesorio.Nombre));
        if (esperados.Length == 0)
            Assert.Equal("No hay accesorios que coincidan con la búsqueda.", Seleccion.MensajeSinResultados());
    }

    // FA 3.1
    [Theory]
    [InlineData("CAC-04a", 26, "Solo hay 25 unidades disponibles de Alicate de Corte de Precisión.")]
    [InlineData("CAC-04b", 0, "La cantidad debe ser al menos 1.")]
    public void CAC_04_FA31_CantidadNoValidaNotificaYPermiteCorregir(string caso, int unidades, string mensaje)
    {
        _output.WriteLine(caso);
        AbrirCatalogoConSesion();

        Seleccion.Anadir(Alicate, unidades);

        Assert.Equal(mensaje, Seleccion.ErrorDeCantidad(Alicate));
        Assert.Empty(Seleccion.LeerCarrito(0));
        Assert.False(Seleccion.PuedeFinalizar());

        Seleccion.Anadir(Alicate, 2);

        Assert.Equal(new LineaCarritoVisible(Alicate, 2, 8.75m, 17.50m), Assert.Single(Seleccion.LeerCarrito(1)));
        Assert.Equal(17.50m, Seleccion.Total());
    }

    [Fact]
    [Trait("Caso", "CAC-04c")]
    public void CAC_04c_FA31_SeAceptaComoMaximoElStockDisponible()
    {
        AbrirCatalogoConSesion();

        Seleccion.Anadir(Alicate, 25);

        Assert.Equal(new LineaCarritoVisible(Alicate, 25, 8.75m, 218.75m), Assert.Single(Seleccion.LeerCarrito(1)));
        Assert.Equal(218.75m, Seleccion.Total());
    }

    // FA 4
    [Fact]
    [Trait("Caso", "CAC-05")]
    public void CAC_05_FA4_ConElCarritoVacioNoSePuedeContinuar()
    {
        AbrirCatalogoConSesion();
        Assert.False(Seleccion.PuedeFinalizar());

        Seleccion.Anadir(Kit, 1);
        Seleccion.LeerCarrito(1);
        Assert.True(Seleccion.PuedeFinalizar());

        Seleccion.Quitar(Kit);

        Assert.Empty(Seleccion.LeerCarrito(0));
        Assert.False(Seleccion.PuedeFinalizar());
        Assert.Equal(0m, Seleccion.Total());
    }

    // FA 5
    [Fact]
    [Trait("Caso", "CAC-06")]
    public void CAC_06_FA5_ModificarUnidadesActualizaSubtotalYTotal()
    {
        AbrirCatalogoConSesion();
        Seleccion.Anadir(Espatula, 1);
        Seleccion.Anadir(Termistor, 1);
        Seleccion.LeerCarrito(2);
        Seleccion.FinalizarCompra();
        Confirmacion.EsperarTotal(12.10m);

        Confirmacion.CambiarCantidad(Espatula, 4);

        Confirmacion.EsperarTotal(29.80m);
        Assert.Equal(23.60m, Confirmacion.SubtotalDe(Espatula));
        Assert.Equal(6.20m, Confirmacion.SubtotalDe(Termistor));
        Assert.Equal(29.80m, Confirmacion.Total());
    }

    // FA 7.1
    [Theory]
    [InlineData("CAC-07a", "nombre-cliente", "Introduce tu nombre.")]
    [InlineData("CAC-07b", "apellidos-cliente", "Introduce tus apellidos.")]
    [InlineData("CAC-07c", "direccion-envio", "Introduce la dirección de envío.")]
    [InlineData("CAC-07d", "telefono-cliente", "Introduce el número de teléfono.")]
    [InlineData("CAC-07e", "metodo-pago", "Selecciona un método de pago.")]
    public void CAC_07_FA71_UnDatoObligatorioVacioSeNotificaYSeConservanLosDatos(string caso, string campo,
        string mensaje)
    {
        _output.WriteLine(caso);
        AbrirConfirmacionCon(Espatula, 1);
        var borrador = campo switch
        {
            "nombre-cliente" => DatosCliente with { Nombre = "" },
            "apellidos-cliente" => DatosCliente with { Apellidos = "" },
            "direccion-envio" => DatosCliente with { DireccionEnvio = "" },
            "telefono-cliente" => DatosCliente with { Telefono = "" },
            "metodo-pago" => DatosCliente with { MetodoPago = "" },
            _ => throw new ArgumentOutOfRangeException(nameof(campo))
        };
        Confirmacion.Rellenar(borrador);

        Confirmacion.ConfirmarYPagar();

        Assert.Equal(mensaje, Confirmacion.ErrorDelCampo(campo));
        Assert.True(Confirmacion.EstaEnConfirmacion());
        Assert.True(borrador.Equals(Confirmacion.LeerDatos()));
        Assert.Equal(new LineaCompraVisible(Espatula, "Herramientas", "Universal", 1, 5.90m, 5.90m),
            Assert.Single(Confirmacion.LeerLineas(1)));
    }

    // FA 7.2
    [Fact]
    [Trait("Caso", "CAC-08")]
    public void CAC_08_FA72_ModificarAccesoriosConservaLaInformacion()
    {
        AbrirConfirmacionCon(Espatula, 1);
        Confirmacion.CambiarCantidad(Espatula, 3);
        Confirmacion.EsperarTotal(17.70m);
        Confirmacion.Rellenar(DatosCliente);

        Confirmacion.ModificarAccesorios();

        Assert.True(Seleccion.EstaEnSeleccion());
        Assert.Equal(new LineaCarritoVisible(Espatula, 3, 5.90m, 17.70m), Assert.Single(Seleccion.LeerCarrito(1)));
        Seleccion.Anadir(Kit, 1);
        Seleccion.LeerCarrito(2);
        Seleccion.FinalizarCompra();

        Assert.True(DatosCliente.Equals(Confirmacion.LeerDatos()));
        Assert.Equal(17.70m, Confirmacion.SubtotalDe(Espatula));
        Assert.Equal(9.99m, Confirmacion.SubtotalDe(Kit));
        Assert.Equal(27.69m, Confirmacion.Total());
    }

    // FA 7.3
    [Fact]
    [Trait("Caso", "CAC-09")]
    public async Task CAC_09_FA73_SinStockSuficienteAlConfirmarSeNotificaYVuelveALaSeleccion()
    {
        AbrirCatalogoConSesion();
        Seleccion.Buscar("acero", "Todas");
        var boquilla = Assert.Single(Seleccion.LeerCatalogo(1));
        var stockInicial = boquilla.CantidadDisponible;
        Assert.True(stockInicial >= 2, "La Boquilla de Acero necesita al menos 2 unidades (reinicia la API).");
        var idBoquilla = Seleccion.IdDe(BoquillaAcero);

        Seleccion.Anadir(BoquillaAcero, stockInicial);
        Seleccion.LeerCarrito(1);
        Seleccion.FinalizarCompra();
        Confirmacion.Rellenar(DatosCliente);

        // Otro cliente compra una unidad mientras tanto
        await ApiRealComprasAccesorios.ComprarAsync(Email, idBoquilla, 1);
        Confirmacion.ConfirmarYPagar();

        var aviso = Seleccion.AvisoDeStock();
        Assert.True(Seleccion.EstaEnSeleccion());
        Assert.Contains($"No hay suficiente stock para el accesorio '{BoquillaAcero}'", aviso);
        Assert.Contains($"Stock disponible: {stockInicial - 1}", aviso);
        Assert.Equal(new LineaCarritoVisible(BoquillaAcero, stockInicial, 9.95m, 9.95m * stockInicial),
            Assert.Single(Seleccion.LeerCarrito(1)));
        Assert.True(Seleccion.PuedeFinalizar());
    }

    // utilidades
    private void AbrirCatalogoConSesion(Uri? url = null, bool desdeMenu = true)
    {
        var password = Environment.GetEnvironmentVariable("COMPRAS_UI_PASSWORD")
            ?? Environment.GetEnvironmentVariable("RESERVAS_UI_PASSWORD");
        Assert.False(string.IsNullOrWhiteSpace(password),
            "Configura COMPRAS_UI_PASSWORD con la contraseña del usuario de pruebas.");

        var destino = url ?? UrlWeb;
        Acceso.IniciarSesion(destino, Email, password!);
        if (desdeMenu)
            Seleccion.AbrirDesdeMenu();
        else
            Acceso.Abrir(destino, "/comprasaccesorios/seleccionar");
    }

    private void AbrirConfirmacionCon(string accesorio, int unidades)
    {
        AbrirCatalogoConSesion();
        Seleccion.Anadir(accesorio, unidades);
        Seleccion.LeerCarrito(1);
        Seleccion.FinalizarCompra();
    }
}
