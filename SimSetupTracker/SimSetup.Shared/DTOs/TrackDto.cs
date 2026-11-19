namespace SimSetup.Shared.DTOs;

public record TrackDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Country { get; init; } = string.Empty;
    public double LengthKm { get; init; }
    public string DisplayName => $"{Name} ({Country}) - {LengthKm:F3} km";
}
