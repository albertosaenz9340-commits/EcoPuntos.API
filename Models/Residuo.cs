using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace EcoPuntos.API.Models;

/// <summary>
/// Representa un tipo de residuo/material asociado a un punto de reciclaje.
/// </summary>
public class Residuo
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre del residuo es obligatorio.")]
    [MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La categoría es obligatoria.")]
    [MaxLength(50)]
    public string Categoria { get; set; } = string.Empty; // Vidrio, Plástico, Cartón, Orgánico, etc.

    public bool EsReciclable { get; set; }

    // Clave foránea
    [Required]
    public int PuntoReciclajeId { get; set; }

    [JsonIgnore]
    public PuntoReciclaje? PuntoReciclaje { get; set; }
}
