using Godot;
using System.Collections.Generic;
using System.Linq;
using BusRouting.Buildings;
using BusRouting.BusLineEditing;
using BusRouting.BusStops;
using BusRouting.Levels;
using BusRouting.Utils.Constants;


namespace BusRouting.BusLines;

/// <summary>
/// Tracks which bus line the player's cursor is hovering over and coordinates
/// hover visuals: widening the hovered line, dimming other lines, and subtly
/// scaling up the hovered line's bus stops.
/// </summary>
public partial class BusLineHoverController : Node2D
{
    /// <summary>
    /// How close the mouse cursor must be to a bus line's visual path to
    /// trigger hover effects. Higher values make it easier to hover over
    /// lines, while lower values require more precision.
    /// </summary>
    private const float HoverTolerancePixels = 10.0f;

    private BusLine _hoveredBusLine;

    public override void _Process(double delta)
    {
        BusLine nextHoveredLine = FindHoveredBusLine();
        if (nextHoveredLine == _hoveredBusLine)
            return;

        _hoveredBusLine = nextHoveredLine;
        ApplyHoverVisuals(_hoveredBusLine);
    }

    public override void _ExitTree()
    {
        _hoveredBusLine = null;
    }

    private BusLine FindHoveredBusLine()
    {
        if (EditorState.CurrentBusLineCreationStep != BusLineCreationStep.NotCreating)
            return null;

        if (LevelState.AllBusLines.Count == 0)
            return null;

        Vector2 mousePosition = GetGlobalMousePosition();
        if (IsMouseOverHigherPriorityTarget(mousePosition))
            return null;

        BusLine closestLine = null;
        float closestDistance = HoverTolerancePixels;

        foreach (BusLine busLine in LevelState.AllBusLines)
        {
            if (!GodotObject.IsInstanceValid(busLine)
                || !GodotObject.IsInstanceValid(busLine.Visual)
                || !busLine.Visual.Visible)
                continue;

            float distance = busLine.Visual.GetDistanceToPoint(mousePosition);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestLine = busLine;
            }
        }

        return closestLine;
    }

    private bool IsMouseOverHigherPriorityTarget(Vector2 mousePosition)
    {
        World2D world = GetWorld2D();
        if (world?.DirectSpaceState == null)
            return false;

        var query = new PhysicsPointQueryParameters2D
        {
            Position = mousePosition,
            CollideWithAreas = true,
            CollideWithBodies = false,
            CollisionMask = CollisionLayer.BusStop | CollisionLayer.House
        };

        var results = world.DirectSpaceState.IntersectPoint(query);
        foreach (var result in results)
        {
            if (result["collider"].AsGodotObject() is Area2D area
                && (area.GetParent() is BusStop || area.GetParent() is Building))
            {
                return true;
            }
        }

        return false;
    }

    private static void ApplyHoverVisuals(BusLine hoveredLine)
    {
        bool editDimmingActive = BusLineEditDimmer.IsDimmingActive(EditorState.CurrentBusLineCreationStep);

        foreach (BusLine busLine in LevelState.AllBusLines)
        {
            if (!GodotObject.IsInstanceValid(busLine) || !GodotObject.IsInstanceValid(busLine.Visual))
                continue;

            bool isHovered = busLine == hoveredLine;
            bool isDimmed = !editDimmingActive && hoveredLine != null && !isHovered;
            busLine.Visual.SetHoverState(isHovered, isDimmed);
        }

        HashSet<BusStop> hoveredStops = hoveredLine != null
            ? hoveredLine.Stops.ToHashSet()
            : [];

        foreach (BusStop busStop in LevelState.AllBusStops.OfType<BusStop>())
        {
            if (!GodotObject.IsInstanceValid(busStop))
                continue;

            busStop.SetLineHoverPopped(hoveredStops.Contains(busStop));
        }
    }
}
