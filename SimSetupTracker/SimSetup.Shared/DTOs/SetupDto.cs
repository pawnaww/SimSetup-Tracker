namespace SimSetup.Shared.DTOs;

public record SetupDto
{
    public int Id { get; init; }
    public int CarId { get; init; }
    public string CarName { get; init; } = string.Empty;
    public int TrackId { get; init; }
    public string TrackName { get; init; } = string.Empty;
    public TimeSpan LapTime { get; init; }
    public string FormattedLapTime => LapTime.ToString(@"mm\:ss\.fff");
    public double TirePressureFront { get; init; }
    public double TirePressureRear { get; init; }
    public int AeroFront { get; init; }
    public int AeroRear { get; init; }
    public string? Notes { get; init; }
    public DateTime CreatedAt { get; init; }
}
