using GdUnit4;
using BusRouting.Levels;
using static GdUnit4.Assertions;

namespace BusRouting.Tests;

[TestSuite]
public class LevelGoalEvaluatorTests
{
    [TestCase]
    public void AreLevelGoalsMet_ReturnsTrue_WhenSatisfactionAndQuotasMeetTargets()
    {
        bool result = LevelGoalEvaluator.AreLevelGoalsMet(
            citySatisfaction: 0.70f,
            targetSatisfaction: 0.65f,
            filledQuotas: 3,
            targetQuotas: 3);

        AssertThat(result).IsTrue();
    }

    [TestCase]
    public void AreLevelGoalsMet_ReturnsTrue_AtExactThresholds()
    {
        bool result = LevelGoalEvaluator.AreLevelGoalsMet(
            citySatisfaction: 0.65f,
            targetSatisfaction: 0.65f,
            filledQuotas: 3,
            targetQuotas: 3);

        AssertThat(result).IsTrue();
    }

    [TestCase]
    public void AreLevelGoalsMet_ReturnsFalse_WhenSatisfactionIsBelowTarget()
    {
        bool result = LevelGoalEvaluator.AreLevelGoalsMet(
            citySatisfaction: 0.64f,
            targetSatisfaction: 0.65f,
            filledQuotas: 3,
            targetQuotas: 3);

        AssertThat(result).IsFalse();
    }

    [TestCase]
    public void AreLevelGoalsMet_ReturnsFalse_WhenQuotasAreBelowTarget()
    {
        bool result = LevelGoalEvaluator.AreLevelGoalsMet(
            citySatisfaction: 0.80f,
            targetSatisfaction: 0.65f,
            filledQuotas: 2,
            targetQuotas: 3);

        AssertThat(result).IsFalse();
    }

    [TestCase]
    public void AreLevelGoalsMet_ReturnsFalse_WhenTargetQuotasIsZero()
    {
        bool result = LevelGoalEvaluator.AreLevelGoalsMet(
            citySatisfaction: 0.80f,
            targetSatisfaction: 0.65f,
            filledQuotas: 0,
            targetQuotas: 0);

        AssertThat(result).IsFalse();
    }
}

