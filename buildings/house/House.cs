using Godot;
using System.Linq;
using BusRouting.Buildings.Destinations;
using BusRouting.Commutes;
using BusRouting.Levels;
using BusRouting.Utils;
using BusRouting.Utils.ExtensionClasses;




namespace BusRouting.Buildings.Houses;

/// <summary>
/// Represents a residential building that evaluates bus commutes to matching
/// color destinations and tracks resident bus usage and satisfaction.
/// </summary>
[Tool]
public partial class House : Building
{
    private Sprite2D _checkSprite;
    private bool _hasCommute;
    private float _busUsageProbability;

    /// <summary>
    /// The resident's current optimal bus commute, or null if no destination
    /// of a matching color is reachable by bus.
    /// </summary>
    public Commute CurrentItinerary { get; private set; }

    /// <summary>
    /// Whether this house currently has a valid bus commute to a matching destination.
    /// </summary>
    public bool HasCommute
    {
        get => _hasCommute;
        private set
        {
            _hasCommute = value;
            if (_checkSprite != null)
            {
                _checkSprite.Visible = value;
            }
        }
    }

    /// <summary>
    /// The probability (0 to 1) that the resident chooses the bus for their commute.
    /// </summary>
    public float BusUsageProbability
    {
        get => _busUsageProbability;
        set => _busUsageProbability = Mathf.Clamp(value, 0.0f, 1.0f);
    }

    /// <summary>
    /// The resident's commute satisfaction (0 to 1), derived from commute disutility.
    /// </summary>
    public float ResidentSatisfaction { get; private set; }

    /// <summary>
    /// A deterministic identifier derived from the house's world position.
    /// </summary>
    public uint ID => unchecked(
        (uint)Mathf.RoundToInt(GlobalPosition.X) * 73856093u ^
        (uint)Mathf.RoundToInt(GlobalPosition.Y) * 19349663u);

    public override void _Ready()
    {
        base._Ready();
        if (Engine.IsEditorHint()) return;

        _checkSprite = GetNodeOrNull<Sprite2D>("Check");
        if (_checkSprite != null)
        {
            _checkSprite.Visible = _hasCommute;
        }

        LevelState.AllHouses.Add(this);
    }

    /// <summary>
    /// Recalculates the resident's commute, connection status, bus usage
    /// probability, and satisfaction.
    /// </summary>
    public void UpdateCommuteStatus()
    {
        CurrentItinerary = FindCommute();
        HasCommute = CurrentItinerary != null;
        BusUsageProbability = BusUsageModel.CalculateProbability(CurrentItinerary);
        ResidentSatisfaction = Satisfaction.CalculateResidentSatisfaction(CurrentItinerary);
    }

    /// <summary>
    /// Finds the best bus commute from this house to a destination of the
    /// same color across all reachable bus stops.
    /// </summary>
    /// <returns>The commute, or null if no destination can be reached by bus.</returns>
    private Commute FindCommute()
    {
        var startStops = ReachableBusStops;
        if (startStops.Count == 0)
        {
            return null;
        }

        var validDestinations = LevelState.AllDestinations
            .Where(destination => destination != null
                && HasMatchingColor(destination)
                && destination.ReachableBusStops.Count > 0)
            .ToHashSet();

        if (validDestinations.Count == 0)
        {
            return null;
        }

        var commuteSegments = Pathfinder.CalculateBestCommute(this, startStops, validDestinations);
        if (commuteSegments == null)
        {
            return null;
        }

        return new Commute(commuteSegments);
    }

    /// <summary>
    /// Checks whether this house matches the destination's logical color, falling
    /// back to <see cref="CanvasItem.Modulate"/> when both are default "White"
    /// so tests that only set Modulate continue to work.
    /// </summary>
    private bool HasMatchingColor(Destination destination)
    {
        if (BuildingColor != "White" || destination.BuildingColor != "White")
        {
            return BuildingColor == destination.BuildingColor;
        }

        return destination.Modulate.IsEqualApprox(Modulate);
    }

    /// <summary>
    /// Opens this house in the information panel when left-clicked.
    /// </summary>
    private void _on_house_clicked(Node viewport, InputEvent @event, long shapeIdx)
    {
        if (@event.IsLeftMouseClick())
        {
            LevelState.InformationPanel?.ShowHouse(this);
        }
    }
}
