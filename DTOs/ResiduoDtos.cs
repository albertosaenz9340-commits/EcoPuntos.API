namespace EcoPuntos.API.DTOs;

/// <summary>DTO de salida para un residuo, incluye el nombre del punto asociado.</summary>
public class ResiduoResponseDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public bool EsReciclable { get; set; }
    public int PuntoReciclajeId { get; set; }
    public string? PuntoReciclajeNombre { get; set; }
}

/// <summary>DTO de entrada para crear/actualizar un residuo.</summary>
public class ResiduoRequestDto
{
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public bool EsReciclable { get; set; }
    public int PuntoReciclajeId { get; set; }
}

/// <summary>
/// Recomendación estructurada generada por la IA (Groq) para un residuo.
/// Se exige a la IA que responda siempre en este formato JSON (nunca texto plano),
/// según la observación del profesor.
/// </summary>
public class RecomendacionIADto
{
    /// <summary>Cómo preparar el residuo antes de desecharlo (limpieza, desarmado, etc.).</summary>
    public string Preparacion { get; set; } = string.Empty;

    /// <summary>Cómo separarlo correctamente de otros materiales.</summary>
    public string Separacion { get; set; } = string.Empty;

    /// <summary>Cómo almacenarlo mientras se lleva al punto de reciclaje.</summary>
    public string Almacenamiento { get; set; } = string.Empty;

    /// <summary>Riesgos asociados a un mal manejo del residuo (salud, ambiental, etc.).</summary>
    public string Riesgos { get; set; } = string.Empty;

    /// <summary>Disposición final recomendada (a qué punto/proceso debe ir).</summary>
    public string DisposicionFinal { get; set; } = string.Empty;
}

/// <summary>DTO de salida para el resultado del análisis con IA (Groq).</summary>
public class AnalisisResiduoResponseDto
{
    public int ResiduoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public RecomendacionIADto Recomendacion { get; set; } = new();
}
