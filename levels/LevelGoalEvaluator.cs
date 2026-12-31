namespace BusRouting.Levels;

/// <summary>
/// Evaluates whether a level's core city goals (satisfaction and destination quotas)
/// have been completed.
/// </summary>
public static class LevelGoalEvaluator
{
    /// <summary>
    /// Returns true when both city satisfaction and filled destination quotas meet
    /// or exceed their targets. Mayor's requests are intentionally excluded.
    /// </summary>
    public static bool AreLevelGoalsMet(
        float citySatisfaction,
        float targetSatisfaction,
        int filledQuotas,
        int targetQuotas)
    {
        return citySatisfaction >= targetSatisfaction
            && targetQuotas > 0
            && filledQuotas >= targetQuotas;
    }
}

