using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SimSetup.Api.Data;
using SimSetup.Shared.DTOs;
using SimSetup.Shared.Models;

namespace SimSetup.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class TracksController(AppDbContext context, ILogger<TracksController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<TrackDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TrackDto>>> GetTracks()
    {
        var tracks = await context.Tracks
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TrackDto
            {
                Id = t.Id,
                Name = t.Name,
                Country = t.Country,
                LengthKm = t.LengthKm
            })
            .ToListAsync();

        return Ok(tracks);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TrackDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TrackDto>> GetTrack(int id)
    {
        var track = await context.Tracks
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TrackDto
            {
                Id = t.Id,
                Name = t.Name,
                Country = t.Country,
                LengthKm = t.LengthKm
            })
            .FirstOrDefaultAsync();

        if (track == null)
        {
            logger.LogWarning("Track with ID {TrackId} not found.", id);
            return NotFound(new { message = $"Track with ID {id} was not found." });
        }

        return Ok(track);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TrackDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TrackDto>> CreateTrack([FromBody] TrackCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var track = new Track(dto.Name, dto.Country, dto.LengthKm);
        context.Tracks.Add(track);
        await context.SaveChangesAsync();

        logger.LogInformation("Track created: {Name} (ID: {TrackId})", track.Name, track.Id);

        var resultDto = new TrackDto
        {
            Id = track.Id,
            Name = track.Name,
            Country = track.Country,
            LengthKm = track.LengthKm
        };

        return CreatedAtAction(nameof(GetTrack), new { id = track.Id }, resultDto);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTrack(int id, [FromBody] TrackCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var track = await context.Tracks.FindAsync(id);
        if (track == null)
            return NotFound(new { message = $"Track with ID {id} was not found." });

        track.UpdateDetails(dto.Name, dto.Country, dto.LengthKm);
        await context.SaveChangesAsync();

        logger.LogInformation("Track updated: ID {TrackId}", id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTrack(int id)
    {
        var track = await context.Tracks.FindAsync(id);
        if (track == null)
            return NotFound(new { message = $"Track with ID {id} was not found." });

        context.Tracks.Remove(track);
        await context.SaveChangesAsync();

        logger.LogInformation("Track deleted: ID {TrackId}", id);
        return NoContent();
    }
}
