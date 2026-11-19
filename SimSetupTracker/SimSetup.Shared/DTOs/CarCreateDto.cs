using System.ComponentModel.DataAnnotations;

namespace SimSetup.Shared.DTOs;

public record CarCreateDto
{
    [Required(ErrorMessage = "Car brand is required.")]
    [StringLength(60, MinimumLength = 1, ErrorMessage = "Brand must be between 1 and 60 characters.")]
    public string Brand { get; init; } = string.Empty;

    [Required(ErrorMessage = "Car model is required.")]
    [StringLength(80, MinimumLength = 1, ErrorMessage = "Model must be between 1 and 80 characters.")]
    public string Model { get; init; } = string.Empty;

    [Range(1900, 2100, ErrorMessage = "Production year must be between 1900 and 2100.")]
    public int Year { get; init; }
}
