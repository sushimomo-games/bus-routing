using Godot;
using System.Collections.Generic;
using System.Linq;
using BusRouting.Buildings.Destinations;
using BusRouting.Commutes;
using BusRouting.Road;
using BusRouting.BusStops;
using BusRouting.Levels;




namespace BusRouting.Utils;

public static class Pathfinder
{
    /// <summary>
    /// Uses Dijkstra's algorithm to find the most time-efficient transit route
    /// from a single starting bus stop to any valid destination.
    /// </summary>
    public static List<CommuteSegment> CalculateBestRoute(BusStop start, HashSet<Destination> validDestinations)
    {
        var validDestinationStops = validDestinations
            .SelectMany(destination => destination.ReachableBusStops)
            .ToHashSet();

        if (validDestinationStops.Count == 0)
            return null;

        var priorityQueue = new PriorityQueue<BusStop, float>();
        var costs = new Dictionary<BusStop, float>();
        var lineageMap = new Dictionary<BusStop, (BusStop Parent, CommuteSegment Segment)>();
        var visited = new HashSet<BusStop>();

        priorityQueue.Enqueue(start, 0f);
        costs[start] = 0f;

        while (priorityQueue.Count > 0)
        {
            var current = priorityQueue.Dequeue();

            // Skip stale queue entries 
            if (!visited.Add(current)) continue;

            if (validDestinationStops.Contains(current))
            {
                var destinationNode = validDestinations
                    .Where(destination => destination.ReachableBusStops.Contains(current))
                    .MinBy(destination => current.GlobalPosition.DistanceSquaredTo(destination.GlobalPosition));
                return BuildTransitItinerary(start, current, destinationNode, lineageMap);
            }

            EvaluateBusConnections(current, costs, lineageMap, priorityQueue);
            EvaluateWalkConnections(current, costs, lineageMap, priorityQueue);
        }

        return null;
    }

    /// <summary>
    /// Finds the fastest complete door-to-door commute (including initial and
    /// final walk segments) across all bus stops reachable from the origin building
    /// and all bus stops reachable from the candidate destinations.
    /// </summary>
    /// <param name="originBuilding">The building where the commute begins.</param>
    /// <param name="startStops">All bus stops within walking range of the origin building.</param>
    /// <param name="validDestinations">Candidate destinations matching the origin building's color.</param>
    /// <returns>The ordered commute segments, or null if no valid commute exists.</returns>
    public static List<CommuteSegment> CalculateBestCommute(
        Node2D originBuilding,
        IReadOnlyList<BusStop> startStops,
        HashSet<Destination> validDestinations)
    {
        if (originBuilding == null || startStops == null || startStops.Count == 0
            || validDestinations == null || validDestinations.Count == 0)
        {
            return null;
        }

        var validDestinationStops = validDestinations
            .SelectMany(destination => destination.ReachableBusStops)
            .ToHashSet();

        if (validDestinationStops.Count == 0)
            return null;

        var priorityQueue = new PriorityQueue<BusStop, float>();
        var costs = new Dictionary<BusStop, float>();
        var lineageMap = new Dictionary<BusStop, (BusStop Parent, CommuteSegment Segment)>();
        var visited = new HashSet<BusStop>();

        foreach (BusStop startStop in startStops)
        {
            if (startStop == null) continue;

            var initialWalk = new WalkSegment(originBuilding, startStop);
            float initialCost = initialWalk.Cost;

            if (!costs.ContainsKey(startStop) || initialCost < costs[startStop])
            {
                costs[startStop] = initialCost;
                lineageMap[startStop] = (null, initialWalk);
                priorityQueue.Enqueue(startStop, initialCost);
            }
        }

        float bestCompleteCost = float.MaxValue;
        BusStop bestExitStop = null;
        Destination bestDestination = null;

        while (priorityQueue.Count > 0)
        {
            var current = priorityQueue.Dequeue();

            // Skip stale queue entries
            if (!visited.Add(current)) continue;

            if (costs[current] >= bestCompleteCost)
                break;

            if (validDestinationStops.Contains(current))
            {
                foreach (Destination destination in validDestinations)
                {
                    if (!destination.ReachableBusStops.Contains(current))
                        continue;

                    var finalWalk = new WalkSegment(current, destination);
                    float totalCost = costs[current] + finalWalk.Cost;
                    if (totalCost < bestCompleteCost)
                    {
                        bestCompleteCost = totalCost;
                        bestExitStop = current;
                        bestDestination = destination;
                    }
                }
            }

            EvaluateBusConnections(current, costs, lineageMap, priorityQueue);
            EvaluateWalkConnections(current, costs, lineageMap, priorityQueue);
        }

        if (bestExitStop == null || bestDestination == null)
            return null;

        var segments = new List<CommuteSegment>();
        BusStop backtrackNode = bestExitStop;
        while (backtrackNode != null)
        {
            var lineage = lineageMap[backtrackNode];
            segments.Add(lineage.Segment);
            backtrackNode = lineage.Parent;
        }

        segments.Reverse();
        segments.Add(new WalkSegment(bestExitStop, bestDestination));
        return segments;
    }

