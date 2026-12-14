using AppForSEII.API.Controllers;
using AppForSEII.API.DTOs.CompraModelo3DDTOs;

namespace AppForSEII.UT;

public class ComprasModelo3DCreatePurchaseController_test : AppForSEII4SqliteUT
{
    private const string Nombre = "Carlos";
    private const string Apellidos = "Sanchez";
    private const string Correo = "carlos@uclm.es";
    private const string Direccion = "Calle Universidad 10";
    private const string Descripcion = "Compra de prueba";

    public ComprasModelo3DCreatePurchaseController_test()
    {
        var dragon = new Modelo3D(1, "Dragon Medieval", "Miniaturas", FormatoModelo3D.STL, 9.99m);
        var torre = new Modelo3D(2, "Torre Medieval", "Arquitectura", FormatoModelo3D.OBJ, 14.99m);

        _context.Modelo3Ds.AddRange(dragon, torre);
        _context.SaveChanges();
    }

    private static CompraModelo3DForCreateDTO CrearSolicitud(params LineaCompraModeloForCreateDTO[] lineas)
    {
        return new CompraModelo3DForCreateDTO(Nombre, Apellidos, Correo, Direccion, Descripcion,
            MetodoPago.PayPal, lineas.ToList());
    }

    [Fact]
    [Trait("LevelTesting", "Unit Testing")]
    public async Task CreatePurchase_Valida_DevuelveDetalle()
    {
        // Arrange: subtotal = precio * licencias. Dragon 9,99 * 2 = 19,98. Torre 14,99 * 1 = 14,99
        var mock = new Mock<ILogger<ComprasModelo3DController>>();
        var controller = new ComprasModelo3DController(_context, mock.Object);
        var solicitud = CrearSolicitud(
            new LineaCompraModeloForCreateDTO(2, 1),
            new LineaCompraModeloForCreateDTO(1, 2));

        var esperado = new CompraModelo3DDetailDTO(1, DateTime.Now, Nombre, Apellidos, Correo,
            Direccion, Descripcion, 34.97m, MetodoPago.PayPal,
            new List<LineaCompraModeloDetailDTO>
            {
                new LineaCompraModeloDetailDTO(1, "Dragon Medieval", "Miniaturas", FormatoModelo3D.STL, 2, 9.99m, 19.98m),
                new LineaCompraModeloDetailDTO(2, "Torre Medieval", "Arquitectura", FormatoModelo3D.OBJ, 1, 14.99m, 14.99m)
            });

        // Act
        var resultado = await controller.CreatePurchase(solicitud);

        // Assert
        var created = Assert.IsType<CreatedAtActionResult>(resultado);
        var obtenido = Assert.IsType<CompraModelo3DDetailDTO>(created.Value);
        Assert.Equal(esperado, obtenido);
    }

    public static IEnumerable<object[]> CasosCompraErronea()
    {
        var nombreVacio = CrearSolicitud(new LineaCompraModeloForCreateDTO(1, 1));
        nombreVacio.NombreCliente = "";

        var sinModelos = CrearSolicitud();

        var cantidadInvalida = CrearSolicitud(new LineaCompraModeloForCreateDTO(1, 0));

        var metodoPagoInvalido = CrearSolicitud(new LineaCompraModeloForCreateDTO(1, 1));
        metodoPagoInvalido.MetodoPago = MetodoPago.Bizum;

        var modeloRepetido = CrearSolicitud(
            new LineaCompraModeloForCreateDTO(1, 2),
            new LineaCompraModeloForCreateDTO(1, 1));

        var modeloInexistente = CrearSolicitud(new LineaCompraModeloForCreateDTO(99, 1));

        return new List<object[]>
        {
            new object[] { nombreVacio, "El nombre del cliente es obligatorio." },
            new object[] { sinModelos, "Debe seleccionar al menos un modelo 3D." },
            new object[] { cantidadInvalida, "Las cantidades de licencias deben ser positivas." },
            new object[] { metodoPagoInvalido, "El método de pago debe ser TarjetaCredito o PayPal." },
            new object[] { modeloRepetido, "No puede incluir el mismo modelo dos veces." },
            new object[] { modeloInexistente, "Alguno de los modelos seleccionados no existe." }
        };
    }

    [Theory]
    [Trait("LevelTesting", "Unit Testing")]
    [MemberData(nameof(CasosCompraErronea))]
    public async Task CreatePurchase_Erronea_DevuelveBadRequest(CompraModelo3DForCreateDTO solicitud, string errorEsperado)
    {
        // Arrange
        var mock = new Mock<ILogger<ComprasModelo3DController>>();
        var controller = new ComprasModelo3DController(_context, mock.Object);

        // Act
        var resultado = await controller.CreatePurchase(solicitud);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var problema = Assert.IsType<ValidationProblemDetails>(badRequest.Value);
        var errorObtenido = problema.Errors.First().Value[0];
        Assert.Equal(errorEsperado, errorObtenido);
    }
}
