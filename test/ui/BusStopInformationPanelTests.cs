using GdUnit4;
using Godot;
using System.Collections.Generic;
using System.Linq;
using static GdUnit4.Assertions;
using BusRouting.Buildings.Houses;
using BusRouting.UI.LevelHud.InformationPanel;
using BusRouting.BusStops;
using BusRouting.Levels;
using BusRouting.Utils.Constants;



namespace BusRouting.Test;

[TestSuite]
[RequireGodotRuntime]
public class BusStopInformationPanelTests
{
    private readonly List<House> _registeredHouses = [];
    private InformationPanel _previousPanel;

    [BeforeTest]
    public void SaveLevelState()
    {
        _previousPanel = LevelState.InformationPanel;
    }

    [AfterTest]
    public void CleanupLevelState()
    {
        foreach (var house in _registeredHouses)
        {
            LevelState.AllHouses.Remove(house);
        }
        _registeredHouses.Clear();
        LevelState.InformationPanel = _previousPanel;
    }

    // SCENARIO: There exist two bus stops and four houses. One bus stop is
    // accessible by two houses; a second bus stop is accessible by one house.
    // The fourth house cannot access any bus stop. When the player clicks
    // on the first bus stop, accessible to two houses, the information panel
    // will populate with the count of how many houses can access that stop.
    [TestCase]
    public void GivenHousesHaveDifferentBusStopAccess_WhenBusStopIsClicked_ThenInformationPanelShowsHouseCount()
    {

        // GIVEN: Two houses can access a single bus stop. Another house can access a
        // second bus stop. A fourth house cannot access any bus stop.
        var busStopScene = GD.Load<PackedScene>(Path.BusStopScene);
        var busStop = AutoFree(busStopScene.Instantiate<BusStop>());
        var otherBusStop = AutoFree(busStopScene.Instantiate<BusStop>());

        var accessibleHouseOne = AutoFree(new HouseWithReachableBusStop { AccessibleStop = busStop });
        var accessibleHouseTwo = AutoFree(new HouseWithReachableBusStop { AccessibleStop = busStop });
        var houseAtOtherStop = AutoFree(new HouseWithReachableBusStop { AccessibleStop = otherBusStop });
        var houseWithoutAccess = AutoFree(new HouseWithReachableBusStop { AccessibleStop = null });

        _registeredHouses.AddRange([accessibleHouseOne, accessibleHouseTwo, houseAtOtherStop, houseWithoutAccess]);
        LevelState.AllHouses.AddRange(_registeredHouses);

        var levelUIScene = GD.Load<PackedScene>("res://ui/level-ui/level-ui.tscn");
        var levelUI = AutoFree(levelUIScene.Instantiate<Control>());
        var infoPanel = levelUI.GetNode<InformationPanel>("InformationPanel");
        LevelState.InformationPanel = infoPanel;
        infoPanel.Visible = false;

        // WHEN: The user clicks on the bus stop which is accessible by two houses.
        // The stop only opens the panel on release, so send a press then a release.
        var busStopArea = busStop.GetNode<Area2D>("BusStopArea");
        foreach (bool pressed in new[] { true, false })
        {
            var click = new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left,
                Pressed = pressed
            };
            busStopArea.EmitSignal(
                CollisionObject2D.SignalName.InputEvent,
                busStop,
                click,
                0L
            );
        }

        // THEN: The information panel will be populated with the accurate
        // house count for that specific bus stop.
        var titleLabel = infoPanel.GetNode<Label>("VBoxContainer/HeaderRow/TitleLabel");
        var infoLabel = infoPanel.GetNode<Label>("VBoxContainer/InfoText");

        AssertThat(infoPanel.Visible).IsTrue();
        AssertThat(titleLabel.Text).IsEqual("Bus Stop");
        AssertThat(infoLabel.Text).IsEqual("2 residents have access to this stop");

    }
}

public partial class HouseWithReachableBusStop : House
{
    public Node AccessibleStop { get; set; }

    public override Node ReachableBusStop => AccessibleStop;

}