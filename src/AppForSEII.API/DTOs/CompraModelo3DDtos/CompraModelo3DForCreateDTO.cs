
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

    [Required(ErrorMessage = "El nombre del cliente es obligatorio.")]
    public string NombreCliente { get; set; }

    [Required(ErrorMessage = "Los apellidos del cliente son obligatorios.")]
    public string ApellidosCliente { get; set; }

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo electrónico no es válido.")]
    public string CorreoElectronico { get; set; }

    [Required(ErrorMessage = "La dirección de facturación es obligatoria.")]
    public string DireccionFacturacion { get; set; }

    public string? Descripcion { get; set; }

    [EnumDataType(typeof(MetodoPago), ErrorMessage = "El método de pago debe ser TarjetaCredito o PayPal.")]
    public MetodoPago MetodoPago { get; set; }

    [Required(ErrorMessage = "Debe seleccionar al menos un modelo 3D.")]
    [MinLength(1, ErrorMessage = "Debe seleccionar al menos un modelo 3D.")]
    public IList<LineaCompraModeloForCreateDTO> Lineas { get; set; }

    public override bool Equals(object? obj)
    {
        return obj is CompraModelo3DForCreateDTO other
            && NombreCliente == other.NombreCliente
            && ApellidosCliente == other.ApellidosCliente
            && CorreoElectronico == other.CorreoElectronico
            && DireccionFacturacion == other.DireccionFacturacion
            && Descripcion == other.Descripcion
            && MetodoPago == other.MetodoPago
            && (Lineas ?? new List<LineaCompraModeloForCreateDTO>())
                .SequenceEqual(other.Lineas ?? new List<LineaCompraModeloForCreateDTO>());
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(NombreCliente);
        hash.Add(ApellidosCliente);
        hash.Add(CorreoElectronico);
        hash.Add(DireccionFacturacion);
        hash.Add(Descripcion);
        hash.Add(MetodoPago);
        foreach (var linea in Lineas ?? new List<LineaCompraModeloForCreateDTO>())
        {
            hash.Add(linea);
        }
        return hash.ToHashCode();
    }
}
