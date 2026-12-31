using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static BusRouting.Levels.LevelState;
using BusRouting.Buildings.Houses;
using BusRouting.Levels;
using BusRouting.Road;
using BusRouting.BusStops;
using BusRouting.BusLineEditing;
using BusRouting.Utils;




namespace BusRouting.BusLines;

/// <summary>
/// Represents a finalized bus line running in the simulation.
/// </summary>
public partial class BusLine : Node
{
    private static uint _nextID = 1;

    public uint ID { get; private set; }
    public List<RoadNode> Path { get; set; } = [];
    public string ColorName { get; set; }
    public Color Color { get; set; }
    public BusLineVisual Visual { get; private set; }

    public int Fare { get; set; } = 2;
    public int LastDayPassengers { get; private set; }
    public int LastDayRevenue { get; private set; }
    public IEnumerable<BusStop> Stops => Path.OfType<BusStop>().Distinct();

    public event Action OnPathChanged;
    public event Action OnDeleted;

    public float TimeToComplete
    {
        get
        {
            float total = 0f;
            for (int i = 0; i < Path.Count - 1; i++)
            {
                var a = Path[i];
                var b = Path[i + 1];
                if (!GodotObject.IsInstanceValid(a) || !GodotObject.IsInstanceValid(b))
                {
                    continue;
                }
                total += Path[i].GlobalPosition.DistanceTo(Path[i + 1].GlobalPosition);
            }
            return total;
        }
    }

    public BusLine()
    {
        ID = _nextID++;

        var colorInfo = LevelState.GetNextBusLineColor();
        if (colorInfo.HasValue)
        {
            ColorName = colorInfo.Value.Key;
            Color = colorInfo.Value.Value;
        }
        else
        {
            ColorName = "Default";
            Color = Colors.White;
        }

        Visual = new BusLineVisual(this);
        AddChild(Visual);
    }

    /// <summary>
    /// Creates a line from persisted values without consuming a palette color.
    /// </summary>
    public BusLine(uint id, string colorName, Color color)
    {
        ID = id;
        ColorName = colorName;
        Color = color;
        if (id >= _nextID && id < uint.MaxValue)
            _nextID = id + 1;

        Visual = new BusLineVisual(this);
        AddChild(Visual);
    }

    internal static void EnsureNextId(uint nextId)
    {
        if (nextId > _nextID)
            _nextID = nextId;
    }

    public void SetPath(List<RoadNode> newPath)
    {
        Path = newPath.Where(n => n != null && GodotObject.IsInstanceValid(n)).ToList();
        Visual?.UpdateVisual();
        OnPathChanged?.Invoke();
    }

    public void ClearPath()
    {
        Path.Clear();
        Visual?.ClearPoints();
        OnPathChanged?.Invoke();
    }

    public bool ContainsNode(RoadNode node) => Path.Contains(node);

    /// <summary>
    /// Inserts <paramref name="insertedNode"/> between every adjacent occurrence
    /// of <paramref name="nodeA"/> and <paramref name="nodeB"/> (in either order)
    /// along this bus line's path.
    /// </summary>
    /// <returns>True if the path was modified; otherwise false.</returns>
    public bool InsertNodeBetween(RoadNode nodeA, RoadNode nodeB, RoadNode insertedNode)
    {
        List<RoadNode> updatedPath = InsertNodeBetweenInPath(Path, nodeA, nodeB, insertedNode);
        if (updatedPath.Count == Path.Count)
        {
            return false;
        }

        SetPath(updatedPath);
        return true;
    }

    /// <summary>
    /// Pure helper that returns a new path with <paramref name="insertedNode"/>
    /// spliced between every adjacent pair matching (<paramref name="nodeA"/>,
    /// <paramref name="nodeB"/>) in either direction.
    /// </summary>
    public static List<RoadNode> InsertNodeBetweenInPath(
        IReadOnlyList<RoadNode> path,
        RoadNode nodeA,
        RoadNode nodeB,
        RoadNode insertedNode)
    {
        if (path == null || path.Count == 0)
            return [];

        var updatedPath = new List<RoadNode>(path.Count + 1) { path[0] };

        for (int index = 0; index < path.Count - 1; index++)
        {
            RoadNode current = path[index];
            RoadNode next = path[index + 1];

            bool matchesEdge = (current == nodeA && next == nodeB)
                || (current == nodeB && next == nodeA);

            if (matchesEdge && insertedNode != null)
            {
                updatedPath.Add(insertedNode);
            }

            updatedPath.Add(next);
        }

        return updatedPath;
    }

    /// <summary>
    /// Removes a node from the busLine's path and updates the visual line.
    /// </summary>
    /// <param name="node">The RoadNode to remove from the path.</param>
    public void RemoveNode(RoadNode node)
    {
        if (ContainsNode(node))
        {
            var newPath = Path.Where(n => n != node).ToList();
            SetPath(newPath);
        }
    }

