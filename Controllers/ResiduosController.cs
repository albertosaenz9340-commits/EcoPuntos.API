using EcoPuntos.API.Data;
using EcoPuntos.API.DTOs;
using EcoPuntos.API.Models;
using EcoPuntos.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoPuntos.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ResiduosController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly GroqService _groqService;

    public ResiduosController(AppDbContext context, GroqService groqService)
    {
        _context = context;
        _groqService = groqService;
    }

    /// <summary>Obtiene todos los residuos registrados, incluyendo el punto de reciclaje al que pertenecen.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ResiduoResponseDto>>> GetResiduos()
    {
        var residuos = await _context.Residuos
            .Include(r => r.PuntoReciclaje)
            .AsNoTracking()
            .Select(r => ToDto(r))
            .ToListAsync();

        return Ok(residuos);
    }

    /// <summary>Obtiene un residuo por id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResiduoResponseDto>> GetResiduo(int id)
    {
        var residuo = await _context.Residuos
            .Include(r => r.PuntoReciclaje)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (residuo == null)
            return NotFound(new { mensaje = "Residuo no encontrado" });

        return Ok(ToDto(residuo));
    }

    /// <summary>Crea un nuevo residuo asociado a un punto de reciclaje existente.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResiduoResponseDto>> CreateResiduo(ResiduoRequestDto dto)
    {
        var puntoExiste = await _context.PuntosReciclaje.AnyAsync(p => p.Id == dto.PuntoReciclajeId);
        if (!puntoExiste)
            return BadRequest(new { mensaje = $"No existe un punto de reciclaje con id {dto.PuntoReciclajeId}." });

        var residuo = new Residuo
        {
            Nombre = dto.Nombre,
            Categoria = dto.Categoria,
            EsReciclable = dto.EsReciclable,
            PuntoReciclajeId = dto.PuntoReciclajeId
        };

        _context.Residuos.Add(residuo);
        await _context.SaveChangesAsync();

        await _context.Entry(residuo).Reference(r => r.PuntoReciclaje).LoadAsync();

        return CreatedAtAction(nameof(GetResiduo), new { id = residuo.Id }, ToDto(residuo));
    }

    /// <summary>Actualiza un residuo existente.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateResiduo(int id, ResiduoRequestDto dto)
    {
        var residuo = await _context.Residuos.FindAsync(id);
        if (residuo == null)
            return NotFound(new { mensaje = "Residuo no encontrado" });

        var puntoExiste = await _context.PuntosReciclaje.AnyAsync(p => p.Id == dto.PuntoReciclajeId);
        if (!puntoExiste)
            return BadRequest(new { mensaje = $"No existe un punto de reciclaje con id {dto.PuntoReciclajeId}." });

        residuo.Nombre = dto.Nombre;
        residuo.Categoria = dto.Categoria;
        residuo.EsReciclable = dto.EsReciclable;
        residuo.PuntoReciclajeId = dto.PuntoReciclajeId;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Elimina un residuo.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteResiduo(int id)
    {
        var residuo = await _context.Residuos.FindAsync(id);
        if (residuo == null)
            return NotFound(new { mensaje = "Residuo no encontrado" });

        _context.Residuos.Remove(residuo);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>
    /// Endpoint de integración con IA (Groq): genera una recomendación ESTRUCTURADA en JSON
    /// (preparación, separación, almacenamiento, riesgos y disposición final) para el residuo
    /// indicado, usando el modelo llama-3.1-8b-instant.
    /// </summary>
    [HttpPost("{id:int}/analizar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AnalisisResiduoResponseDto>> AnalizarResiduo(int id)
    {
        var residuo = await _context.Residuos.FindAsync(id);
        if (residuo == null)
            return NotFound(new { mensaje = "Residuo no encontrado para analizar." });

        var recomendacion = await _groqService.AnalizarResiduoAsync(residuo.Nombre, residuo.Categoria);

        return Ok(new AnalisisResiduoResponseDto
        {
            ResiduoId = residuo.Id,
            Nombre = residuo.Nombre,
            Categoria = residuo.Categoria,
            Recomendacion = recomendacion
        });
    }

    private static ResiduoResponseDto ToDto(Residuo r) => new()
    {
        Id = r.Id,
        Nombre = r.Nombre,
        Categoria = r.Categoria,
        EsReciclable = r.EsReciclable,
        PuntoReciclajeId = r.PuntoReciclajeId,
        PuntoReciclajeNombre = r.PuntoReciclaje?.Nombre
    };
}
