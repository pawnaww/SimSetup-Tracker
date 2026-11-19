namespace SimSetup.Shared.DTOs;

public record SetupComparisonDto : SetupDto
{
    public TimeSpan DeltaFromBest { get; init; }
    public bool IsFastest => DeltaFromBest == TimeSpan.Zero;
    public string FormattedDelta => IsFastest ? "BEST LAP" : $"+{DeltaFromBest.TotalSeconds:F3}s";
}
