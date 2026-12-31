using Godot;
using System.Collections.Generic;
using System.Linq;
using BusRouting.Buildings.Houses;
using BusRouting.Utils;
using BusRouting.Utils.Constants;



namespace BusRouting.Buildings.Destinations;

/// <summary>
/// Pure-C# snapshot of player-facing metrics for a destination building.
/// </summary>
public sealed record DestinationMetrics(
    int ConnectedResidents,
    int QuotaResidents,
    uint ResidentQuota,
    float ExpectedRiders,
    float? AverageSatisfaction,
    IReadOnlyList<string> ConnectedBusLineNames)
{
    /// <summary>
    /// Whether this destination has enough qualifying commuters to meet its quota.
    /// </summary>
    public bool IsQuotaMet => IsQuotaFilled(QuotaResidents, ResidentQuota);

    /// <summary>
    /// Returns true when a commuter's satisfaction is high enough to count
    /// toward a destination's resident quota.
    /// </summary>
    public static bool QualifiesForQuota(float residentSatisfaction)
    {
        return residentSatisfaction >= GlobalConstants.MinimumQuotaSatisfaction;
    }

    /// <summary>
    /// Returns true when a destination's qualifying commuter count fully meets
    /// its resident quota (a quota of 0 never counts as filled).
    /// </summary>
    public static bool IsQuotaFilled(int qualifyingResidents, uint residentQuota)
    {
        return residentQuota > 0 && qualifyingResidents >= residentQuota;
    }

    /// <summary>
    /// Pure C# helper that counts how many destinations have fully filled their
    /// resident quota with qualifying commuters.
    /// </summary>
    public static int CountFilledQuotas(
        IEnumerable<(uint ResidentQuota, IEnumerable<float> CommuterSatisfactions)> destinations)
    {
        if (destinations == null)
            return 0;

        int filledCount = 0;
        foreach ((uint residentQuota, IEnumerable<float> commuterSatisfactions) in destinations)
        {
            if (residentQuota == 0 || commuterSatisfactions == null)
                continue;

            int qualifyingResidents = commuterSatisfactions.Count(QualifiesForQuota);
            if (IsQuotaFilled(qualifyingResidents, residentQuota))
            {
                filledCount++;
            }
        }

        return filledCount;
    }

    /// <summary>
    /// Counts how many valid destinations in the level have fully filled their
    /// resident quota with qualifying commuters.
    /// </summary>
    public static int CountFilledDestinationQuotas(
        IEnumerable<Destination> destinations,
        IEnumerable<House> allHouses)
    {
        if (destinations == null || allHouses == null)
            return 0;

        var validHouses = allHouses
            .Where(house => house != null && GodotObject.IsInstanceValid(house))
            .ToList();

        var destinationEntries = destinations
            .Where(destination => destination != null && GodotObject.IsInstanceValid(destination))
            .Select(destination => (
                destination.ResidentQuota,
                validHouses
                    .Where(house => house.CurrentItinerary?.Destination == destination)
                    .Select(house => house.ResidentSatisfaction)));

        return CountFilledQuotas(destinationEntries);
    }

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
        int quotaResidents = houseList.Count(house => QualifiesForQuota(house.ResidentSatisfaction));
        float expectedRiders = houseList.Sum(house => house.BusUsageProbability);
        float? averageSatisfaction = connectedResidents > 0
            ? Satisfaction.CalculateCitySatisfaction(houseList)
            : null;

        return new DestinationMetrics(
            connectedResidents,
            quotaResidents,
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

        return $"Resident Quota: {QuotaResidents} / {ResidentQuota}\n\n" +
               $"Expected Riders: {ExpectedRiders:F1}\n\n" +
               $"Avg. Commuter Satisfaction: {satisfactionText}\n\n" +
               $"Connected Bus Lines: {busLinesText}";
    }
}