    /// <summary>
    /// Called when a bus stop is deleted; removes all segments between
    /// the deleted bus stop and its neighbor bus stop, so that the line
    /// is not without start and end stops.
    /// </summary>
    public void RemoveExcessLineSegments(BusStop deletedStop)
    {
        int index = Path.IndexOf(deletedStop);
        if (index < 0) return;

        if (index == 0)
        {
            int nextStopIndex = -1;
            for (int i = 1; i < Path.Count; i++)
            {
                if (Path[i] is BusStop)
                {
                    nextStopIndex = i;
                    break;
                }
            }

            SetPath(nextStopIndex != -1 ? Path.Skip(nextStopIndex).ToList() : []);
            return;
        }

        if (index == Path.Count - 1)
        {
            int prevStopIndex = -1;
            for (int i = index - 1; i >= 0; i--)
            {
                if (Path[i] is BusStop)
                {
                    prevStopIndex = i;
                    break;
                }
            }

            SetPath(prevStopIndex != -1 ? Path.Take(prevStopIndex + 1).ToList() : []);
            return;
        }

        var remaining = new List<RoadNode>(Path);
        remaining.RemoveAt(index);

        var roadFollowedPath = EnsureRoadConnectedPath(remaining);
        if (roadFollowedPath != null)
        {
            SetPath(roadFollowedPath);
        }
        else
        {
            Delete();
        }
    }

    private static List<RoadNode> EnsureRoadConnectedPath(List<RoadNode> nodes)
    {
        if (nodes.Count == 0) return [];
        if (nodes.Count == 1) return nodes;

        var result = new List<RoadNode> { nodes[0] };

        for (int i = 0; i < nodes.Count - 1; i++)
        {
            var current = nodes[i];
            var next = nodes[i + 1];

            if (current == next) continue;

            if (current.Neighbors.Contains(next))
            {
                result.Add(next);
            }
            else
            {
                var bridge = FindShortestRoadPath(current, next);
                if (bridge == null || bridge.Count < 2)
                    return null;

                // Skip bridge[0] since it's already `current`
                for (int b = 1; b < bridge.Count; b++)
                    result.Add(bridge[b]);
            }
        }

        return result;
    }

    private static List<RoadNode> FindShortestRoadPath(RoadNode start, RoadNode goal)
    {
        var queue = new Queue<RoadNode>();
        var cameFrom = new Dictionary<RoadNode, RoadNode>();
        var visited = new HashSet<RoadNode> { start };

        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (node == goal)
            {
                var path = new List<RoadNode>();
                for (RoadNode cur = goal; cur != null; cur = cameFrom.GetValueOrDefault(cur))
                    path.Add(cur);
                path.Reverse();
                return path;
            }

            foreach (var neighbor in node.Neighbors)
            {
                if (neighbor != null && GodotObject.IsInstanceValid(neighbor) && visited.Add(neighbor))
                {
                    cameFrom[neighbor] = node;
                    queue.Enqueue(neighbor);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Removes the busLine from the level and returns its color to the pool,
    /// but keeps the node alive (detached from the scene tree) so the removal
    /// can be undone.
    /// </summary>
    public void Detach()
    {
        LevelState.AllBusLines.Remove(this);
        LevelState.ReturnBusLineColor(new KeyValuePair<string, Color>(ColorName, Color));
        GetParent()?.RemoveChild(this);
        LevelState.RefreshAllBusLineVisuals();
        UpdateAllHouseStatuses();

        OnDeleted?.Invoke();
    }

    /// <summary>
    /// Removes the bus line from the level as a player action.
    /// </summary>
    /// <param name="undoable">
    /// If true, the line is detached and a <see cref="DeleteBusLineEdit"/> is logged so the delete can be undone.
    /// If false, the line is freed immediately, for example when deleting a bus stop invalidates it.
    /// </param>
    public void DeleteFromLevel(bool undoable = false)
    {
        int index = LevelState.AllBusLines.IndexOf(this);

        if (undoable)
        {
            // Log the delete action for undo/redo and detach the line from the level.
            EditorState.History.LogEdit(new DeleteBusLineEdit(this, index));
            Detach();
        }
        else
        {
            Delete();
        }

        if (EditorState.SelectedBusLine == this) EditorState.SelectedBusLine = null;
        UpdateAllHouseStatuses();
    }

    /// <summary>
    /// Use this instead of QueueFree() directly on the bus line to properly clean
    /// up the busLine and return its color to the pool.
    /// </summary>
    public void Delete()
    {
        Detach();
        QueueFree();
    }

    public HashSet<House> GetServedHouses()
    {
        var stops = Stops.ToHashSet();
        var houses = new HashSet<House>();
        foreach (var house in LevelState.AllHouses)
        {
            if (house.ReachableBusStops.Any(stop => stops.Contains(stop)))
                houses.Add(house);
        }
        return houses;
    }

    public int CalculateRevenue(int day)
    {
        int passengers = 0;
        foreach (var house in GetServedHouses())
        {
            double p = house.BusUsageProbability;
            if (DeterministicRoll.Roll(house.ID, day) < p)
                passengers++;
        }
        LastDayPassengers = passengers;
        LastDayRevenue = passengers * Fare;
        return LastDayRevenue;
    }

    public static int CountPassengers(IEnumerable<(double roll, double p)> riders)
        => riders.Count(r => r.roll < r.p);


}
