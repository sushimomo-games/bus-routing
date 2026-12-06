using Godot;
using System.Linq;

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
        ResidentSatisfaction = CurrentItinerary != null
            ? Mathf.Clamp(1f - BusUsageModel.CalculateDisutility(CurrentItinerary), 0f, 1f)
            : 0f;
    }

    /// <summary>
    /// Finds the best bus commute from this house to a destination of the
    /// same color.
    /// </summary>
    /// <returns>The commute, or null if no destination can be reached by bus.</returns>
    private Commute FindCommute()
    {
        if (ReachableBusStop is not BusStop startStop)
        {
            return null;
        }

        var validDestinations = LevelState.AllDestinations
            .Where(destination => destination.Modulate == Modulate
                && destination.ReachableBusStop is BusStop)
            .ToHashSet();

        if (validDestinations.Count == 0)
        {
            return null;
        }

        var transitSegments = Pathfinder.CalculateBestRoute(startStop, validDestinations);
        if (transitSegments == null)
        {
            return null;
        }

        transitSegments.Insert(0, new WalkSegment(this, startStop));
        return new Commute(transitSegments);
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
