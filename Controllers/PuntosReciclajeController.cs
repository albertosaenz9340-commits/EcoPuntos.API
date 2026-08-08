using EcoPuntos.API.Data;
using EcoPuntos.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoPuntos.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class PuntosReciclajeController : ControllerBase
{
    private readonly AppDbContext _context;

    public PuntosReciclajeController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>Obtiene todos los puntos de reciclaje registrados.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<PuntoReciclaje>>> GetPuntos()
    {
        return await _context.PuntosReciclaje.AsNoTracking().ToListAsync();
    }

    /// <summary>Obtiene un punto de reciclaje por id, incluyendo sus residuos aceptados.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PuntoReciclaje>> GetPunto(int id)
    {
        var punto = await _context.PuntosReciclaje
            .Include(p => p.ResiduosAceptados)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (punto == null)
            return NotFound(new { mensaje = $"No se encontró el punto de reciclaje con id {id}." });

        return Ok(punto);
    }

    /// <summary>Crea un nuevo punto de reciclaje.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PuntoReciclaje>> CreatePunto(PuntoReciclaje punto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        _context.PuntosReciclaje.Add(punto);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetPunto), new { id = punto.Id }, punto);
    }

    /// <summary>Actualiza un punto de reciclaje existente.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePunto(int id, PuntoReciclaje punto)
    {
        if (id != punto.Id) return BadRequest(new { mensaje = "El id de la ruta no coincide con el del cuerpo." });

        var existe = await _context.PuntosReciclaje.AnyAsync(p => p.Id == id);
        if (!existe) return NotFound(new { mensaje = $"No se encontró el punto de reciclaje con id {id}." });

        _context.Entry(punto).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Elimina un punto de reciclaje (y en cascada sus residuos asociados).</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePunto(int id)
    {
        var punto = await _context.PuntosReciclaje.FindAsync(id);
        if (punto == null) return NotFound(new { mensaje = $"No se encontró el punto de reciclaje con id {id}." });

        _context.PuntosReciclaje.Remove(punto);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
