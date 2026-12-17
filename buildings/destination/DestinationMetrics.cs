using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Pure-C# snapshot of player-facing metrics for a destination building.
/// </summary>
public sealed record DestinationMetrics(
    int ConnectedResidents,
    uint ResidentQuota,
    float ExpectedRiders,
    float? AverageSatisfaction,
    IReadOnlyList<string> ConnectedBusLineNames)
{
    /// <summary>
    /// Computes destination metrics from the houses currently commuting to the
    /// destination and the names of bus lines serving its reachable bus stop.
    /// </summary>
    public static DestinationMetrics Calculate(
        uint residentQuota,
        IEnumerable<House> commutingHouses,
        IEnumerable<string> connectedBusLineNames)
    {
        var houseList = commutingHouses?.Where(house => house != null).ToList() ?? [];
        var lineNames = connectedBusLineNames?
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct()
            .ToList() ?? [];

        int connectedResidents = houseList.Count;
        float expectedRiders = houseList.Sum(house => house.BusUsageProbability);
        float? averageSatisfaction = connectedResidents > 0
            ? Satisfaction.CalculateCitySatisfaction(houseList)
            : null;

        return new DestinationMetrics(
            connectedResidents,
            residentQuota,
            expectedRiders,
            averageSatisfaction,
            lineNames);
    }

    /// <summary>
    /// Formats these metrics for display in the information panel.
    /// </summary>
    public string FormatForInfoPanel()
    {
        string satisfactionText = AverageSatisfaction.HasValue
            ? $"{Satisfaction.GetEmoji(AverageSatisfaction.Value)} ({AverageSatisfaction.Value:P0})"
            : "N/A";

        string busLinesText = ConnectedBusLineNames.Count > 0
            ? string.Join(", ", ConnectedBusLineNames)
            : "None";

        return $"Resident Quota: {ConnectedResidents} / {ResidentQuota}\n\n" +
               $"Expected Riders: {ExpectedRiders:F1}\n\n" +
               $"Avg. Commuter Satisfaction: {satisfactionText}\n\n" +
               $"Connected Bus Lines: {busLinesText}";
    }
}
