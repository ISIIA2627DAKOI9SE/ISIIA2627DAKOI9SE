
using AppForSEII.API.Controllers;
using AppForSEII.API.DTOs.CompraModelo3DDTOs;
using AppForSEII.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace AppForSEII.UT;

public class ComprasModelo3DCreatePurchaseController_test
    : AppForSEII4SqliteUT
{
    private readonly ComprasModelo3DController _controller;
    private readonly Mock<ILogger<ComprasModelo3DController>> _mockLogger;

    public ComprasModelo3DCreatePurchaseController_test()
    {
        _mockLogger = new Mock<ILogger<ComprasModelo3DController>>();

        _controller = new ComprasModelo3DController(
            _context,
            _mockLogger.Object
        );

        SeedDatabase();
    }

    private void SeedDatabase()
    {
        var dragon = new Modelo3D(
            1,
            "Dragon Medieval",
            "Miniaturas",
            FormatoModelo3D.STL,
            9.99m
        );

        var torre = new Modelo3D(
            2,
            "Torre Medieval",
            "Arquitectura",
            FormatoModelo3D.OBJ,
            14.99m
        );

        _context.Modelo3Ds.AddRange(dragon, torre);
        _context.SaveChanges();
    }

    private CompraModelo3DForCreateDTO CreateValidDTO(
        string nombre = "Carlos",
        string apellidos = "Sanchez",
        string correo = "carlos@uclm.es",
        string direccion = "Calle Universidad 10",
        MetodoPago metodoPago = MetodoPago.PayPal,
        IList<LineaCompraModeloForCreateDTO>? lineas = null)
    {
        lineas ??= new List<LineaCompraModeloForCreateDTO>
        {
            new LineaCompraModeloForCreateDTO(1, 2),
            new LineaCompraModeloForCreateDTO(2, 1)
        };

        return new CompraModelo3DForCreateDTO(
            nombre,
            apellidos,
            correo,
            direccion,
            "Compra de prueba",
            metodoPago,
            lineas
        );
    }

    // PRUEBA 1: Crear una compra correctamente.
    [Fact]
    public async Task CreatePurchase_CompraValida_DevuelveCreated()
    {
        // Arrange
        var compraDTO = CreateValidDTO();
        var fechaAntes = DateTime.UtcNow;

        // Act
        var result = await _controller.CreatePurchase(compraDTO);

        var fechaDespues = DateTime.UtcNow;

        // Assert
        var createdResult =
            Assert.IsType<CreatedAtActionResult>(result);

        var actualDTO =
            Assert.IsType<CompraModelo3DDetailDTO>(
                createdResult.Value
            );

        var compraGuardada = await _context.ComprasModelo3Ds
            .Include(c => c.LineasCompraModelo)
            .SingleAsync();

        var lineasEsperadas = new List<LineaCompraModeloDetailDTO>
        {
            new LineaCompraModeloDetailDTO(
                1,
                "Dragon Medieval",
                "Miniaturas",
                FormatoModelo3D.STL,
                2,
                9.99m,
                19.98m
            ),
            new LineaCompraModeloDetailDTO(
                2,
                "Torre Medieval",
                "Arquitectura",
                FormatoModelo3D.OBJ,
                1,
                14.99m,
                14.99m
            )
        };

        var expectedResult = new CompraModelo3DDetailDTO(
            compraGuardada.Id,
            compraGuardada.FechaCompra,
            "Carlos",
            "Sanchez",
            "carlos@uclm.es",
            "Calle Universidad 10",
            "Compra de prueba",
            34.97m,
            MetodoPago.PayPal,
            lineasEsperadas
        );

        Assert.Equal(expectedResult, actualDTO);

        Assert.Equal(201, createdResult.StatusCode);

        Assert.Equal(
            nameof(ComprasModelo3DController.GetPurchase),
            createdResult.ActionName
        );

        Assert.InRange(
            actualDTO.FechaCompra,
            fechaAntes,
            fechaDespues
        );

        Assert.Single(_context.ComprasModelo3Ds);
    }

    // PRUEBA 2: El cuerpo de la petición es nulo.
    [Fact]
    public async Task CreatePurchase_CompraNula_DevuelveBadRequest()
    {
        // Arrange
        CompraModelo3DForCreateDTO? compraDTO = null;

        // Act
        var result = await _controller.CreatePurchase(compraDTO);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(_context.ComprasModelo3Ds);
    }

    // PRUEBA 3: Faltan datos obligatorios del cliente.
    [Fact]
    public async Task CreatePurchase_DatosObligatoriosVacios_DevuelveBadRequest()
    {
        // Arrange
        var compraDTO = CreateValidDTO(nombre: "");

        // Act
        var result = await _controller.CreatePurchase(compraDTO);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(_context.ComprasModelo3Ds);
    }

    // PRUEBA 4: El carrito está vacío.
    [Fact]
    public async Task CreatePurchase_CarritoVacio_DevuelveBadRequest()
    {
        // Arrange
        var compraDTO = CreateValidDTO(
            lineas: new List<LineaCompraModeloForCreateDTO>()
        );

        // Act
        var result = await _controller.CreatePurchase(compraDTO);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(_context.ComprasModelo3Ds);
    }

    // PRUEBA 5: Las cantidades deben ser positivas.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreatePurchase_CantidadInvalida_DevuelveBadRequest(
        int cantidad)
    {
        // Arrange
        var lineas = new List<LineaCompraModeloForCreateDTO>
        {
            new LineaCompraModeloForCreateDTO(1, cantidad)
        };

        var compraDTO = CreateValidDTO(lineas: lineas);

        // Act
        var result = await _controller.CreatePurchase(compraDTO);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(_context.ComprasModelo3Ds);
    }

    // PRUEBA 6: El modelo solicitado no existe.
    [Fact]
    public async Task CreatePurchase_ModeloInexistente_DevuelveBadRequest()
    {
        // Arrange
        var lineas = new List<LineaCompraModeloForCreateDTO>
        {
            new LineaCompraModeloForCreateDTO(9999, 1)
        };

        var compraDTO = CreateValidDTO(lineas: lineas);

        // Act
        var result = await _controller.CreatePurchase(compraDTO);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(_context.ComprasModelo3Ds);
    }

    // PRUEBA 7: Método de pago no permitido.
    [Theory]
    [InlineData(MetodoPago.Bizum)]
    [InlineData((MetodoPago)999)]
    public async Task CreatePurchase_MetodoPagoInvalido_DevuelveBadRequest(
        MetodoPago metodoPago)
    {
        // Arrange
        var compraDTO = CreateValidDTO(metodoPago: metodoPago);

        // Act
        var result = await _controller.CreatePurchase(compraDTO);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(_context.ComprasModelo3Ds);
    }

    // PRUEBA: No se permite incluir el mismo modelo dos veces.
    [Fact]
    public async Task CreatePurchase_ModeloDuplicado_DevuelveBadRequest()
    {
        // Arrange
        var lineas = new List<LineaCompraModeloForCreateDTO>
        {
            new LineaCompraModeloForCreateDTO(1, 2),
            new LineaCompraModeloForCreateDTO(1, 1)
        };

        var compraDTO = CreateValidDTO(lineas: lineas);

        // Act
        var result = await _controller.CreatePurchase(compraDTO);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(_context.ComprasModelo3Ds);
    }

}
