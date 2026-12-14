
using AppForSEII.API.Models;

namespace AppForSEII.API.DTOs.CompraModelo3DDTOs;

public class Modelo3DForPurchaseDTO
{
    public Modelo3DForPurchaseDTO(
        int id,
        string nombre,
        string categoria,
        FormatoModelo3D formato,
        decimal precio,
        IList<string> licencias)
    {
        Id = id;
        Nombre = nombre;
        Categoria = categoria;
        Formato = formato;
        Precio = precio;
        Licencias = licencias;
    }

    public int Id { get; set; }
    public string Nombre { get; set; }
    public string Categoria { get; set; }
    public FormatoModelo3D Formato { get; set; }
    public decimal Precio { get; set; }
    public IList<string> Licencias { get; set; }

    public override bool Equals(object? obj)
    {
        return obj is Modelo3DForPurchaseDTO other
            && Id == other.Id
            && Nombre == other.Nombre
            && Categoria == other.Categoria
            && Formato == other.Formato
            && Precio == other.Precio
            && (Licencias ?? new List<string>()).SequenceEqual(other.Licencias ?? new List<string>());
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();

        hash.Add(Id);
        hash.Add(Nombre);
        hash.Add(Categoria);
        hash.Add(Formato);
        hash.Add(Precio);

        foreach (var licencia in Licencias ?? new List<string>())
        {
            hash.Add(licencia);
        }

        return hash.ToHashCode();
    }
}
