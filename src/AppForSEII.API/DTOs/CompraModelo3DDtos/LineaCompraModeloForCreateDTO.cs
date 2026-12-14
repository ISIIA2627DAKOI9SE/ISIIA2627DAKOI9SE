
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

    public override bool Equals(object? obj)
    {
        return obj is LineaCompraModeloForCreateDTO other
            && Modelo3DId == other.Modelo3DId
            && CantidadLicencias == other.CantidadLicencias;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Modelo3DId, CantidadLicencias);
    }
}
