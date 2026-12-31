using System;

namespace BusRouting.Levels;

/// <summary>
/// Tracks the active day and the report shown between days.
/// </summary>
public static class DayState
{
    public const double DayLengthSeconds = 600.0;
    public const double EarlyEndHoldSeconds = 1.5;

    public static int CurrentDay { get; private set; } = 1;
    public static double ElapsedSeconds { get; private set; }
    public static bool IsDayActive { get; private set; }
    public static uint StartingMoney { get; private set; }
    public static string LevelScenePath { get; private set; } = string.Empty;
    public static DaySummary LastSummary { get; private set; }
    private static bool _hasRestoredTimerState;

    public static void BeginDay(Level level)
    {
        if (CurrentDay < 1)
            CurrentDay = 1;

        LevelScenePath = level.SceneFilePath;
        if (IsDayActive)
            return;

        StartingMoney = LevelState.Budget;
        if (!_hasRestoredTimerState)
            ElapsedSeconds = 0;
        _hasRestoredTimerState = false;
        IsDayActive = true;
    }

    public static bool AdvanceTime(double delta)
    {
        if (!IsDayActive)
            return false;

        ElapsedSeconds = Math.Min(ElapsedSeconds + delta, DayLengthSeconds);
        return ElapsedSeconds >= DayLengthSeconds;
    }

    public static DaySummary CompleteDay()
    {
        if (!IsDayActive)
            throw new InvalidOperationException("There is no active day to complete.");

        uint earned = 0;
        foreach (var busLine in LevelState.AllBusLines)
            earned += (uint)busLine.CalculateRevenue(CurrentDay);

        LevelState.Budget += earned;
        uint currentMoney = LevelState.Budget;
        uint spent = StartingMoney > currentMoney ? StartingMoney - currentMoney : 0;


        LastSummary = new DaySummary(CurrentDay, StartingMoney, spent, earned);
        CurrentDay++;
        IsDayActive = false;
        ElapsedSeconds = 0;
        return LastSummary;
    }

    public static void Restore(int dayNumber, double elapsedSeconds)
    {
        CurrentDay = Math.Max(1, dayNumber);
        IsDayActive = false;
        ElapsedSeconds = elapsedSeconds;
        _hasRestoredTimerState = true;
        LastSummary = null;
    }

    public static void Reset()
    {
        CurrentDay = 1;
        ElapsedSeconds = 0;
        StartingMoney = 0;
        IsDayActive = false;
        LevelScenePath = string.Empty;
        LastSummary = null;
        _hasRestoredTimerState = false;
    }
}

public sealed class DaySummary
{
    public int DayNumber { get; }
    public uint StartingMoney { get; }
    public uint Spent { get; }
    public uint Earned { get; }

    public DaySummary(int dayNumber, uint startingMoney, uint spent, uint earned)
    {
        DayNumber = dayNumber;
        StartingMoney = startingMoney;
        Spent = spent;
        Earned = earned;
    }
}
