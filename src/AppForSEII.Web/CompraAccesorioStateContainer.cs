using System.ComponentModel.DataAnnotations;
using AppForSEII.Web.API;

namespace AppForSEII.Web;

public sealed class CompraAccesorioStateContainer
{
    private readonly List<LineaCompraAccesorioSeleccionada> lineas = new();

    public IReadOnlyList<LineaCompraAccesorioSeleccionada> Lineas => lineas;

    public DatosCompraAccesorio Datos { get; private set; } = new();

    ///Mensajes del FA 7.3 (stock insuficiente al confirmar).</summary>
    public List<string> AvisosStock { get; } = new();

    public decimal Total => lineas.Sum(linea => linea.Subtotal);

    public bool Contiene(int id) => lineas.Any(linea => linea.Accesorio.Id == id);

    public LineaCompraAccesorioSeleccionada? Linea(int id) =>
        lineas.FirstOrDefault(linea => linea.Accesorio.Id == id);

    /// Añade el accesorio con la cantidad indicada. Si ya estaba en el carrito,
    /// sustituye la cantidad. Devuelve el mensaje de error del FA 3.1 o null.
    public string? Agregar(AccesorioParaCompraDTO accesorio, int cantidad)
    {
        var error = ValidarCantidad(accesorio, cantidad);
        if (error is not null)
            return error;

        var linea = Linea(accesorio.Id);
        if (linea is null)
            lineas.Add(new LineaCompraAccesorioSeleccionada(accesorio) { Cantidad = cantidad });
        else
        {
            linea.Accesorio = accesorio;
            linea.Cantidad = cantidad;
        }

        return null;
    }

    public void Quitar(int id) => lineas.RemoveAll(linea => linea.Accesorio.Id == id);

    ///Actualiza el stock conocido de los accesorios del carrito con el catálogo recibido.
    public void ActualizarStock(IEnumerable<AccesorioParaCompraDTO> catalogo)
    {
        foreach (var accesorio in catalogo)
        {
            var linea = Linea(accesorio.Id);
            if (linea is not null)
                linea.Accesorio = accesorio;
        }
    }

    public void Limpiar()
    {
        lineas.Clear();
        AvisosStock.Clear();
        Datos = new DatosCompraAccesorio();
    }

    ///FA 3.1: la cantidad debe estar entre 1 y el stock disponible
    public static string? ValidarCantidad(AccesorioParaCompraDTO accesorio, int cantidad)
    {
        if (cantidad < 1)
            return "La cantidad debe ser al menos 1.";

        if (cantidad > accesorio.CantidadDisponible)
            return $"Solo hay {accesorio.CantidadDisponible} unidades disponibles de {accesorio.Nombre}.";

        return null;
    }
}

public sealed class DatosCompraAccesorio
{
    [Required(ErrorMessage = "Introduce tu nombre.")]
    [StringLength(50, ErrorMessage = "El nombre admite hasta 50 caracteres.")]
    public string Nombre { get; set; } = "";

    [Required(ErrorMessage = "Introduce tus apellidos.")]
    [StringLength(100, ErrorMessage = "Los apellidos admiten hasta 100 caracteres.")]
    public string Apellidos { get; set; } = "";

    [Required(ErrorMessage = "Introduce la dirección de envío.")]
    [StringLength(200, ErrorMessage = "La dirección admite hasta 200 caracteres.")]
    public string DireccionEnvio { get; set; } = "";

    [Required(ErrorMessage = "Introduce el número de teléfono.")]
    [Phone(ErrorMessage = "El número de teléfono no tiene un formato válido.")]
    [StringLength(20, ErrorMessage = "El teléfono admite hasta 20 caracteres.")]
    public string Telefono { get; set; } = "";

    [Required(ErrorMessage = "Selecciona un método de pago.")]
    public MetodoPago? MetodoPago { get; set; }
}

public sealed class LineaCompraAccesorioSeleccionada
{
    public LineaCompraAccesorioSeleccionada(AccesorioParaCompraDTO accesorio)
    {
        Accesorio = accesorio;
    }

    public AccesorioParaCompraDTO Accesorio { get; set; }

    public int Cantidad { get; set; } = 1;

    public decimal PrecioUnidad => Math.Round((decimal)Accesorio.Precio, 2, MidpointRounding.AwayFromZero);

    public decimal Subtotal => PrecioUnidad * Cantidad;
}

public static class TextosCompraAccesorio
{
    public static string Categoria(CategoriaAccesorio categoria) => categoria switch
    {
        CategoriaAccesorio.Boquillas => "Boquillas",
        CategoriaAccesorio.BasesImpresion => "Bases de impresión",
        CategoriaAccesorio.Herramientas => "Herramientas",
        CategoriaAccesorio.KitsLimpieza => "Kits de limpieza",
        CategoriaAccesorio.Repuestos => "Repuestos",
        _ => categoria.ToString()
    };

    public static string Pago(MetodoPago metodo) => metodo switch
    {
        MetodoPago.TarjetaCredito => "Tarjeta de crédito",
        MetodoPago.PayPal => "PayPal",
        MetodoPago.Bizum => "Bizum",
        _ => metodo.ToString()
    };

    public static string Precio(decimal precio) => $"{precio:0.00} €";

    public static string Precio(double precio) => Precio((decimal)precio);
}
