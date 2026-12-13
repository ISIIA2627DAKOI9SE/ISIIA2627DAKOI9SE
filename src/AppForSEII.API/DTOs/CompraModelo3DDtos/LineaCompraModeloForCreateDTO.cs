
using System.ComponentModel.DataAnnotations;

namespace AppForSEII.API.DTOs.CompraModelo3DDTOs;

public class LineaCompraModeloForCreateDTO
{
    public LineaCompraModeloForCreateDTO(
        int modelo3DId,
        int cantidadLicencias)
    {
        Modelo3DId = modelo3DId;
        CantidadLicencias = cantidadLicencias;
    }

    [Range(1, int.MaxValue)]
    public int Modelo3DId { get; set; }

    [Range(1, int.MaxValue)]
    public int CantidadLicencias { get; set; }
}
