using GdUnit4;
using static GdUnit4.Assertions;
using BusRouting.BusStops;


namespace BusRouting.Test;

[TestSuite]
public class BusStopDeletionPlanTests
{
    [TestCase]
    public void ClassifyImpact_TwoStopLine_ReturnsTwoStopLine()
    {
        AssertThat(BusStopDeletionPlan.ClassifyImpact(stopCount: 2, isEndpoint: true))
            .IsEqual(BusLineStopImpact.TwoStopLine);
    }

    [TestCase]
    public void ClassifyImpact_ThreeOrMoreStopsAtEndpoint_ReturnsEndpointTruncate()
    {
        AssertThat(BusStopDeletionPlan.ClassifyImpact(stopCount: 3, isEndpoint: true))
            .IsEqual(BusLineStopImpact.EndpointTruncate);
    }

    [TestCase]
    public void ClassifyImpact_ThreeOrMoreStopsInMiddle_ReturnsMiddleBypass()
    {
        AssertThat(BusStopDeletionPlan.ClassifyImpact(stopCount: 4, isEndpoint: false))
            .IsEqual(BusLineStopImpact.MiddleBypass);
    }
}
