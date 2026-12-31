using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using BusRouting.Road;
using BusRouting.Road.Edge;
using BusRouting.Buildings.Houses;
using BusRouting.BusLineEditing;
using BusRouting.Levels;
using BusRouting.Utils;
using BusRouting.Utils.Constants;



namespace BusRouting.BusStops;

public partial class BusStop : RoadNode
{
    [Export] public Godot.Collections.Array<RoadEdge> ConnectedEdges = [];
    public Area2D BusStopArea => GetNode<Area2D>("BusStopArea");
    public Area2D WalkRadius => GetNode<Area2D>("WalkRadius");
    private Node2D _walkRadiusSprite => WalkRadius.GetNode<Node2D>("WalkRadiusSprite");

    private readonly HashSet<BusStopUpgrade> _purchasedUpgrades = [];

    private bool _isHovered = false;
    private bool _isPersistent = false;
    private bool _chargeRemovalCost = true;

    private Vector2 _mousePressPosition;
    private bool _isLeftButtonPressed = false;
    private const float DragThreshold = 10.0f;
    private const float WalkRadiusHiddenScale = 0.55f;

    /// <summary>
    /// The time it takes for the walk radius to transition between hidden and visible states.
    /// Smaller values make the transition faster, while larger values make it slower.
    /// </summary>
    private const float WalkRadiusTransitionSeconds = 0.1f;
    private Vector2 _walkRadiusBaseScale = Vector2.One;
    private Tween _walkRadiusTween;
    private const float HoverPopScaleMultiplier = 1.25f;
    private const float HoverPopTransitionSeconds = 0.12f;
    private Sprite2D _iconSprite;
    private Vector2 _iconBaseScale = Vector2.One;
    private Tween _hoverPopTween;
    private bool _isLineHoverPopped;

    /// <summary>
    /// The upgrades that have been purchased for this bus stop.
    /// </summary>
    public IReadOnlyCollection<BusStopUpgrade> PurchasedUpgrades => _purchasedUpgrades;

    /// <summary>
    /// Whether this stop is currently selected in the UI.
    /// </summary>
    public bool IsSelected => _isPersistent;

    /// <summary>
    /// Whether this stop is on at least one finished bus line.
    /// </summary>
    public bool IsInUse => LevelState.AllBusLines.Any(line => line.ContainsNode(this));

    /// <summary>
    /// The amenity penalty for residents boarding at this stop. It starts at
    /// BaseAmenityPenalty and each purchased upgrade removes its relief:
    /// BaseAmenityPenalty × (1 − BenchRelief × hasBench − RoofRelief × hasRoof).
    /// </summary>
    public float AmenityPenalty => BusUsageModel.CalculateBusStopAmenityPenalty(
        HasUpgrade(BusStopUpgrade.Bench), HasUpgrade(BusStopUpgrade.Roof));

    /// <summary>
    /// Fired whenever upgrades are added to or removed from this stop.
    /// </summary>
    public event Action UpgradesChanged;

    public override void _Ready()
    {
        base._Ready();
        LevelState.AllBusStops.Add(this);

        _walkRadiusBaseScale = _walkRadiusSprite.Scale;
        _walkRadiusSprite.Scale = _walkRadiusBaseScale * WalkRadiusHiddenScale;
        _walkRadiusSprite.SelfModulate = new Color(1, 1, 1, 0);
        _walkRadiusSprite.Visible = false;

        _iconSprite = GetNodeOrNull<Sprite2D>("Sprite2D");
        if (_iconSprite != null)
        {
            _iconBaseScale = _iconSprite.Scale;
        }
    }

    /// <summary>
    /// Smoothly scales the bus stop icon slightly larger when a bus line
    /// passing through this stop is hovered.
    /// </summary>
    public void SetLineHoverPopped(bool popped)
    {
        _isLineHoverPopped = popped;
        UpdateIconHoverScale();
    }

