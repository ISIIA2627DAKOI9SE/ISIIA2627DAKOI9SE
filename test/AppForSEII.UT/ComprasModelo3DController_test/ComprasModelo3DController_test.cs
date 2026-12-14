using AppForSEII.API.Controllers;
using AppForSEII.API.DTOs.CompraModelo3DDTOs;

namespace AppForSEII.UT;

public class ComprasModelo3DController_test : AppForSEII4SqliteUT
{
    public ComprasModelo3DController_test()
    {
        var fechaExpiracion = new DateTime(2027, 12, 31);

        var dragon = new Modelo3D(1, "Dragon Medieval", "Miniaturas", FormatoModelo3D.STL, 9.99m);
        dragon.LicenciasModelo3D.Add(new LicenciaModelo3D(1, "Licencia Personal", fechaExpiracion));
        dragon.LicenciasModelo3D.Add(new LicenciaModelo3D(2, "Licencia Comercial", fechaExpiracion));

        var torre = new Modelo3D(2, "Torre Medieval", "Arquitectura", FormatoModelo3D.OBJ, 14.99m);
        torre.LicenciasModelo3D.Add(new LicenciaModelo3D(3, "Licencia Comercial", fechaExpiracion));

        var soporte = new Modelo3D(3, "Soporte Auriculares", "Accesorios", FormatoModelo3D.TresMF, 4.99m);
        soporte.LicenciasModelo3D.Add(new LicenciaModelo3D(4, "Licencia Profesional", fechaExpiracion));

        _context.Modelo3Ds.AddRange(dragon, torre, soporte);
        _context.SaveChanges();
    }

    public static IEnumerable<object?[]> CasosSelect()
    {
        var dragon = new Modelo3DForPurchaseDTO(1, "Dragon Medieval", "Miniaturas",
            FormatoModelo3D.STL, 9.99m, new List<string> { "Licencia Personal", "Licencia Comercial" });
        var torre = new Modelo3DForPurchaseDTO(2, "Torre Medieval", "Arquitectura",
            FormatoModelo3D.OBJ, 14.99m, new List<string> { "Licencia Comercial" });
        var soporte = new Modelo3DForPurchaseDTO(3, "Soporte Auriculares", "Accesorios",
            FormatoModelo3D.TresMF, 4.99m, new List<string> { "Licencia Profesional" });

        return new List<object?[]>
        {
            //sin filtros: todos los modelos
            new object?[] { null, null, new List<Modelo3DForPurchaseDTO> { dragon, torre, soporte } },
            //filtro por nombre
            new object?[] { "Dragon", null, new List<Modelo3DForPurchaseDTO> { dragon } },
            //filtro por categoría
            new object?[] { null, "Arquitectura", new List<Modelo3DForPurchaseDTO> { torre } },
            //los dos filtros sin coincidencias
            new object?[] { "Dragon", "Arquitectura", new List<Modelo3DForPurchaseDTO>() }
        };
    }

    [Theory]
    [Trait("LevelTesting", "Unit Testing")]
    [MemberData(nameof(CasosSelect))]
    public async Task GetModelsForPurchase_DevuelveModelosEsperados(string? nombre, string? categoria,
        IList<Modelo3DForPurchaseDTO> esperados)
    {
        // Arrange
        var mock = new Mock<ILogger<ComprasModelo3DController>>();
        var controller = new ComprasModelo3DController(_context, mock.Object);

        // Act
        var resultado = await controller.GetModelsForPurchase(nombre, categoria);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(resultado);
        var obtenidos = Assert.IsType<List<Modelo3DForPurchaseDTO>>(ok.Value);
        Assert.Equal(esperados, obtenidos);
    }
}
