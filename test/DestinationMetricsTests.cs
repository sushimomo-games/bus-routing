using GdUnit4;
using System.Collections.Generic;
using static GdUnit4.Assertions;

[TestSuite]
public class DestinationMetricsTests
{
    [TestCase]
    public void Calculate_WithNoCommutingHousesOrLines_ReturnsZeroMetricsAndNA()
    {
        DestinationMetrics metrics = DestinationMetrics.Calculate(
            residentQuota: 5,
            commutingHouses: [],
            connectedBusLineNames: []);

        AssertInt(metrics.ConnectedResidents).IsEqual(0);
        AssertThat(metrics.ResidentQuota).IsEqual(5u);
        AssertFloat(metrics.ExpectedRiders).IsEqualApprox(0f, 0.001f);
        AssertThat(metrics.AverageSatisfaction.HasValue).IsFalse();
        AssertInt(metrics.ConnectedBusLineNames.Count).IsEqual(0);

        string formatted = metrics.FormatForInfoPanel();
        AssertString(formatted).Contains("Resident Quota: 0 / 5");
        AssertString(formatted).Contains("Expected Riders: 0.0");
        AssertString(formatted).Contains("Avg. Commuter Satisfaction: N/A");
        AssertString(formatted).Contains("Connected Bus Lines: None");
    }

    [TestCase]
    public void Calculate_WithDuplicateAndBlankBusLineNames_DeduplicatesCleanly()
    {
        DestinationMetrics metrics = DestinationMetrics.Calculate(
            residentQuota: 3,
            commutingHouses: [],
            connectedBusLineNames: ["Blue", "Red", "Blue", "", "  "]);

        AssertInt(metrics.ConnectedBusLineNames.Count).IsEqual(2);
        AssertString(metrics.FormatForInfoPanel()).Contains("Connected Bus Lines: Blue, Red");
    }
}
