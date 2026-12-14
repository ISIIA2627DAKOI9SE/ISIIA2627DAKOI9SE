using AppForSEII.API.Controllers;
using AppForSEII.API.DTOs.CompraModelo3DDTOs;

namespace AppForSEII.UT;

public class ComprasModelo3DDetailsController_test : AppForSEII4SqliteUT
{
    private static readonly DateTime FechaCompra = new DateTime(2026, 11, 8, 12, 0, 0);

    public ComprasModelo3DDetailsController_test()
    {
        var dragon = new Modelo3D(1, "Dragon Medieval", "Miniaturas", FormatoModelo3D.STL, 9.99m);
        var torre = new Modelo3D(2, "Torre Medieval", "Arquitectura", FormatoModelo3D.OBJ, 14.99m);

        var compra = new CompraModelo3D(1, FechaCompra, "Carlos", "Sanchez", "carlos@uclm.es",
            "Calle Universidad 10", "Compra de modelos 3D", 34.97m, MetodoPago.PayPal);

        //se añade primero la torre para comprobar que las líneas salen ordenadas por modelo
        compra.LineasCompraModelo.Add(new LineaCompraModelo(0, 1, 14.99m, 14.99m) { Modelo3D = torre });
        compra.LineasCompraModelo.Add(new LineaCompraModelo(0, 2, 9.99m, 19.98m) { Modelo3D = dragon });

        _context.Modelo3Ds.AddRange(dragon, torre);
        _context.ComprasModelo3Ds.Add(compra);
        _context.SaveChanges();
    }

    [Fact]
    [Trait("LevelTesting", "Unit Testing")]
    public async Task GetPurchase_Existente_DevuelveDetalle()
    {
        // Arrange: contexto nuevo para que el controlador cargue las relaciones
        using var context = CreateContext();
        var mock = new Mock<ILogger<ComprasModelo3DController>>();
        var controller = new ComprasModelo3DController(context, mock.Object);

        var esperado = new CompraModelo3DDetailDTO(1, FechaCompra, "Carlos", "Sanchez",
            "carlos@uclm.es", "Calle Universidad 10", "Compra de modelos 3D", 34.97m, MetodoPago.PayPal,
            new List<LineaCompraModeloDetailDTO>
            {
                new LineaCompraModeloDetailDTO(1, "Dragon Medieval", "Miniaturas", FormatoModelo3D.STL, 2, 9.99m, 19.98m),
                new LineaCompraModeloDetailDTO(2, "Torre Medieval", "Arquitectura", FormatoModelo3D.OBJ, 1, 14.99m, 14.99m)
            });

        // Act
        var resultado = await controller.GetPurchase(1);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(resultado);
        var obtenido = Assert.IsType<CompraModelo3DDetailDTO>(ok.Value);
        Assert.Equal(esperado, obtenido);
    }

    [Fact]
    [Trait("LevelTesting", "Unit Testing")]
    public async Task GetPurchase_Inexistente_DevuelveNotFound()
    {
        // Arrange
        var mock = new Mock<ILogger<ComprasModelo3DController>>();
        var controller = new ComprasModelo3DController(_context, mock.Object);

        // Act
        var resultado = await controller.GetPurchase(9999);

        // Assert
        Assert.IsType<NotFoundResult>(resultado);
    }
}
