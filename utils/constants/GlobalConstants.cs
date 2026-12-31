namespace BusRouting.Utils.Constants;

/// <summary>
/// Holds global constant values used throughout the project.
/// </summary>
public static class GlobalConstants
{
    /// <summary>
    /// The number of pixels that represent one mile in the game world.
    /// </summary>
    public const uint PixelsPerMile = 200;

    /// <summary>
    /// The number of minutes it takes a resident to walk one pixel (~3 mph,
    /// or 20 minutes per mile). Raising this value makes walking slower.
    /// </summary>
    public const float WalkMinutesPerPixel = 0.1f;

    /// <summary>
    /// The number of pixels a bus travels in one minute (~30 mph).
    /// Raising this value makes buses faster.
    /// </summary>
    public const float BusPixelsPerMinute = 100f;

    /// <summary>
    /// The time in minutes a bus spends at each stop it passes through.
    /// Raising this value makes rides with many stops slower.
    /// </summary>
    public const float DwellTimeMinutesPerStop = 0.5f;

    /// <summary>
    /// The number of pixels a car travels in one minute. Matches the current
    /// bus speed (~30 mph). Raising this value makes cars faster.
    /// </summary>
    public const float CarPixelsPerMinute = 100f;

    /// <summary>
    /// The lower bound on a car commute's time in minutes, so the bus-to-car
    /// time ratio never divides by zero.
    /// </summary>
    public const float MinimumCarMinutes = 1f;

    // Bus usage probability model (see BusUsageModel). These are the only
    // values to tune when adjusting how likely residents are to ride.

    /// <summary>
    /// The miles walked at which the walk penalty is 0.5.
    /// Lowering this value makes residents dislike walking more.
    /// </summary>
    public const float HalfPenaltyMiles = 0.5f;

    /// <summary>
    /// The extra minutes a resident tolerates on even a very short trip. This
    /// is the baseline of the time tolerance.
    /// Raising this value makes residents more patient with slow buses.
    /// </summary>
    public const float BaseToleranceMinutes = 5f;

    /// <summary>
    /// How many extra minutes of tolerance each minute of car trip adds. At
    /// 0.5, a 30-minute drive adds 15 minutes of tolerance. At 0, tolerance
    /// no longer depends on trip length.
    /// </summary>
    public const float ToleranceFraction = 0.5f;

    /// <summary>
    /// The amenity penalty of a boarding stop with no bench and no roof.
    /// Keep it between 0 and 1.
    /// </summary>
    public const float BaseAmenityPenalty = 1.0f;

    /// <summary>
    /// The fraction of BaseAmenityPenalty removed by a bench.
    /// BenchRelief + RoofRelief should not exceed 1 so the penalty never goes
    /// negative.
    /// </summary>
    public const float BenchRelief = 0.3f;

    /// <summary>
    /// The fraction of BaseAmenityPenalty removed by a roof.
    /// BenchRelief + RoofRelief should not exceed 1 so the penalty never goes
    /// negative.
    /// </summary>
    public const float RoofRelief = 0.4f;

    /// <summary>
    /// How much the walk penalty matters in the disutility, from 0 to 1.
    /// Raising this value makes walking matter more and extra travel time
    /// matter less.
    /// </summary>
    public const float WalkWeight = 0.35f;

    /// <summary>
    /// How much stop amenities (bench, roof) matter in the disutility, from
    /// 0 to 1. Raising this value makes amenities matter more and extra
    /// travel time matter less.
    /// </summary>
    public const float AmenityWeight = 0.15f;

    /// <summary>
    /// How much the time penalty matters in the disutility. This is not set
    /// independently, so that it always adds up to 1 with WalkWeight and
    /// AmenityWeight.
    /// </summary>
    public const float TimeWeight = 1f - WalkWeight - AmenityWeight;

    /// <summary>
    /// The steepness of the sigmoid. Raising this value makes the probability
    /// switch from "rides" to "doesn't ride" over a narrower range of
    /// disutility. Keep it positive.
    /// </summary>
    public const float GrowthRate = 10f;

    /// <summary>
    /// The disutility at which the probability is exactly 0.5.
    /// Raising this value makes residents more willing to ride overall.
    /// Tuned from the suggested 0.4 so that the median Middletown house is
    /// near 45% when its stops are a short walk from the nearest road. Raised
    /// from 0.67 when the amenity penalty was added, so that houses boarding
    /// at stops with no bench or roof keep about the same probability as
    /// before (Middletown average change under 1 percentage point).
    /// </summary>
    public const float Midpoint = 0.71f;

