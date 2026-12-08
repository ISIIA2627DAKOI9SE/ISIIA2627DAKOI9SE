using AppForSEII.Web.API;

namespace AppForSEII.Web;

public sealed class ReservaStateContainer
{
    private readonly List<LineaReservaSeleccionada> lineas = new();

    public IReadOnlyList<LineaReservaSeleccionada> Lineas => lineas;

    public decimal Total => lineas.Sum(linea => linea.Subtotal);

    public bool Contiene(int id) =>
        lineas.Any(linea => linea.Impresora.Id == id);

    public void Agregar(ImpresoraParaReservaDTO impresora)
    {
        if (!Contiene(impresora.Id))
            lineas.Add(new LineaReservaSeleccionada(impresora));
    }

    public void Quitar(int id) =>
        lineas.RemoveAll(linea => linea.Impresora.Id == id);
}

public sealed class LineaReservaSeleccionada
{
    public LineaReservaSeleccionada(ImpresoraParaReservaDTO impresora)
    {
        Impresora = impresora;
    }

    public ImpresoraParaReservaDTO Impresora { get; }

    public TiempoReserva Duracion { get; set; } = TiempoReserva.UnaHora;

    public int Horas => Duracion switch
    {
        TiempoReserva.UnaHora => 1,
        TiempoReserva.DosHoras => 2,
        TiempoReserva.TresHoras => 3,
        TiempoReserva.CuatroHoras => 4,
        TiempoReserva.CincoHoras => 5,
        TiempoReserva.UnDia => 24,
        TiempoReserva.DosDias => 48,
        _ => throw new ArgumentOutOfRangeException(nameof(Duracion))
    };

    public decimal Subtotal => Math.Round(
        (decimal)Impresora.PrecioReserva + (decimal)Impresora.PrecioKilovatioHora * Horas,
        2,
        MidpointRounding.AwayFromZero);
}