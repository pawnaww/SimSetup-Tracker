using System.ComponentModel.DataAnnotations;

namespace SimSetup.Shared.DTOs;

public record TrackCreateDto
{
    [Required(ErrorMessage = "Track name is required.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Track name must be between 1 and 100 characters.")]
    public string Name { get; init; } = string.Empty;

    [Required(ErrorMessage = "Country is required.")]
    [StringLength(60, MinimumLength = 1, ErrorMessage = "Country must be between 1 and 60 characters.")]
    public string Country { get; init; } = string.Empty;

    [Range(0.1, 100.0, ErrorMessage = "Track length must be between 0.1 and 100.0 km.")]
    public double LengthKm { get; init; }
}
