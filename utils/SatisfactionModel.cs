using Godot;
using System.Collections.Generic;
using static BusRouting.Utils.Constants.GlobalConstants;
using BusRouting.Buildings.Houses;
using BusRouting.Utils.Constants;
using BusRouting.Commutes;



namespace BusRouting.Utils;

/// <summary>
/// Calculates resident and city-wide transit satisfaction and maps satisfaction
/// scores to display tiers. Pairs with <see cref="BusUsageModel"/>; all tunable
/// constants live in <see cref="GlobalConstants"/>.
/// </summary>
public static class Satisfaction
{
    /// <summary>
    /// Calculates a single resident's satisfaction (0 to 1) from their commute.
    /// Returns 0 if the resident has no bus commute.
    /// </summary>
    /// <param name="commute">The resident's commute, or null if disconnected.</param>
    /// <returns>The resident's satisfaction score, clamped between 0 and 1.</returns>
    public static float CalculateResidentSatisfaction(Commute commute)
    {
        if (commute == null)
        {
            return 0f;
        }

        return Mathf.Clamp(1f - BusUsageModel.CalculateDisutility(commute), 0f, 1f);
    }

    /// <summary>
    /// Calculates the city-wide satisfaction (0 to 1) as the average
    /// <see cref="House.ResidentSatisfaction"/> across all given houses.
    /// Returns 0 if there are no houses.
    /// </summary>
    /// <param name="houses">The houses to average satisfaction across.</param>
    /// <returns>The average satisfaction score, between 0 and 1.</returns>
    public static float CalculateCitySatisfaction(IEnumerable<House> houses)
    {
        if (houses == null)
        {
            return 0f;
        }

        float total = 0f;
        int count = 0;

        foreach (var house in houses)
        {
            if (house == null) continue;
            total += house.ResidentSatisfaction;
            count++;
        }

        return count == 0 ? 0f : Mathf.Clamp(total / count, 0f, 1f);
    }

    /// <summary>
    /// Maps a satisfaction score (0 to 1) to its player-facing emoji.
    /// </summary>
    /// <param name="satisfaction">The satisfaction score, between 0 and 1.</param>
    /// <returns>The emoji representing the satisfaction tier.</returns>
    public static string GetEmoji(float satisfaction) => satisfaction switch
    {
        < VeryDissatisfiedThreshold => VeryDissatisfiedEmoji,
        < DissatisfiedThreshold => DissatisfiedEmoji,
        < NeutralThreshold => NeutralEmoji,
        < SatisfiedThreshold => SatisfiedEmoji,
        _ => VerySatisfiedEmoji
    };
}
