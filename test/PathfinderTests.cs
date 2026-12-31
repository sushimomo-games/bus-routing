using GdUnit4;
using Godot;
using System.Collections.Generic;
using static GdUnit4.Assertions;
using BusRouting.Buildings.Houses;
using BusRouting.BusStops;
using BusRouting.Buildings.Destinations;
using BusRouting.BusLines;
using BusRouting.Commutes;
using BusRouting.Levels;
using BusRouting.Test.Stubs;
using BusRouting.Utils;
using BusRouting.Utils.Constants;




namespace BusRouting.Test;

[TestSuite]
[RequireGodotRuntime]
public class PathfinderTests
{
    // SCENARIO: There are two possible routes that the player can take to
    // reach a destination. The previously optimal route is deleted, and the
    // player adds a new route that is more optimal than the remaining route.
    [TestCase]
    public void GivenDeletedOptimalRoute_WhenBetterRouteAdded_ThenPathfinderPicksNewRoute()
    {
        // GIVEN: A house is neear a bus stop with two possible routes to reach a
        // destination.       
        var busStopScene = GD.Load<PackedScene>(Path.BusStopScene);
        var startStop = busStopScene.Instantiate<BusStop>();
        startStop.GlobalPosition = new Vector2(0, 0);
        var endStop = busStopScene.Instantiate<BusStop>();
        endStop.GlobalPosition = new Vector2(100, 0);

        var houseScene = GD.Load<PackedScene>(Path.HouseScene);
        var house = houseScene.Instantiate<House>();
        house.GlobalPosition = new Vector2(5, 0);
        house.Modulate = Colors.Red;

        var destination = new DestinationStub(endStop)
        {
            GlobalPosition = new Vector2(105, 0),
            Modulate = Colors.Red
        };

        var validDestinations = new HashSet<Destination> { destination };

        var lineA = new BusLine
        {
            Path = [startStop, endStop]
        };
        LevelState.AllBusLines.Add(lineA);

        var cornerNode = busStopScene.Instantiate<BusStop>();
        cornerNode.GlobalPosition = new Vector2(0, 500);
        var lineB = new BusLine
        {
            Path = [startStop, cornerNode, endStop]
        };
        LevelState.AllBusLines.Add(lineB);

        // Prove Line A is currently the best before we delete it
        var initialRoute = Pathfinder.CalculateBestRoute(startStop, validDestinations);
        var initialRide = initialRoute[0] as RideSegment;
        AssertObject(initialRide.Line).IsEqual(lineA);

        // WHEN: The player deletes the previously optimal route and adds a new 
        // route that is more optimal than the remaining route.
        LevelState.AllBusLines.Remove(lineA);

        var midStop = busStopScene.Instantiate<BusStop>();
        midStop.GlobalPosition = new Vector2(50, 0);
        var newOptimalLine = new BusLine
        {
            Path = [startStop, midStop, endStop]
        };
        LevelState.AllBusLines.Add(newOptimalLine);


        // THEN: The pathfinding algorithm should correctly identify the new optimal 
        // route and return it as the best route to reach the destination.
        var newRoute = Pathfinder.CalculateBestRoute(startStop, validDestinations);

        AssertObject(newRoute).IsNotNull();

        var newRide = newRoute[0] as RideSegment;
        AssertObject(newRide).IsNotNull();
        AssertObject(newRide.Line).IsEqual(newOptimalLine);

        LevelState.AllBusLines.Remove(lineB);
        LevelState.AllBusLines.Remove(newOptimalLine);
    }

    [TestCase]
    public void GivenLineDrawnFromDestinationToHouse_WhenCalculatingRoute_ThenCommuteWorksInReverseDirection()
    {
        var busStopScene = GD.Load<PackedScene>(Path.BusStopScene);
        var houseStop = AutoFree(busStopScene.Instantiate<BusStop>());
        houseStop.GlobalPosition = new Vector2(0, 200);

        var destinationStop = AutoFree(busStopScene.Instantiate<BusStop>());
        destinationStop.GlobalPosition = new Vector2(0, 0);

        var destination = AutoFree(new DestinationStub(destinationStop)
        {
            GlobalPosition = new Vector2(10, 0),
            BuildingColor = "Blue"
        });

        // Drawn starting at destinationStop and ending at houseStop
        var reverseLine = AutoFree(new BusLine { Path = [destinationStop, houseStop] });
        LevelState.AllBusLines.Add(reverseLine);

        try
        {
            var route = Pathfinder.CalculateBestRoute(houseStop, [destination]);
            AssertObject(route).IsNotNull();

            var ride = route[0] as RideSegment;
            AssertObject(ride).IsNotNull();
            AssertObject(ride.BoardingStop).IsSame(houseStop);
            AssertObject(ride.ExitStop).IsSame(destinationStop);
        }
        finally
        {
            LevelState.AllBusLines.Remove(reverseLine);
        }
    }

    [TestCase]
    public void GivenHouseWithMultipleStopsAndDimmedModulate_WhenUpdatingCommute_ThenFindsConnectedBlueDestination()
    {
        var busStopScene = GD.Load<PackedScene>(Path.BusStopScene);
        var closerUnusedStop = AutoFree(busStopScene.Instantiate<BusStop>());
        closerUnusedStop.GlobalPosition = new Vector2(5, 0);

        var connectedStop = AutoFree(busStopScene.Instantiate<BusStop>());
        connectedStop.GlobalPosition = new Vector2(20, 0);

        var destinationStop = AutoFree(busStopScene.Instantiate<BusStop>());
        destinationStop.GlobalPosition = new Vector2(200, 0);

        var house = AutoFree(new MultiStopHouseStub([closerUnusedStop, connectedStop])
        {
            GlobalPosition = new Vector2(0, 0),
            BuildingColor = "Blue"
        });
        // Simulate mid-tween edit dimming so house.Modulate != destination.Modulate
        house.Modulate = house.BaseColor * 0.45f;

        var destination = AutoFree(new DestinationStub(destinationStop)
        {
            GlobalPosition = new Vector2(210, 0),
            BuildingColor = "Blue"
        });

        var blueLine = AutoFree(new BusLine { Path = [destinationStop, connectedStop] });
        LevelState.AllBusLines.Add(blueLine);
        LevelState.AllDestinations.Add(destination);

        try
        {
            house.UpdateCommuteStatus();
            AssertBool(house.HasCommute).IsTrue();
            AssertObject(house.CurrentItinerary).IsNotNull();
            AssertObject(house.CurrentItinerary.Destination).IsSame(destination);
        }
        finally
        {
            LevelState.AllBusLines.Remove(blueLine);
            LevelState.AllDestinations.Remove(destination);
        }
    }
}

/// <summary>
/// Test stub for a house that exposes a fixed list of reachable bus stops
/// without requiring physics ray/shape queries.
/// </summary>
public partial class MultiStopHouseStub : House
{
    private readonly IReadOnlyList<BusStop> _stops;

    public MultiStopHouseStub(IReadOnlyList<BusStop> stops)
    {
        _stops = stops;
    }

    public override IReadOnlyList<BusStop> ReachableBusStops => _stops;
}