    /// <summary>
    /// The exponent shared by both penalty curves. This is a fixed constant
    /// and should not be tuned. At 2, small walks and delays are mostly
    /// ignored, then the penalty rises quickly around its half-point.
    /// </summary>
    public const float PenaltySteepness = 2f;

    /// <summary>
    /// Upper threshold for the very dissatisfied tier (satisfaction &lt; 0.2).
    /// </summary>
    public const float VeryDissatisfiedThreshold = 0.2f;

    /// <summary>
    /// Upper threshold for the dissatisfied tier (satisfaction &lt; 0.4).
    /// </summary>
    public const float DissatisfiedThreshold = 0.4f;

    /// <summary>
    /// Upper threshold for the neutral tier (satisfaction &lt; 0.6).
    /// </summary>
    public const float NeutralThreshold = 0.6f;

    /// <summary>
    /// Upper threshold for the satisfied tier (satisfaction &lt; 0.8).
    /// Values at or above this threshold are very satisfied.
    /// </summary>
    public const float SatisfiedThreshold = 0.8f;

    /// <summary>
    /// If a resident is very dissatisfied with their commute, the
    /// information panel will display the 😠 emoji
    /// </summary>
    public const string VeryDissatisfiedEmoji = "😠";

    /// <summary>
    /// If a resident is dissatisfied with their commute, the
    /// information panel will display the 🙁 emoji
    /// </summary>
    public const string DissatisfiedEmoji = "🙁";

    /// <summary>
    /// If a resident is neutral toward their commute, the
    /// information panel will display the 😐 emoji
    /// </summary>
    public const string NeutralEmoji = "😐";

    /// <summary>
    /// If a resident is satisfied with their commute, the
    /// information panel will display the 🙂 emoji
    /// </summary>
    public const string SatisfiedEmoji = "🙂";

    /// <summary>
    /// If a resident is very satisfied with their commute, the
    /// information panel will display the 😄 emoji
    /// </summary>
    public const string VerySatisfiedEmoji = "😄";

    /// <summary>
    /// Brightness multiplier applied to dimmed buildings and other bus lines
    /// while creating or editing a bus line (0 = black, 1 = full brightness).
    /// </summary>
    public const float EditDimBrightness = 0.6f;

    /// <summary>
    /// Duration in seconds for the smooth fade when entering, updating, or
    /// exiting bus line edit dimming.
    /// </summary>
    public const float EditDimFadeDurationSeconds = 0.15f;

    /// <summary>
    /// Visual travel speed of animated buses along a bus line, in pixels per second.
    /// </summary>
    public const float VisualBusSpeedPixelsPerSecond = 60.0f;

    /// <summary>
    /// Pause duration in seconds when an animated bus arrives at a bus stop.
    /// </summary>
    public const float VisualBusStopDwellSeconds = 0.4f;

    /// <summary>
    /// Minimum number of animated buses shown on a finalized bus line.
    /// </summary>
    public const int MinVisualBusesPerLine = 1;

    /// <summary>
    /// Maximum number of animated buses shown on a high-usage bus line.
    /// </summary>
    public const int MaxVisualBusesPerLine = 4;

    /// <summary>
    /// Distance in pixels within which the bus line editor magnetically snaps
    /// the mouse-tracking line onto a valid neighboring road node.
    /// </summary>
    public const float LineEditorSnapRadiusPixels = 22.0f;

    /// <summary>
    /// Distance in pixels within which dragging near a valid neighboring road
    /// node automatically connects the bus line to it.
    /// </summary>
    public const float LineEditorAutoConnectRadiusPixels = 14.0f;

    /// <summary>
    /// Minimum resident satisfaction required for a connected commuter to count
    /// toward a destination's resident quota (excludes Very Dissatisfied 😠 residents).
    /// </summary>
    public const float MinimumQuotaSatisfaction = VeryDissatisfiedThreshold;

    /// <summary>
    /// Default number of destination quotas the player must fill to complete a
    /// level's quota goal.
    /// </summary>
    public const int DefaultTargetQuotasToFill = 3;

    /// <summary>
    /// Default city satisfaction fraction required to complete a level's
    /// satisfaction goal.
    /// </summary>
    public const float DefaultTargetSatisfaction = 0.65f;
}