namespace BusRouting.Utils.Constants;

/// <summary>
/// Holds constant cost values used throughout the project.
/// </summary>
public static class Cost
{
    public const uint InitialBudget = 50;
    public const uint BusStopPlacement = 5;
    public const uint BusStopRemoval = 2;

    /// <summary>
    /// The price of a bench at a bus stop. Placeholder value; raising it makes
    /// benches harder to afford.
    /// </summary>
    public const uint BenchUpgrade = 3;

    /// <summary>
    /// The price of a roof at a bus stop. Placeholder value; raising it makes
    /// roofs harder to afford.
    /// </summary>
    public const uint RoofUpgrade = 25;
}