    private void UpdateIconHoverScale()
    {
        if (!IsInsideTree() || _iconSprite == null || !IsInstanceValid(_iconSprite))
            return;

        bool shouldPop = _isHovered || _isLineHoverPopped;
        Vector2 targetScale = shouldPop ? _iconBaseScale * HoverPopScaleMultiplier : _iconBaseScale;

        if (_hoverPopTween != null && GodotObject.IsInstanceValid(_hoverPopTween))
            _hoverPopTween.Kill();

        _hoverPopTween = CreateTween();
        _hoverPopTween.TweenProperty(_iconSprite, "scale", targetScale, HoverPopTransitionSeconds)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.Out);
    }

    /// <summary>
    /// Determines if the walk radius should persist, depending on whether
    /// it has been selected by the user or not. Also slightly deepens the color
    /// so as to indicate which stop is selected while other stops may be
    /// hovered over.
    /// </summary>
    public void SetWalkRadiusPersistence(bool persistent)
    {
        _isPersistent = persistent;
        if (_isPersistent)
        {
            WalkRadius.Modulate = new Color(0.35686275f, 1, 2, 1);
        }
        else
        {
            WalkRadius.Modulate = new Color(0.35686275f, 1f, 1, 0.3529412f);
        }

        UpdateWalkRadiusVisibility();
    }

    private void UpdateWalkRadiusVisibility()
    {
        if (!IsInsideTree() || _walkRadiusSprite == null)
            return;

        bool shouldShow = _isHovered || _isPersistent;

        if (_walkRadiusTween != null && GodotObject.IsInstanceValid(_walkRadiusTween))
            _walkRadiusTween.Kill();

        if (shouldShow)
        {
            _walkRadiusSprite.Visible = true;
            _walkRadiusTween = CreateTween().SetParallel(true);
            _walkRadiusTween.TweenProperty(_walkRadiusSprite, "scale", _walkRadiusBaseScale, WalkRadiusTransitionSeconds)
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
            _walkRadiusTween.TweenProperty(_walkRadiusSprite, "self_modulate", Colors.White, WalkRadiusTransitionSeconds)
                .SetTrans(Tween.TransitionType.Sine)
                .SetEase(Tween.EaseType.Out);
        }
        else
        {
            _walkRadiusTween = CreateTween().SetParallel(true);
            _walkRadiusTween.TweenProperty(_walkRadiusSprite, "scale", _walkRadiusBaseScale * WalkRadiusHiddenScale, WalkRadiusTransitionSeconds)
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
            _walkRadiusTween.TweenProperty(_walkRadiusSprite, "self_modulate", new Color(1, 1, 1, 0), WalkRadiusTransitionSeconds)
                .SetTrans(Tween.TransitionType.Sine)
                .SetEase(Tween.EaseType.Out);
            _walkRadiusTween.Chain().TweenCallback(Callable.From(() =>
            {
                if (IsInstanceValid(_walkRadiusSprite) && !_isHovered && !_isPersistent)
                    _walkRadiusSprite.Visible = false;
            }));
        }
    }

    /// <summary>
    /// Returns all bus stops that are within walking distance of this bus stop.
    /// Uses the WalkRadius Area2D to detect nearby BusStopArea collisions.
    /// </summary>
    public List<BusStop> GetNearbyBusStops()
    {
        return WalkRadius.GetOverlappingAreas()
            .Select(area => area.GetParent())
            .OfType<BusStop>()
            .Where(stop => stop != this)
            .ToList();
    }

    /// <summary>
    /// Returns whether the given upgrade has been purchased for this stop.
    /// </summary>
    public bool HasUpgrade(BusStopUpgrade upgrade) => _purchasedUpgrades.Contains(upgrade);

    /// <summary>
    /// Tries to buy an upgrade for this stop, paying from the budget and
    /// logging an edit so the purchase can be undone.
    /// </summary>
    /// <remarks>
    /// Does not show error messages; the caller turns the result into feedback.
    /// </remarks>
    /// <returns>Whether the upgrade was purchased, and if not, why.</returns>
    public UpgradePurchaseResult TryPurchaseUpgrade(BusStopUpgrade upgrade)
    {
        if (HasUpgrade(upgrade)) return UpgradePurchaseResult.AlreadyPurchased;
        if (!IsInUse) return UpgradePurchaseResult.StopNotInUse;

        var cost = BusStopUpgradeInfo.GetCost(upgrade);
        if (LevelState.Budget < cost) return UpgradePurchaseResult.InsufficientBudget;

        var budgetBefore = LevelState.Budget;
        LevelState.Budget -= cost;
        _purchasedUpgrades.Add(upgrade);
        EditorState.History.LogEdit(new BusStopUpgradeEdit(this, upgrade, budgetBefore));
        LevelState.UpdateAllHouseStatuses();
        UpgradesChanged?.Invoke();
        return UpgradePurchaseResult.Purchased;
    }

    /// <summary>
    /// Replaces this stop's upgrades without charging or logging an edit.
    /// Used by undo to restore a deleted stop.
    /// </summary>
    internal void SetUpgrades(IEnumerable<BusStopUpgrade> upgrades)
    {
        _purchasedUpgrades.Clear();
        _purchasedUpgrades.UnionWith(upgrades);
        UpgradesChanged?.Invoke();
    }

    /// <summary>
    /// Adds an upgrade without charging or logging an edit.
    /// Used by redo.
    /// </summary>
    internal void AddUpgrade(BusStopUpgrade upgrade)
    {
        if (_purchasedUpgrades.Add(upgrade)) UpgradesChanged?.Invoke();
    }

    /// <summary>
    /// Removes an upgrade without refunding or logging an edit.
    /// Used by undo.
    /// </summary>
    internal void RemoveUpgrade(BusStopUpgrade upgrade)
    {
        if (_purchasedUpgrades.Remove(upgrade)) UpgradesChanged?.Invoke();
    }

    // Signals
    private void _on_bus_stop_area_mouse_entered()
    {
        _isHovered = true;
        UpdateWalkRadiusVisibility();
        UpdateIconHoverScale();
    }

    private void _on_bus_stop_area_mouse_exited()
    {
        _isHovered = false;
        UpdateWalkRadiusVisibility();
        UpdateIconHoverScale();
    }


    public override void _Input(InputEvent @event)
    {
        if (!_isLeftButtonPressed)
            return;

        if (@event is InputEventMouseButton mouseButton
            && mouseButton.ButtonIndex == MouseButton.Left
            && !mouseButton.Pressed)
        {
            _isLeftButtonPressed = false;
            return;
        }

        if (@event is InputEventMouseMotion mouseMotion
            && EditorState.CurrentBusLineCreationStep == BusLineCreationStep.NotCreating
            && _mousePressPosition.DistanceTo(mouseMotion.Position) > DragThreshold)
        {
            _isLeftButtonPressed = false;
            BusLineEditor.StartBusLineCreation(this);
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>
    /// Counts how many houses are able to access bus stop.
    /// Uses ReachableBusStop to check which houses are in radius of current Bus Stop.
    /// Displays bus stop data in information panel. Requires
    /// </summary>
    private void _on_bus_stop_clicked(Node viewport,
        InputEvent @event,
        long shapeIdx)
    {

        if (@event is InputEventMouseButton mouseEvent && mouseEvent.ButtonIndex == MouseButton.Left)
        {

            if (mouseEvent.Pressed)
            {
                _mousePressPosition = mouseEvent.Position;
                _isLeftButtonPressed = true;
            }
            else
            {
                _isLeftButtonPressed = false;
                float distance = _mousePressPosition.DistanceTo(mouseEvent.Position);

                if (distance <= DragThreshold)
                {
                    LevelState.InformationPanel.ShowBusStop(this, GetHouseCount());
                }
            }


        }

    }

    public int GetHouseCount() /// allows outside classes to use this method and logic of counting the houses. Done by Malachi
    {
        int houseCount = 0;

        foreach (House house in LevelState.AllHouses)
        {
            if (house.ReachableBusStops.Contains(this))
            {
                houseCount++;
            }
        }

        return houseCount;
    }

    public void DeleteAndRestoreRoad(bool chargeRemovalCost = true)
    {
        _chargeRemovalCost = chargeRemovalCost;

        var A = Neighbors[0];
        var B = Neighbors[1];

        A.AddNeighbor(B);
        B.AddNeighbor(A);

        A.RemoveNeighbor(this);
        B.RemoveNeighbor(this);

        for (int i = ConnectedEdges.Count - 1; i >= 0; i--)
        {
            ConnectedEdges[i]?.QueueFree();
        }

        var roadEdgeScene = GD.Load<PackedScene>(Path.RoadEdgeScene);
        var edge = roadEdgeScene.Instantiate<RoadEdge>();
        LevelState.CurrentLevel.AddChild(edge);
        edge.SetEndpoints(A, B);

        QueueFree();
    }

    public override void _ExitTree()
    {
        LevelState.AllBusStops.Remove(this);
        LevelState.AllRoadNodes.Remove(this);
        if (_chargeRemovalCost)
            LevelState.Budget -= Cost.BusStopRemoval;
    }


}
