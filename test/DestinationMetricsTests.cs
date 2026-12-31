using GdUnit4;
using System.Collections.Generic;
using static GdUnit4.Assertions;
using BusRouting.Buildings.Destinations;
using BusRouting.Utils.Constants;


namespace BusRouting.Test;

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
        AssertInt(metrics.QuotaResidents).IsEqual(0);
        AssertThat(metrics.ResidentQuota).IsEqual(5u);
        AssertBool(metrics.IsQuotaMet).IsFalse();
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

    [TestCase]
    public void QualifiesForQuota_BoundaryValues_ExcludesVeryDissatisfiedOnly()
    {
        AssertBool(DestinationMetrics.QualifiesForQuota(0.0f)).IsFalse();
        AssertBool(DestinationMetrics.QualifiesForQuota(0.199f)).IsFalse();
        AssertBool(DestinationMetrics.QualifiesForQuota(GlobalConstants.MinimumQuotaSatisfaction)).IsTrue();
        AssertBool(DestinationMetrics.QualifiesForQuota(0.85f)).IsTrue();
    }

    [TestCase]
    public void CountFilledQuotas_RequiresFullQuotaOfQualifyingCommuters()
    {
        var destinations = new List<(uint ResidentQuota, IEnumerable<float> CommuterSatisfactions)>
        {
            // Partial progress (2 of 3) does not count as filled
            (3u, [0.6f, 0.7f]),
            // 1 of 3 commuters is Very Dissatisfied (0.15 < 0.2), so only 2 qualify
            (3u, [0.15f, 0.6f, 0.7f]),
            // Exactly 3 qualifying commuters (including boundary 0.2) fills quota
            (3u, [0.2f, 0.5f, 0.8f]),
            // Overfilled destination (4 of 2) counts as 1 filled quota
            (2u, [0.4f, 0.5f, 0.6f, 0.9f]),
            // Zero quota never counts as filled
            (0u, [0.9f])
        };

        int filledCount = DestinationMetrics.CountFilledQuotas(destinations);
        AssertInt(filledCount).IsEqual(2);
    }
}
