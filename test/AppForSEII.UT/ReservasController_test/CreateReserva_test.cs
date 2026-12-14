using AppForSEII.API.Controllers;
using AppForSEII.API.DTOs.ReservaDTOs;
using AppForSEII.API.Models;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AppForSEII.UT.ReservasController_test;

public class CreateReserva_test : AppForSEII4SqliteUT
{
    private const string UserName = "peter@prueba.es";
    private const string Nombre = "Peter";
    private const string Apellidos = "Jackson";
    private const string Direccion = "Calle Mayor 12";

    public CreateReserva_test()
    {
        var cliente = new Cliente(
            "cliente-prueba", Nombre, Apellidos, UserName, Direccion);

        var prusa = new Impresora3D(
            1, "Prusa MK4", "MK4", TipoImpresora.Filamento,
            "Impresora de filamento", 0.25m, 8m);

        var elegoo = new Impresora3D(
            2, "Elegoo Mars", "Mars 4", TipoImpresora.Resina,
            "Impresora de resina", 0.30m, 10m);

        _context.Clientes.Add(cliente);
        _context.Impresora3Ds.AddRange(prusa, elegoo);
        _context.SaveChanges();
    }

    private static ReservaCrearDTO CrearSolicitud(
        params LineaReservaCrearDTO[] lineas)
    {
        return new ReservaCrearDTO(
            UserName, Nombre, Apellidos, Direccion,
            MetodoPago.Bizum, lineas.ToList());
    }

    private static LineaReservaDetalleDTO LineaPrusa(
        TiempoReserva tiempo, decimal subtotal)
    {
        return new LineaReservaDetalleDTO(
            1, "Prusa MK4", "MK4", TipoImpresora.Filamento,
            "Impresora de filamento", 0.25m, 8m, tiempo, subtotal);
    }

    private static LineaReservaDetalleDTO LineaElegoo(
        TiempoReserva tiempo, decimal subtotal)
    {
        return new LineaReservaDetalleDTO(
            2, "Elegoo Mars", "Mars 4", TipoImpresora.Resina,
            "Impresora de resina", 0.30m, 10m, tiempo, subtotal);
    }

    // ---------- Flujo básico ----------

    [Fact]
    [Trait("LevelTesting", "Unit Testing")]
    public async Task CreateReserva_Valida_DevuelveDetalle()
    {
        // Arrange: se envía primero la impresora 2; el detalle
        // devuelve las líneas ordenadas por identificador.
        // Subtotal = precio de reserva + precio kWh * horas.
        // Prusa 2 horas: 8 + 0,25 * 2 = 8,50. Elegoo 1 día: 10 + 0,30 * 24 = 17,20.
        var controller = new ReservasController(_context);
        var solicitud = CrearSolicitud(
            new LineaReservaCrearDTO(2, TiempoReserva.UnDia),
            new LineaReservaCrearDTO(1, TiempoReserva.DosHoras));

        var esperado = new ReservaDetalleDTO(
            1, DateTime.Now, Nombre, Apellidos, Direccion,
            MetodoPago.Bizum, 25.70m,
            new List<LineaReservaDetalleDTO>
            {
                LineaPrusa(TiempoReserva.DosHoras, 8.50m),
                LineaElegoo(TiempoReserva.UnDia, 17.20m)
            });

        // Act
        var resultado = await controller.CreateReserva(solicitud);

        // Assert
        var created = Assert.IsType<CreatedAtActionResult>(resultado);
        var obtenido = Assert.IsType<ReservaDetalleDTO>(created.Value);

        Assert.Equal(esperado, obtenido);
    }

    // ---------- Flujos alternativos (errores) ----------

    public static IEnumerable<object[]> CasosReservaErronea()
    {
        var sinLineas = CrearSolicitud();

        var metodoPagoInvalido = CrearSolicitud(
            new LineaReservaCrearDTO(1, TiempoReserva.UnaHora));
        metodoPagoInvalido.MetodoPago = (MetodoPago)99;

        var tiempoInvalido = CrearSolicitud(
            new LineaReservaCrearDTO(1, (TiempoReserva)99));

        var impresoraRepetida = CrearSolicitud(
            new LineaReservaCrearDTO(1, TiempoReserva.UnaHora),
            new LineaReservaCrearDTO(1, TiempoReserva.DosHoras));

        var clienteNoRegistrado = CrearSolicitud(
            new LineaReservaCrearDTO(1, TiempoReserva.UnaHora));
        clienteNoRegistrado.ClienteUserName = "noexiste@prueba.es";

        var impresoraInexistente = CrearSolicitud(
            new LineaReservaCrearDTO(99, TiempoReserva.UnaHora));

         var direccionAbreviada = CrearSolicitud(
            new LineaReservaCrearDTO(1, TiempoReserva.UnaHora));
        direccionAbreviada.DireccionFacturacion = "C/ Mayor 5";

        return new List<object[]>
        {
            new object[] { sinLineas, "Debes seleccionar al menos una impresora." },
            new object[] { metodoPagoInvalido, "Debes seleccionar un método de pago válido." },
            new object[] { tiempoInvalido, "El tiempo de reserva no es válido." },
            new object[] { impresoraRepetida, "No puedes incluir la misma impresora más de una vez." },
            new object[] { clienteNoRegistrado, "El usuario indicado no está registrado como cliente." },
            new object[] { impresoraInexistente, "La impresora con identificador 99 ya no existe." },
            new object[] { direccionAbreviada, "¡Error! La dirección de facturación no puede contener abreviaturas." }
        };
    }

    [Theory]
    [Trait("LevelTesting", "Unit Testing")]
    [MemberData(nameof(CasosReservaErronea))]
    public async Task CreateReserva_Erronea_DevuelveBadRequest(
        ReservaCrearDTO solicitud, string errorEsperado)
    {
        // Arrange
        var controller = new ReservasController(_context);

        // Act
        var resultado = await controller.CreateReserva(solicitud);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var problema = Assert.IsType<ValidationProblemDetails>(badRequest.Value);
        var errorObtenido = problema.Errors.First().Value[0];

        Assert.Equal(errorEsperado, errorObtenido);
    }

    [Fact]
    [Trait("LevelTesting", "Unit Testing")]
    public async Task CreateReserva_DatoObligatorioVacio_DevuelveBadRequest()
    {
        // Arrange: en una petición HTTP, [ApiController] rellena el
        // ModelState con las validaciones del DTO. En un test unitario
        // hay que simularlo añadiendo el error a mano.
        var controller = new ReservasController(_context);
        var solicitud = CrearSolicitud(
            new LineaReservaCrearDTO(1, TiempoReserva.UnaHora));
        solicitud.NombreCliente = string.Empty;

        controller.ModelState.AddModelError(
            "NombreCliente", "El nombre del cliente es obligatorio");

        // Act
        var resultado = await controller.CreateReserva(solicitud);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var problema = Assert.IsType<ValidationProblemDetails>(badRequest.Value);
        var errorObtenido = problema.Errors.First().Value[0];

        Assert.Equal("El nombre del cliente es obligatorio", errorObtenido);
    }
}
