using AppForSEII.API.Data;
using AppForSEII.API.Models;
using AppForSEII.API.DTOs.CompraModelo3DDTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppForSEII.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ComprasModelo3DController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ComprasModelo3DController> _logger;

    public ComprasModelo3DController(ApplicationDbContext context, ILogger<ComprasModelo3DController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet]
    [Route("[action]")]
    [ProducesResponseType(typeof(IList<Modelo3DForPurchaseDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetModelsForPurchase(string? nombre, string? categoria)
    {
        var modelos = await _context.Modelo3Ds
            .Where(m => (string.IsNullOrEmpty(nombre) || m.Nombre.Contains(nombre))
                && (string.IsNullOrEmpty(categoria) || m.Categoria == categoria))
            .OrderBy(m => m.Id)
            .Select(m => new Modelo3DForPurchaseDTO(m.Id, m.Nombre, m.Categoria, m.Formato, m.Precio,
                m.LicenciasModelo3D.OrderBy(l => l.Id).Select(l => l.Nombre).ToList()))
            .ToListAsync();

        return Ok(modelos);
    }

    [HttpGet]
    [Route("[action]/{id}")]
    [ProducesResponseType(typeof(CompraModelo3DDetailDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPurchase(int id)
    {
        var compra = await _context.ComprasModelo3Ds
            .Where(c => c.Id == id)
            .Include(c => c.LineasCompraModelo) //join con LineasCompraModelo
                .ThenInclude(l => l.Modelo3D) //y después con Modelo3D
            .Select(c => new CompraModelo3DDetailDTO(c.Id, c.FechaCompra, c.NombreCliente,
                c.ApellidosCliente, c.CorreoElectronico, c.DireccionFacturacion, c.Descripcion,
                c.PrecioTotal, c.MetodoPago,
                c.LineasCompraModelo
                    .OrderBy(l => l.Modelo3DId)
                    .Select(l => new LineaCompraModeloDetailDTO(l.Modelo3D.Id, l.Modelo3D.Nombre,
                        l.Modelo3D.Categoria, l.Modelo3D.Formato, l.CantidadLicencias,
                        l.PrecioUnidad, l.Subtotal)).ToList()))
            .FirstOrDefaultAsync();

        if (compra == null)
        {
            _logger.LogError($"Error: la compra con id {id} no existe");
            return NotFound();
        }

        return Ok(compra);
    }

    [HttpPost]
    [Route("[action]")]
    [ProducesResponseType(typeof(CompraModelo3DDetailDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreatePurchase(CompraModelo3DForCreateDTO compraDTO)
    {
        //las validaciones de CompraModelo3DForCreateDTO ya se comprueban antes de ejecutar el método
        if (string.IsNullOrWhiteSpace(compraDTO.NombreCliente))
            ModelState.AddModelError("NombreCliente", "El nombre del cliente es obligatorio.");

        if (string.IsNullOrWhiteSpace(compraDTO.ApellidosCliente))
            ModelState.AddModelError("ApellidosCliente", "Los apellidos del cliente son obligatorios.");

        if (string.IsNullOrWhiteSpace(compraDTO.CorreoElectronico))
            ModelState.AddModelError("CorreoElectronico", "El correo electrónico es obligatorio.");

        if (string.IsNullOrWhiteSpace(compraDTO.DireccionFacturacion))
            ModelState.AddModelError("DireccionFacturacion", "La dirección de facturación es obligatoria.");

        if (compraDTO.MetodoPago != MetodoPago.TarjetaCredito && compraDTO.MetodoPago != MetodoPago.PayPal)
            ModelState.AddModelError("MetodoPago", "El método de pago debe ser TarjetaCredito o PayPal.");

        if (compraDTO.Lineas.Count == 0)
            ModelState.AddModelError("Lineas", "Debe seleccionar al menos un modelo 3D.");

        if (compraDTO.Lineas.Any(l => l.CantidadLicencias <= 0))
            ModelState.AddModelError("Lineas", "Las cantidades de licencias deben ser positivas.");

        var ids = compraDTO.Lineas.Select(l => l.Modelo3DId).ToList();
        if (ids.Distinct().Count() != ids.Count)
            ModelState.AddModelError("Lineas", "No puede incluir el mismo modelo dos veces.");

        if (ModelState.ErrorCount > 0)
            return BadRequest(new ValidationProblemDetails(ModelState));

        var modelos = _context.Modelo3Ds
            .Where(m => ids.Contains(m.Id))
            .ToList();

        var compra = new CompraModelo3D(0, DateTime.Now, compraDTO.NombreCliente,
            compraDTO.ApellidosCliente, compraDTO.CorreoElectronico, compraDTO.DireccionFacturacion,
            compraDTO.Descripcion, 0m, compraDTO.MetodoPago);

        var lineasDetalle = new List<LineaCompraModeloDetailDTO>();

        foreach (var item in compraDTO.Lineas.OrderBy(l => l.Modelo3DId))
        {
            Modelo3D? modelo = modelos.FirstOrDefault(m => m.Id == item.Modelo3DId);
            //si el modelo no está en la base de datos
            if (modelo == null)
            {
                ModelState.AddModelError("Lineas", "Alguno de los modelos seleccionados no existe.");
            }
            else
            {
                decimal subtotal = modelo.Precio * item.CantidadLicencias;
                var linea = new LineaCompraModelo(0, item.CantidadLicencias, modelo.Precio, subtotal);
                linea.Modelo3D = modelo;
                compra.LineasCompraModelo.Add(linea);

                lineasDetalle.Add(new LineaCompraModeloDetailDTO(modelo.Id, modelo.Nombre,
                    modelo.Categoria, modelo.Formato, item.CantidadLicencias, modelo.Precio, subtotal));
            }
        }
        compra.PrecioTotal = compra.LineasCompraModelo.Sum(l => l.Subtotal);

        //si algún modelo no existe
        if (ModelState.ErrorCount > 0)
            return BadRequest(new ValidationProblemDetails(ModelState));

        _context.Add(compra);

        try
        {
            //se guardan la compra y sus líneas
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
            return Conflict("Error" + ex.Message);
        }

        var detalle = new CompraModelo3DDetailDTO(compra.Id, compra.FechaCompra, compra.NombreCliente,
            compra.ApellidosCliente, compra.CorreoElectronico, compra.DireccionFacturacion,
            compra.Descripcion, compra.PrecioTotal, compra.MetodoPago, lineasDetalle);

        return CreatedAtAction("GetPurchase", new { id = compra.Id }, detalle);
    }
}
