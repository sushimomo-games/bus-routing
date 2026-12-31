using GdUnit4;
using static GdUnit4.Assertions;
using static BusRouting.Utils.Constants.GlobalConstants;
using BusRouting.Utils.Constants;
using BusRouting.BusLines;



namespace BusRouting.Test;

[TestSuite]
public class BusLineFleetVisualTests
{
    [TestCase]
    public void CalculateBusCount_AtZeroProbability_ReturnsZeroBuses()
    {
        AssertInt(BusLineFleetVisual.CalculateBusCount(0f)).IsEqual(0);
    }

    [TestCase]
    public void CalculateBusCount_AtLowPositiveProbability_ReturnsMinimumBuses()
    {
        AssertInt(BusLineFleetVisual.CalculateBusCount(0.05f)).IsEqual(MinVisualBusesPerLine);
    }

    [TestCase]
    public void CalculateBusCount_AtFullProbability_ReturnsMaximumBuses()
    {
        AssertInt(BusLineFleetVisual.CalculateBusCount(1f)).IsEqual(MaxVisualBusesPerLine);
    }

    [TestCase]
    public void CalculateBusCount_ClampsOutOfRangeValues()
    {
        AssertInt(BusLineFleetVisual.CalculateBusCount(-0.5f)).IsEqual(0);
        AssertInt(BusLineFleetVisual.CalculateBusCount(2.0f)).IsEqual(MaxVisualBusesPerLine);
    }

    [TestCase]
    public void CalculateBusCount_ScalesMonotonicallyWithProbability()
    {
        int low = BusLineFleetVisual.CalculateBusCount(0.1f);
        int mid = BusLineFleetVisual.CalculateBusCount(0.5f);
        int high = BusLineFleetVisual.CalculateBusCount(0.9f);

        AssertBool(low <= mid).IsTrue();
        AssertBool(mid <= high).IsTrue();
    }
}
