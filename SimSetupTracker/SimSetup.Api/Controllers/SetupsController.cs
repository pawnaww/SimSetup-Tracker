using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SimSetup.Api.Data;
using SimSetup.Shared.DTOs;
using SimSetup.Shared.Models;

namespace SimSetup.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class SetupsController(AppDbContext context, ILogger<SetupsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<SetupDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<SetupDto>>> GetSetups()
    {
        var setups = await context.Setups
            .AsNoTracking()
            .Include(s => s.Car)
            .Include(s => s.Track)
            .Select(s => new SetupDto
            {
                Id = s.Id,
                CarId = s.CarId,
                CarName = s.Car != null ? s.Car.DisplayName : $"Car #{s.CarId}",
                TrackId = s.TrackId,
                TrackName = s.Track != null ? s.Track.Name : $"Track #{s.TrackId}",
                LapTime = s.LapTime,
                TirePressureFront = s.TirePressureFront,
                TirePressureRear = s.TirePressureRear,
                AeroFront = s.AeroFront,
                AeroRear = s.AeroRear,
                Notes = s.Notes,
                CreatedAt = s.CreatedAt
            })
            .ToListAsync();

        return Ok(setups);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(SetupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SetupDto>> GetSetup(int id)
    {
        var setup = await context.Setups
            .AsNoTracking()
            .Include(s => s.Car)
            .Include(s => s.Track)
            .Where(s => s.Id == id)
            .Select(s => new SetupDto
            {
                Id = s.Id,
                CarId = s.CarId,
                CarName = s.Car != null ? s.Car.DisplayName : $"Car #{s.CarId}",
                TrackId = s.TrackId,
                TrackName = s.Track != null ? s.Track.Name : $"Track #{s.TrackId}",
                LapTime = s.LapTime,
                TirePressureFront = s.TirePressureFront,
                TirePressureRear = s.TirePressureRear,
                AeroFront = s.AeroFront,
                AeroRear = s.AeroRear,
                Notes = s.Notes,
                CreatedAt = s.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (setup == null)
            return NotFound(new { message = $"Setup with ID {id} was not found." });

        return Ok(setup);
    }

    [HttpPost]
    [ProducesResponseType(typeof(SetupDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SetupDto>> CreateSetup([FromBody] SetupCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (dto.LapTime <= TimeSpan.Zero || dto.LapTime > TimeSpan.FromMinutes(60))
            return BadRequest(new { message = "Lap time must be greater than 0 and at most 60 minutes." });

        var car = await context.Cars.FindAsync(dto.CarId);
        if (car == null)
            return BadRequest(new { message = $"Car with ID {dto.CarId} does not exist." });

        var track = await context.Tracks.FindAsync(dto.TrackId);
        if (track == null)
            return BadRequest(new { message = $"Track with ID {dto.TrackId} does not exist." });

        var setup = new Setup(
            dto.CarId,
            dto.TrackId,
            dto.LapTime,
            dto.TirePressureFront,
            dto.TirePressureRear,
            dto.AeroFront,
            dto.AeroRear,
            dto.Notes
        );

        context.Setups.Add(setup);
        await context.SaveChangesAsync();

        logger.LogInformation("Setup created: ID {SetupId} for Car {CarId} at Track {TrackId}", setup.Id, dto.CarId, dto.TrackId);

        var result = new SetupDto
        {
            Id = setup.Id,
            CarId = setup.CarId,
            CarName = car.DisplayName,
            TrackId = setup.TrackId,
            TrackName = track.Name,
            LapTime = setup.LapTime,
            TirePressureFront = setup.TirePressureFront,
            TirePressureRear = setup.TirePressureRear,
            AeroFront = setup.AeroFront,
            AeroRear = setup.AeroRear,
            Notes = setup.Notes,
            CreatedAt = setup.CreatedAt
        };

        return CreatedAtAction(nameof(GetSetup), new { id = setup.Id }, result);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateSetup(int id, [FromBody] SetupCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (dto.LapTime <= TimeSpan.Zero || dto.LapTime > TimeSpan.FromMinutes(60))
            return BadRequest(new { message = "Lap time must be greater than 0 and at most 60 minutes." });

        var setup = await context.Setups.FindAsync(id);
        if (setup == null)
            return NotFound(new { message = $"Setup with ID {id} was not found." });

        if (!await context.Cars.AnyAsync(c => c.Id == dto.CarId))
            return BadRequest(new { message = $"Car with ID {dto.CarId} does not exist." });

        if (!await context.Tracks.AnyAsync(t => t.Id == dto.TrackId))
            return BadRequest(new { message = $"Track with ID {dto.TrackId} does not exist." });

        setup.CarId = dto.CarId;
        setup.TrackId = dto.TrackId;
        setup.UpdateSetup(dto.LapTime, dto.TirePressureFront, dto.TirePressureRear, dto.AeroFront, dto.AeroRear, dto.Notes);

        await context.SaveChangesAsync();
        logger.LogInformation("Setup updated: ID {SetupId}", id);

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSetup(int id)
    {
        var setup = await context.Setups.FindAsync(id);
        if (setup == null)
            return NotFound(new { message = $"Setup with ID {id} was not found." });

        context.Setups.Remove(setup);
        await context.SaveChangesAsync();

        logger.LogInformation("Setup deleted: ID {SetupId}", id);
        return NoContent();
    }

    [HttpGet("compare")]
    [ProducesResponseType(typeof(List<SetupComparisonDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<SetupComparisonDto>>> CompareSetups([FromQuery] int carId, [FromQuery] int trackId)
    {
        var setups = (await context.Setups
            .AsNoTracking()
            .Include(s => s.Car)
            .Include(s => s.Track)
            .Where(s => s.CarId == carId && s.TrackId == trackId)
            .ToListAsync())
            .OrderBy(s => s.LapTime)
            .ToList();

        if (setups.Count == 0)
            return Ok(new List<SetupComparisonDto>());

        var bestLapTime = setups[0].LapTime;

        var comparisonList = setups.Select(s => new SetupComparisonDto
        {
            Id = s.Id,
            CarId = s.CarId,
            CarName = s.Car != null ? s.Car.DisplayName : $"Car #{s.CarId}",
            TrackId = s.TrackId,
            TrackName = s.Track != null ? s.Track.Name : $"Track #{s.TrackId}",
            LapTime = s.LapTime,
            TirePressureFront = s.TirePressureFront,
            TirePressureRear = s.TirePressureRear,
            AeroFront = s.AeroFront,
            AeroRear = s.AeroRear,
            Notes = s.Notes,
            CreatedAt = s.CreatedAt,
            DeltaFromBest = s.LapTime - bestLapTime
        }).ToList();

        return Ok(comparisonList);
    }
}
