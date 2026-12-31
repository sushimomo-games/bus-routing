using Godot;
using System.Collections.Generic;
using System.Linq;
using BusRouting.BusStops.Preview;


namespace BusRouting.BusStops.Detector;

/// <summary>
/// Detects all bus stops whose walk radius overlaps this detector's segment.
/// </summary>
public partial class BusStopDetector : RayCast2D
{
    /// <summary>
    /// Gets the closest bus stop node that this detector can reach, or a preview
    /// bus stop if no placed stop is in range. Returns null if none are in range.
    /// </summary>
    public Node ReachableBusStop
    {
        get
        {
            List<Node> overlappingNodes = GetOverlappingStopNodes();
            BusStop closestBusStop = overlappingNodes
                .OfType<BusStop>()
                .MinBy(stop => GlobalPosition.DistanceSquaredTo(stop.GlobalPosition));

            if (closestBusStop != null)
                return closestBusStop;

            return overlappingNodes.OfType<PreviewBusStop>().FirstOrDefault();
        }
    }

    /// <summary>
    /// Returns all placed bus stops whose walk radius overlaps this detector,
    /// ordered from closest to farthest.
    /// </summary>
    public List<BusStop> GetReachableBusStops()
    {
        return GetOverlappingStopNodes()
            .OfType<BusStop>()
            .OrderBy(stop => GlobalPosition.DistanceSquaredTo(stop.GlobalPosition))
            .ToList();
    }

    private List<Node> GetOverlappingStopNodes()
    {
        var results = new List<Node>();
        if (!IsInsideTree())
            return results;

        World2D world = GetWorld2D();
        if (world?.DirectSpaceState == null)
            return results;

        var segmentShape = new SegmentShape2D
        {
            A = GlobalPosition,
            B = ToGlobal(TargetPosition)
        };

        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = segmentShape,
            CollisionMask = CollisionMask,
            CollideWithAreas = true,
            CollideWithBodies = false
        };

        var hits = world.DirectSpaceState.IntersectShape(query);
        var seen = new HashSet<Node>();

        foreach (var hit in hits)
        {
            if (hit["collider"].AsGodotObject() is Area2D area
                && area.GetParent() is Node parentNode
                && seen.Add(parentNode))
            {
                results.Add(parentNode);
            }
        }

        return results;
    }
}
