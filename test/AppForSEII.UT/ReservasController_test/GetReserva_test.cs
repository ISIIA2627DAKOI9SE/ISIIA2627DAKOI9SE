using AppForSEII.API.Controllers;
using AppForSEII.API.DTOs.ReservaDTOs;
using AppForSEII.API.Models;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AppForSEII.UT.ReservasController_test;

public class GetReserva_test : AppForSEII4SqliteUT
{
    private static readonly DateTime FechaReserva1 = new DateTime(2026, 11, 8, 10, 0, 0);

    public GetReserva_test()
    {
        var cliente = new Cliente(
            "cliente-prueba", "Alberto", "Garcia",
            "alberto@prueba.es", "Calle Mayor 10");

        var prusa = new Impresora3D(
            1, "Prusa MK4", "MK4", TipoImpresora.Filamento,
            "Impresora de filamento", 0.25m, 8m);

        var elegoo = new Impresora3D(
            2, "Elegoo Mars", "Mars 4", TipoImpresora.Resina,
            "Impresora de resina", 0.30m, 10m);

        // Reserva 1: dos impresoras, con las tarifas guardadas al reservar.
        // Se añade primero la línea de la impresora 2 para comprobar
        // que el detalle devuelve las líneas ordenadas por impresora.
        var reserva1 = new ReservaImpresora(
            1, FechaReserva1, "Alberto", "Garcia",
            "Calle Mayor 10", 18.80m, MetodoPago.Bizum);
        reserva1.ClienteId = cliente.Id;
        reserva1.Cliente = cliente;

        reserva1.LineasReserva.Add(new LineaReserva(0, TiempoReserva.UnaHora, 10.30m)
        {
            PrecioKilovatioHoraAplicado = 0.30m,
            PrecioReservaAplicado = 10m,
            Impresora3D = elegoo,
            ReservaImpresora = reserva1
        });
        reserva1.LineasReserva.Add(new LineaReserva(0, TiempoReserva.DosHoras, 8.50m)
        {
            PrecioKilovatioHoraAplicado = 0.25m,
            PrecioReservaAplicado = 8m,
            Impresora3D = prusa,
            ReservaImpresora = reserva1
        });

        _context.Clientes.Add(cliente);
        _context.Impresora3Ds.AddRange(prusa, elegoo);
        _context.ReservaImpresoras.Add(reserva1);
        _context.SaveChanges();
    }

    public static IEnumerable<object[]> CasosGetReserva()
    {
        var reserva1 = new ReservaDetalleDTO(
            1, FechaReserva1, "Alberto", "Garcia", "Calle Mayor 10",
            MetodoPago.Bizum, 18.80m,
            new List<LineaReservaDetalleDTO>
            {
                new LineaReservaDetalleDTO(
                    1, "Prusa MK4", "MK4", TipoImpresora.Filamento,
                    "Impresora de filamento", 0.25m, 8m,
                    TiempoReserva.DosHoras, 8.50m),
                new LineaReservaDetalleDTO(
                    2, "Elegoo Mars", "Mars 4", TipoImpresora.Resina,
                    "Impresora de resina", 0.30m, 10m,
                    TiempoReserva.UnaHora, 10.30m)
            });

        return new List<object[]>
        {
            // Reserva con varias impresoras y tarifas guardadas.
            new object[] { 1, reserva1 }
        };
    }

    [Theory]
    [Trait("LevelTesting", "Unit Testing")]
    [MemberData(nameof(CasosGetReserva))]
    public async Task GetReserva_Existente_DevuelveDetalle(
        int id, ReservaDetalleDTO esperado)
    {
        // Arrange: contexto nuevo para que el controlador cargue las relaciones.
        using var context = CreateContext();
        var controller = new ReservasController(context);

        // Act
        var resultado = await controller.GetReserva(id);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(resultado);
        var obtenido = Assert.IsType<ReservaDetalleDTO>(ok.Value);

        Assert.Equal(esperado, obtenido);
    }

    [Fact]
    [Trait("LevelTesting", "Unit Testing")]
    public async Task GetReserva_Inexistente_DevuelveNotFound()
    {
        // Arrange
        using var context = CreateContext();
        var controller = new ReservasController(context);

        // Act
        var resultado = await controller.GetReserva(999);

        // Assert
        Assert.IsType<NotFoundResult>(resultado);
    }
}
