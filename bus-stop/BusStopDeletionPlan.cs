using System.Collections.Generic;
using System.Linq;
using BusRouting.BusLines;


namespace BusRouting.BusStops;

/// <summary>
/// How deleting a bus stop affects a bus line that passes through it.
/// </summary>
public enum BusLineStopImpact
{
    TwoStopLine,
    EndpointTruncate,
    MiddleBypass
}

/// <summary>
/// Player-chosen resolution when deleting a stop from a 2-stop bus line.
/// </summary>
public enum TwoStopLineAction
{
    SelectNewStop,
    DeleteLine
}

/// <summary>
/// Pairs an affected bus line with how deleting a specific bus stop impacts it.
/// </summary>
public sealed record AffectedBusLineInfo(BusLine BusLine, BusLineStopImpact Impact);

/// <summary>
/// Pure helper for classifying how deleting a bus stop impacts each bus line.
/// </summary>
public static class BusStopDeletionPlan
{
    /// <summary>
    /// Classifies how deleting a stop impacts a line given its total stop count
    /// and whether the stop is at the start or end of the line.
    /// </summary>
    public static BusLineStopImpact ClassifyImpact(int stopCount, bool isEndpoint)
    {
        if (stopCount <= 2)
            return BusLineStopImpact.TwoStopLine;

        return isEndpoint
            ? BusLineStopImpact.EndpointTruncate
            : BusLineStopImpact.MiddleBypass;
    }

    /// <summary>
    /// Finds all bus lines containing <paramref name="busStop"/> and classifies
    /// the impact on each line.
    /// </summary>
    public static List<AffectedBusLineInfo> GetAffectedLines(
        BusStop busStop,
        IEnumerable<BusLine> allBusLines)
    {
        var affectedLines = new List<AffectedBusLineInfo>();
        if (busStop == null || allBusLines == null)
            return affectedLines;

        foreach (BusLine busLine in allBusLines)
        {
            if (busLine == null || !busLine.ContainsNode(busStop))
                continue;

            int stopCount = busLine.Path.OfType<BusStop>().Count();
            bool isEndpoint = busLine.Path.Count > 0
                && (busLine.Path[0] == busStop || busLine.Path[^1] == busStop);

            affectedLines.Add(new AffectedBusLineInfo(
                busLine,
                ClassifyImpact(stopCount, isEndpoint)));
        }

        return affectedLines;
    }
}
