using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace EcoPuntos.API.Models;

/// <summary>
/// Representa un punto físico de acopio/reciclaje (ODS 12).
/// </summary>
public class PuntoReciclaje
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre del punto es obligatorio.")]
    [MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La dirección es obligatoria.")]
    [MaxLength(250)]
    public string Direccion { get; set; } = string.Empty;

    [Required(ErrorMessage = "La ciudad es obligatoria.")]
    [MaxLength(100)]
    public string Ciudad { get; set; } = string.Empty;

    // Relación 1:N -> Un punto acepta múltiples tipos de residuo.
    // [JsonIgnore] evita ciclos de serialización Punto -> Residuo -> Punto -> ...
    [JsonIgnore]
    public List<Residuo> ResiduosAceptados { get; set; } = new();
}
