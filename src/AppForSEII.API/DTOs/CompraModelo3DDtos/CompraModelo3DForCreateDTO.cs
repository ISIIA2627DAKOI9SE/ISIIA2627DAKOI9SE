
using System.ComponentModel.DataAnnotations;
using AppForSEII.API.Models;

namespace AppForSEII.API.DTOs.CompraModelo3DDTOs;

public class CompraModelo3DForCreateDTO
{
    public CompraModelo3DForCreateDTO(
        string nombreCliente,
        string apellidosCliente,
        string correoElectronico,
        string direccionFacturacion,
        string? descripcion,
        MetodoPago metodoPago,
        IList<LineaCompraModeloForCreateDTO> lineas)
    {
        NombreCliente = nombreCliente;
        ApellidosCliente = apellidosCliente;
        CorreoElectronico = correoElectronico;
        DireccionFacturacion = direccionFacturacion;
        Descripcion = descripcion;
        MetodoPago = metodoPago;
        Lineas = lineas;
    }

    [Required]
    public string NombreCliente { get; set; }

    [Required]
    public string ApellidosCliente { get; set; }

    [Required]
    [EmailAddress]
    public string CorreoElectronico { get; set; }

    [Required]
    public string DireccionFacturacion { get; set; }

    public string? Descripcion { get; set; }

    [EnumDataType(typeof(MetodoPago))]
    public MetodoPago MetodoPago { get; set; }

    [Required]
    [MinLength(1)]
    public IList<LineaCompraModeloForCreateDTO> Lineas { get; set; }
}
