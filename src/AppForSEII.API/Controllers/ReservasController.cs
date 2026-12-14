using AppForSEII.API.Data;
using AppForSEII.API.DTOs.ReservaDTOs;
using AppForSEII.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppForSEII.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ReservasController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ReservasController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [Route("[action]")]
    [ProducesResponseType(typeof(ReservaDetalleDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetReserva(int id)
    {
        var reserva = await _context.ReservaImpresoras
            .Where(r => r.Id == id)
            .Include(r => r.LineasReserva) //join con LineasReserva
                .ThenInclude(lr => lr.Impresora3D) //y después con Impresora3D
            .Select(r => new ReservaDetalleDTO(r.Id, r.FechaReserva, r.NombreCliente,
                r.ApellidosCliente, r.DireccionFacturacion, r.MetodoPago, r.PrecioTotal,
                r.LineasReserva
                    .OrderBy(lr => lr.Impresora3DId)
                    .Select(lr => new LineaReservaDetalleDTO(lr.Impresora3DId,
                        lr.Impresora3D.Nombre, lr.Impresora3D.Modelo, lr.Impresora3D.Tipo,
                        lr.Impresora3D.Descripcion, lr.PrecioKilovatioHoraAplicado,
                        lr.PrecioReservaAplicado, lr.TiempoReserva, lr.PrecioSubtotal)).ToList()))
            .FirstOrDefaultAsync();

        if (reserva == null)
            return NotFound();

        return Ok(reserva);
    }

    [HttpPost]
    [Route("[action]")]
    [ProducesResponseType(typeof(ReservaDetalleDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> CreateReserva(ReservaCrearDTO reservaCrear)
    {
        //las validaciones de ReservaCrearDTO ya se comprueban antes de ejecutar el método
        if (reservaCrear.LineasReserva.Count == 0)
            ModelState.AddModelError("LineasReserva", "Debes seleccionar al menos una impresora.");

        if (!Enum.IsDefined(typeof(MetodoPago), reservaCrear.MetodoPago ?? (MetodoPago)(-1)))
            ModelState.AddModelError("MetodoPago", "Debes seleccionar un método de pago válido.");

        if (reservaCrear.LineasReserva.Any(lr => !Enum.IsDefined(typeof(TiempoReserva), lr.TiempoReserva)))
            ModelState.AddModelError("LineasReserva", "El tiempo de reserva no es válido.");

        var idsImpresoras = reservaCrear.LineasReserva.Select(lr => lr.Impresora3DId).ToList();
        if (idsImpresoras.Distinct().Count() != idsImpresoras.Count)
            ModelState.AddModelError("LineasReserva", "No puedes incluir la misma impresora más de una vez.");

        var cliente = _context.Clientes.FirstOrDefault(c => c.UserName == reservaCrear.ClienteUserName);
        if (cliente == null)
            ModelState.AddModelError("ClienteUserName", "El usuario indicado no está registrado como cliente.");
       
        if (reservaCrear.DireccionFacturacion.StartsWith("C/"))
            ModelState.AddModelError("DireccionFacturacion", "¡Error! La dirección de facturación no puede contener abreviaturas.");   
        

        if (ModelState.ErrorCount > 0)
            return BadRequest(new ValidationProblemDetails(ModelState));

        var impresoras = _context.Impresora3Ds
            .Where(i => idsImpresoras.Contains(i.Id))
            .ToList();

        var reserva = new ReservaImpresora(0, DateTime.Now, reservaCrear.NombreCliente,
            reservaCrear.ApellidosCliente, reservaCrear.DireccionFacturacion, 0m,
            reservaCrear.MetodoPago!.Value);
        reserva.Cliente = cliente!;

        var lineasDetalle = new List<LineaReservaDetalleDTO>();

        foreach (var item in reservaCrear.LineasReserva.OrderBy(lr => lr.Impresora3DId))
        {
            Impresora3D? impresora = impresoras.FirstOrDefault(i => i.Id == item.Impresora3DId);
            //si la impresora no está en la base de datos
            if (impresora == null)
            {
                ModelState.AddModelError("LineasReserva", $"La impresora con identificador {item.Impresora3DId} ya no existe.");
            }
            else
            {
                //precio fijo de la reserva + precio por hora según la duración elegida
                decimal subtotal = impresora.PrecioReserva + impresora.PrecioKilovatioHora * Horas(item.TiempoReserva);

                var linea = new LineaReserva(0, item.TiempoReserva, subtotal);
                linea.PrecioKilovatioHoraAplicado = impresora.PrecioKilovatioHora;
                linea.PrecioReservaAplicado = impresora.PrecioReserva;
                linea.Impresora3D = impresora;
                reserva.LineasReserva.Add(linea);

                lineasDetalle.Add(new LineaReservaDetalleDTO(impresora.Id, impresora.Nombre,
                    impresora.Modelo, impresora.Tipo, impresora.Descripcion,
                    impresora.PrecioKilovatioHora, impresora.PrecioReserva,
                    item.TiempoReserva, subtotal));
            }
        }
        reserva.PrecioTotal = reserva.LineasReserva.Sum(lr => lr.PrecioSubtotal);

        //si alguna impresora no existe
        if (ModelState.ErrorCount > 0)
            return BadRequest(new ValidationProblemDetails(ModelState));

        _context.Add(reserva);

        try
        {
            //se guardan la reserva y sus líneas
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            return Conflict("Error" + ex.Message);
        }

        var detalle = new ReservaDetalleDTO(reserva.Id, reserva.FechaReserva,
            reserva.NombreCliente, reserva.ApellidosCliente, reserva.DireccionFacturacion,
            reserva.MetodoPago, reserva.PrecioTotal, lineasDetalle);

        return CreatedAtAction("GetReserva", new { id = reserva.Id }, detalle);
    }

    private static int Horas(TiempoReserva tiempo) => tiempo switch
    {
        TiempoReserva.UnDia => 24,
        TiempoReserva.DosDias => 48,
        _ => (int)tiempo + 1 //de UnaHora (1) a CincoHoras (5)
    };
}
