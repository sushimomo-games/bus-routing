using GdUnit4;
using Godot;
using System.Collections.Generic;
using static GdUnit4.Assertions;
using static BusRouting.Utils.Constants.GlobalConstants;
using BusRouting.Buildings.Houses;
using BusRouting.Test.Stubs;
using BusRouting.Utils.Constants;
using BusRouting.BusLines;
using BusRouting.BusStops;
using BusRouting.Levels;
using BusRouting.Utils;




namespace BusRouting.Test;

[TestSuite]
[RequireGodotRuntime]
public class SatisfactionModelTests
{
    private const float Tolerance = 0.0001f;

    private readonly List<House> _registeredHouses = [];
    private BusLine _line;
    private DestinationStub _destination;

    [AfterTest]
    public void CleanupLevelState()
    {
        foreach (var house in _registeredHouses)
        {
            LevelState.AllHouses.Remove(house);
        }
        _registeredHouses.Clear();

        if (_line != null) LevelState.AllBusLines.Remove(_line);
        if (_destination != null) LevelState.AllDestinations.Remove(_destination);
        _line = null;
        _destination = null;
        LevelState.ResetCitySatisfaction();
    }

    [TestCase]
    public void GivenNullCommute_WhenResidentSatisfactionCalculated_ThenReturnsZero()
    {
        AssertFloat(Satisfaction.CalculateResidentSatisfaction(null)).IsEqual(0f);
    }

    [TestCase]
    public void GivenNoHouses_WhenCitySatisfactionCalculated_ThenReturnsZero()
    {
        AssertFloat(Satisfaction.CalculateCitySatisfaction([])).IsEqual(0f);
    }

    [TestCase]
    public void GivenConnectedAndDisconnectedHouses_WhenStatusesUpdated_ThenCitySatisfactionIsAverageAndEventFires()
    {
        var busStopScene = GD.Load<PackedScene>(Path.BusStopScene);
        var startStop = AutoFree(busStopScene.Instantiate<BusStop>());
        startStop.GlobalPosition = new Vector2(0, 0);
        var endStop = AutoFree(busStopScene.Instantiate<BusStop>());
        endStop.GlobalPosition = new Vector2(100, 0);

        _destination = AutoFree(new DestinationStub(endStop)
        {
            GlobalPosition = new Vector2(105, 0),
            Modulate = Colors.Red
        });
        LevelState.AllDestinations.Add(_destination);

        _line = AutoFree(new BusLine { Path = [startStop, endStop] });
        LevelState.AllBusLines.Add(_line);

        var connectedHouse = AutoFree(new HouseStub(startStop)
        {
            GlobalPosition = new Vector2(5, 0),
            Modulate = Colors.Red
        });
        var disconnectedHouse = AutoFree(new HouseStub(null));

        LevelState.AllHouses.Add(connectedHouse);
        LevelState.AllHouses.Add(disconnectedHouse);
        _registeredHouses.Add(connectedHouse);
        _registeredHouses.Add(disconnectedHouse);

        float? notifiedValue = null;
        void OnChanged(float value) => notifiedValue = value;
        LevelState.OnCitySatisfactionChanged += OnChanged;

        try
        {
            LevelState.UpdateAllHouseStatuses();
        }
        finally
        {
            LevelState.OnCitySatisfactionChanged -= OnChanged;
        }

        float expectedCitySatisfaction = connectedHouse.ResidentSatisfaction / 2f;
        AssertFloat(connectedHouse.ResidentSatisfaction).IsGreater(0f);
        AssertFloat(disconnectedHouse.ResidentSatisfaction).IsEqual(0f);
        AssertFloat(LevelState.CitySatisfaction).IsEqualApprox(expectedCitySatisfaction, Tolerance);
        AssertBool(notifiedValue.HasValue).IsTrue();
        AssertFloat(notifiedValue.Value).IsEqualApprox(expectedCitySatisfaction, Tolerance);
    }

    [TestCase]
    public void GivenSatisfactionScoresAcrossTiers_WhenGetEmojiCalled_ThenNoFloatGapsExist()
    {
        AssertThat(Satisfaction.GetEmoji(0.0f)).IsEqual(VeryDissatisfiedEmoji);
        AssertThat(Satisfaction.GetEmoji(0.19f)).IsEqual(VeryDissatisfiedEmoji);
        AssertThat(Satisfaction.GetEmoji(0.205f)).IsEqual(DissatisfiedEmoji);
        AssertThat(Satisfaction.GetEmoji(0.405f)).IsEqual(NeutralEmoji);
        AssertThat(Satisfaction.GetEmoji(0.605f)).IsEqual(SatisfiedEmoji);
        AssertThat(Satisfaction.GetEmoji(0.805f)).IsEqual(VerySatisfiedEmoji);
        AssertThat(Satisfaction.GetEmoji(1.0f)).IsEqual(VerySatisfiedEmoji);
    }
}
