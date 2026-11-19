using System.ComponentModel.DataAnnotations;

namespace SimSetup.Shared.DTOs;

public record SetupCreateDto
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid car.")]
    public int CarId { get; init; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid track.")]
    public int TrackId { get; init; }

    [Required(ErrorMessage = "Lap time is required.")]
    public TimeSpan LapTime { get; init; }

    [Range(10.0, 60.0, ErrorMessage = "Front tire pressure must be between 10.0 and 60.0 PSI.")]
    public double TirePressureFront { get; init; }

    [Range(10.0, 60.0, ErrorMessage = "Rear tire pressure must be between 10.0 and 60.0 PSI.")]
    public double TirePressureRear { get; init; }

    [Range(0, 50, ErrorMessage = "Front aero value must be between 0 and 50.")]
    public int AeroFront { get; init; }

    [Range(0, 50, ErrorMessage = "Rear aero value must be between 0 and 50.")]
    public int AeroRear { get; init; }

    [StringLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters.")]
    public string? Notes { get; init; }
}
