using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SimSetup.Api.Data;
using SimSetup.Shared.DTOs;
using SimSetup.Shared.Models;

namespace SimSetup.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CarsController(AppDbContext context, ILogger<CarsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CarDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CarDto>>> GetCars()
    {
        var cars = await context.Cars
            .AsNoTracking()
            .OrderBy(c => c.Brand)
            .ThenBy(c => c.Model)
            .ThenBy(c => c.Year)
            .Select(c => new CarDto
            {
                Id = c.Id,
                Brand = c.Brand,
                Model = c.Model,
                Year = c.Year
            })
            .ToListAsync();

        return Ok(cars);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CarDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CarDto>> GetCar(int id)
    {
        var car = await context.Cars
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CarDto
            {
                Id = c.Id,
                Brand = c.Brand,
                Model = c.Model,
                Year = c.Year
            })
            .FirstOrDefaultAsync();

        if (car == null)
        {
            logger.LogWarning("Car with ID {CarId} not found.", id);
            return NotFound(new { message = $"Car with ID {id} was not found." });
        }

        return Ok(car);
    }

    [HttpPost]
    [ProducesResponseType(typeof(CarDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CarDto>> CreateCar([FromBody] CarCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var car = new Car(dto.Brand, dto.Model, dto.Year);
        context.Cars.Add(car);
        await context.SaveChangesAsync();

        logger.LogInformation("Car created: {Brand} {Model} (ID: {CarId})", car.Brand, car.Model, car.Id);

        var resultDto = new CarDto
        {
            Id = car.Id,
            Brand = car.Brand,
            Model = car.Model,
            Year = car.Year
        };

        return CreatedAtAction(nameof(GetCar), new { id = car.Id }, resultDto);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCar(int id, [FromBody] CarCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var car = await context.Cars.FindAsync(id);
        if (car == null)
            return NotFound(new { message = $"Car with ID {id} was not found." });

        car.UpdateDetails(dto.Brand, dto.Model, dto.Year);
        await context.SaveChangesAsync();

        logger.LogInformation("Car updated: ID {CarId}", id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCar(int id)
    {
        var car = await context.Cars.FindAsync(id);
        if (car == null)
            return NotFound(new { message = $"Car with ID {id} was not found." });

        context.Cars.Remove(car);
        await context.SaveChangesAsync();

        logger.LogInformation("Car deleted: ID {CarId}", id);
        return NoContent();
    }
}
