using AppForSEII.API.Models;

namespace AppForSEII.API.DTOs.ReservaDTOs;

public class ReservaDetalleDTO
{
    public ReservaDetalleDTO()
    {
    }

    public ReservaDetalleDTO(
        int id,
        DateTime fechaReserva,
        string nombreCliente,
        string apellidosCliente,
        string direccionFacturacion,
        MetodoPago metodoPago,
        decimal precioTotal,
        IList<LineaReservaDetalleDTO> lineasReserva)
    {
        Id = id;
        FechaReserva = fechaReserva;
        NombreCliente = nombreCliente;
        ApellidosCliente = apellidosCliente;
        DireccionFacturacion = direccionFacturacion;
        MetodoPago = metodoPago;
        PrecioTotal = precioTotal;
        LineasReserva = lineasReserva;
    }

    public int Id { get; set; }

    public DateTime FechaReserva { get; set; }

    public string NombreCliente { get; set; } = string.Empty;

    public string ApellidosCliente { get; set; } = string.Empty;

    public string DireccionFacturacion { get; set; } = string.Empty;

    public MetodoPago MetodoPago { get; set; }

    public decimal PrecioTotal { get; set; }

    public IList<LineaReservaDetalleDTO> LineasReserva { get; set; }
        = new List<LineaReservaDetalleDTO>();

    // La fecha de una reserva nueva se genera con DateTime.Now en el
    // controlador, así que se admite una diferencia de hasta un minuto.
    private static bool CompararFechas(DateTime fecha1, DateTime fecha2)
    {
        return (fecha1 - fecha2).Duration() < TimeSpan.FromMinutes(1);
    }

    public override bool Equals(object? obj)
    {
        return obj is ReservaDetalleDTO otra
            && Id == otra.Id
            && CompararFechas(FechaReserva, otra.FechaReserva)
            && NombreCliente == otra.NombreCliente
            && ApellidosCliente == otra.ApellidosCliente
            && DireccionFacturacion == otra.DireccionFacturacion
            && MetodoPago == otra.MetodoPago
            && PrecioTotal == otra.PrecioTotal
            && ((LineasReserva == null && otra.LineasReserva == null)
                || (LineasReserva != null && otra.LineasReserva != null
                    && LineasReserva.SequenceEqual(otra.LineasReserva)));
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();

        hash.Add(Id);
        // FechaReserva no se incluye porque Equals la compara con margen.
        hash.Add(NombreCliente);
        hash.Add(ApellidosCliente);
        hash.Add(DireccionFacturacion);
        hash.Add(MetodoPago);
        hash.Add(PrecioTotal);

        foreach (var linea in LineasReserva ?? new List<LineaReservaDetalleDTO>())
        {
            hash.Add(linea);
        }

        return hash.ToHashCode();
    }
}