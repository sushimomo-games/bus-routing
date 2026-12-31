using Godot;
using System.Collections.Generic;
using System.Linq;
using static BusRouting.Utils.Constants.GlobalConstants;
using BusRouting.Buildings;
using BusRouting.Utils.Constants;
using BusRouting.BusLines;
using BusRouting.BusStops;
using BusRouting.Buildings.Destinations;
using BusRouting.Buildings.Houses;
using BusRouting.Levels;




namespace BusRouting.BusLineEditing;

/// <summary>
/// Smoothly dims other bus lines and unserved buildings while a bus line is
/// being created or edited, keeping all bus stops, the active bus line, and
/// houses/destinations served by the active bus line at full brightness.
/// </summary>
public static class BusLineEditDimmer
{
    private static readonly Dictionary<CanvasItem, Tween> ActiveTweens = new();

    /// <summary>
    /// Returns true when the editor is in any active bus line creation or editing step.
    /// </summary>
    public static bool IsDimmingActive(BusLineCreationStep? creationStep)
    {
        return creationStep.HasValue && creationStep.Value != BusLineCreationStep.NotCreating;
    }

    /// <summary>
    /// Computes the target modulate color for a canvas item given its un-dimmed
    /// base color and whether it should currently be dimmed.
    /// </summary>
    public static Color CalculateModulatedColor(
        Color baseColor,
        bool isDimmed,
        float dimBrightness = EditDimBrightness)
    {
        if (!isDimmed)
        {
            return baseColor;
        }

        return new Color(
            baseColor.R * dimBrightness,
            baseColor.G * dimBrightness,
            baseColor.B * dimBrightness,
            baseColor.A);
    }

    /// <summary>
    /// Updates the brightness of all houses, destinations, and bus lines to match
    /// the current bus line creation/editing state.
    /// </summary>
    public static void Refresh()
    {
        bool dimmingActive = IsDimmingActive(EditorState.CurrentBusLineCreationStep);
        BusLine activeBusLine = dimmingActive ? GetActiveBusLine() : null;
        HashSet<BusStop> activeBusStops = dimmingActive ? GetActiveBusStops(activeBusLine) : [];

        foreach (House house in LevelState.AllHouses)
        {
            if (!GodotObject.IsInstanceValid(house)) continue;

            bool shouldDim = dimmingActive && !IsBuildingServedByActiveLine(house, activeBusStops);
            FadeModulate(house, CalculateModulatedColor(house.BaseColor, shouldDim));
        }

        foreach (Destination destination in LevelState.AllDestinations)
        {
            if (!GodotObject.IsInstanceValid(destination)) continue;

            bool shouldDim = dimmingActive && !IsBuildingServedByActiveLine(destination, activeBusStops);
            FadeModulate(destination, CalculateModulatedColor(destination.BaseColor, shouldDim));
        }

        foreach (BusLine busLine in LevelState.AllBusLines)
        {
            if (!GodotObject.IsInstanceValid(busLine) || !GodotObject.IsInstanceValid(busLine.Visual))
                continue;

            bool shouldDim = dimmingActive && busLine != activeBusLine;
            FadeModulate(busLine.Visual, CalculateModulatedColor(Colors.White, shouldDim));
        }
    }

    /// <summary>
    /// Stops all active fade tweens and clears tracked references.
    /// Call when leaving a level.
    /// </summary>
    public static void Reset()
    {
        foreach (Tween tween in ActiveTweens.Values)
        {
            if (GodotObject.IsInstanceValid(tween))
            {
                tween.Kill();
            }
        }

        ActiveTweens.Clear();
    }

    private static bool IsBuildingServedByActiveLine(Building building, HashSet<BusStop> activeBusStops)
    {
        return building.ReachableBusStops.Any(activeBusStops.Contains);
    }

    private static BusLine GetActiveBusLine()
    {
        if (BusLineEditor.BusLineInProgress != null)
        {
            return BusLineEditor.BusLineInProgress;
        }

        if (EditorState.CurrentBusLineCreationStep == BusLineCreationStep.BeginningEdit)
        {
            return EditorState.SelectedBusLine;
        }

        return null;
    }

    private static HashSet<BusStop> GetActiveBusStops(BusLine activeBusLine)
    {
        if (BusLineEditor.DraftLineSegments.Count > 0)
        {
            return BusLineEditor.DraftLineSegments
                .SelectMany(segment => segment.Nodes)
                .OfType<BusStop>()
                .ToHashSet();
        }

        if (activeBusLine != null)
        {
            return activeBusLine.Stops.ToHashSet();
        }

        return [];
    }

    private static void FadeModulate(CanvasItem target, Color targetColor)
    {
        if (ActiveTweens.TryGetValue(target, out Tween existingTween)
            && GodotObject.IsInstanceValid(existingTween))
        {
            existingTween.Kill();
        }

        if (target.Modulate.IsEqualApprox(targetColor))
        {
            target.Modulate = targetColor;
            ActiveTweens.Remove(target);
            return;
        }

        Tween tween = target.CreateTween();
        tween.TweenProperty(target, "modulate", targetColor, EditDimFadeDurationSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() => ActiveTweens.Remove(target)));

        ActiveTweens[target] = tween;
    }
}
