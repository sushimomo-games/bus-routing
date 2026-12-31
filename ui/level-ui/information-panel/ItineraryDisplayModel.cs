using System.Collections.Generic;
using BusRouting.BusStops;
using BusRouting.Commutes;
using Godot;

namespace BusRouting.UI.LevelHud.InformationPanel;

/// <summary>
/// Categorizes a visual leg in the house commute itinerary strip.
/// </summary>
public enum ItineraryStepKind
{
    Walk,
    Ride,
    Transfer
}

/// <summary>
/// Immutable view-model data for a single leg in the house commute itinerary.
/// </summary>
public sealed record ItineraryStep(
    ItineraryStepKind Kind,
    string Title,
    string Subtitle,
    string DurationText,
    Color AccentColor);

/// <summary>
/// Converts a <see cref="Commute"/> into ordered <see cref="ItineraryStep"/>
/// entries for rendering in the Swiss minimalist itinerary strip.
/// </summary>
public static class ItineraryDisplayModel
{
    /// <summary>
    /// Neutral grey used for walking and transfer connectors.
    /// </summary>
    public static readonly Color WalkConnectorColor = new(0.61f, 0.64f, 0.69f, 1f);

    /// <summary>
    /// Builds the ordered list of itinerary steps for the given commute.
    /// Returns an empty list if the commute is null or has no segments.
    /// </summary>
    public static List<ItineraryStep> BuildSteps(Commute commute)
    {
        if (commute?.Itinerary == null || commute.Itinerary.Count == 0)
        {
            return [];
        }

        var steps = new List<ItineraryStep>(commute.Itinerary.Count);

        for (int index = 0; index < commute.Itinerary.Count; index++)
        {
            CommuteSegment segment = commute.Itinerary[index];
            string durationText = FormatDuration(segment.TimeMinutes);

            if (segment is WalkSegment walkSegment)
            {
                bool isTransfer = walkSegment.Origin is BusStop && walkSegment.Destination is BusStop;
                ItineraryStepKind kind = isTransfer ? ItineraryStepKind.Transfer : ItineraryStepKind.Walk;
                string title = isTransfer
                    ? "Transfer"
                    : walkSegment.Destination is BusStop
                        ? "Walk to stop"
                        : "Walk to destination";

                steps.Add(new ItineraryStep(
                    kind,
                    title,
                    $"{walkSegment.DistanceMiles:F1} mi",
                    durationText,
                    WalkConnectorColor));
            }
            else if (segment is RideSegment rideSegment)
            {
                string stopWord = rideSegment.StopsTraveled == 1 ? "stop" : "stops";
                string lineName = string.IsNullOrWhiteSpace(rideSegment.Line?.ColorName)
                    ? "Bus Line"
                    : $"{rideSegment.Line.ColorName} Line";
                Color lineColor = rideSegment.Line != null ? rideSegment.Line.Color : WalkConnectorColor;

                steps.Add(new ItineraryStep(
                    ItineraryStepKind.Ride,
                    lineName,
                    $"{rideSegment.StopsTraveled} {stopWord}",
                    durationText,
                    lineColor));
            }
        }

        return steps;
    }

    /// <summary>
    /// Formats a segment duration in minutes as a compact right-aligned label
    /// (e.g., "2m"), clamping sub-minute legs to "1m".
    /// </summary>
    public static string FormatDuration(float minutes)
    {
        int roundedMinutes = Mathf.Max(1, Mathf.RoundToInt(minutes));
        return $"{roundedMinutes}m";
    }
}