    /// <summary>
    /// Evaluates all possible bus connections from the current bus stop and
    /// updates the costs, lineage map, and priority queue accordingly.
    /// </summary>
    /// <param name="current"></param>
    /// <param name="costs"></param>
    /// <param name="lineageMap"></param>
    /// <param name="priorityQueue"></param>
    private static void EvaluateBusConnections
    (
        BusStop current,
        Dictionary<BusStop, float> costs,
        Dictionary<BusStop, (BusStop Parent, CommuteSegment Segment)> lineageMap,
        PriorityQueue<BusStop, float> priorityQueue)
    {
        foreach (var busLine in LevelState.AllBusLines)
        {
            if (!busLine.Path.Contains(current)) continue;

            for (int i = 0; i < busLine.Path.Count; i++)
            {
                if (busLine.Path[i] is BusStop nextNode && nextNode != current)
                {
                    var segment = new RideSegment(busLine, current, nextNode);
                    float newCost = costs[current] + segment.Cost;

                    if (!costs.ContainsKey(nextNode) || newCost < costs[nextNode])
                    {
                        costs[nextNode] = newCost;
                        lineageMap[nextNode] = (current, segment);
                        priorityQueue.Enqueue(nextNode, newCost);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Evaluates all possible walking connections from the current bus stop and
    /// updates the costs, lineage map, and priority queue accordingly.
    /// </summary>
    /// <param name="current"></param>
    /// <param name="costs"></param>
    /// <param name="lineageMap"></param>
    /// <param name="priorityQueue"></param>
    private static void EvaluateWalkConnections
    (
        BusStop current,
        Dictionary<BusStop, float> costs,
        Dictionary<BusStop, (BusStop Parent, CommuteSegment Segment)> lineageMap,
        PriorityQueue<BusStop, float> priorityQueue)
    {
        foreach (var nearbyStop in current.GetNearbyBusStops())
        {
            if (!LevelState.AllBusLines.Any(r => r.Path.Contains(nearbyStop))) continue;

            var walkSegment = new WalkSegment(current, nearbyStop);
            float newCost = costs[current] + walkSegment.Cost;

            if (!costs.ContainsKey(nearbyStop) || newCost < costs[nearbyStop])
            {
                costs[nearbyStop] = newCost;
                lineageMap[nearbyStop] = (current, walkSegment);
                priorityQueue.Enqueue(nearbyStop, newCost);
            }
        }
    }

    /// <summary>
    /// Builds an itinerary comprised of walk and ride segments from the
    /// starting bus stop to the destination.
    /// 
    /// </summary>
    /// <param name="start">The bus stop that the itinerary begins from.</param>
    /// <param name="end">The bus stop that the itinerary ends at.</param>
    /// <param name="finalDestination">The destination of the commute.</param>
    /// <param name="lineageMap">A map containing the parent and segment information for each bus stop.</param>
    /// <returns>A list of commute segments representing the itinerary from start to the final destination.</returns>
    internal static List<CommuteSegment> BuildTransitItinerary
    (
        BusStop start,
        BusStop end,
        Destination finalDestination,
        Dictionary<BusStop, (BusStop Parent, CommuteSegment Segment)> lineageMap)
    {
        var segments = new List<CommuteSegment>();
        var backtrackNode = end;

        while (backtrackNode != start)
        {
            var lineage = lineageMap[backtrackNode];
            segments.Add(lineage.Segment);
            backtrackNode = lineage.Parent;
        }

        segments.Reverse();
        segments.Add(new WalkSegment(end, finalDestination));
        return segments;
    }

    /// <summary>
    /// Uses Dijkstra's algorithm to find the shortest distance a car can drive
    /// along the road network between two road nodes. Each road edge is
    /// weighted by the straight-line distance between its two nodes.
    /// </summary>
    /// <param name="start">The road node that the car starts from.</param>
    /// <param name="end">The road node that the car drives to.</param>
    /// <returns>The shortest road distance in pixels, or null if there is no road path.</returns>
    public static float? CalculateCarDistance(RoadNode start, RoadNode end)
    {
        var priorityQueue = new PriorityQueue<RoadNode, float>();
        var distances = new Dictionary<RoadNode, float>();
        var visited = new HashSet<RoadNode>();

        priorityQueue.Enqueue(start, 0f);
        distances[start] = 0f;

        while (priorityQueue.Count > 0)
        {
            var current = priorityQueue.Dequeue();

            // Skip stale queue entries
            if (!visited.Add(current)) continue;

            if (current == end)
            {
                return distances[current];
            }

            foreach (var neighbor in current.Neighbors)
            {
                if (neighbor == null) continue;

                float newDistance = distances[current] + current.GlobalPosition.DistanceTo(neighbor.GlobalPosition);

                if (!distances.ContainsKey(neighbor) || newDistance < distances[neighbor])
                {
                    distances[neighbor] = newDistance;
                    priorityQueue.Enqueue(neighbor, newDistance);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the road node in the current level that is closest to a building.
    /// </summary>
    /// <param name="building">The building to find the closest road node to.</param>
    /// <returns>The closest road node, or null if the level has no road nodes.</returns>
    public static RoadNode FindNearestRoadNode(Node2D building)
    {
        return LevelState.AllRoadNodes
            .Where(node => node != null)
            .MinBy(node => node.GlobalPosition.DistanceTo(building.GlobalPosition));
    }
}