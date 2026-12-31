using Godot;
using System.Linq;
using BusRouting.BusStops;
using BusRouting.UI.LevelHud.UpgradeTiles;


namespace BusRouting.UI.LevelHud.Upgrades;

/// <summary>
/// The upgrades section of the information panel. Shows a tile for each bus
/// stop upgrade and keeps the tiles in sync with the shown stop.
/// </summary>
public partial class BusStopUpgrades : VBoxContainer
{
    private BusStop _stop;
    private Control _tilesContainer;

    private Control TilesContainer => _tilesContainer ??= GetNode<Control>("UpgradesContainer");

    public override void _ExitTree()
    {
        SetStop(null);
    }

    public override void _Process(double delta)
    {
        if (_stop == null || !IsVisibleInTree()) return;

        if (!IsInstanceValid(_stop))
        {
            Clear();
            return;
        }

        // Polled so tiles update when the stop joins or leaves a bus line,
        // which doesn't raise UpgradesChanged.
        RefreshTiles();
    }

    /// <summary>
    /// Shows the upgrades of the given stop.
    /// </summary>
    public void ShowStop(BusStop stop)
    {
        SetStop(stop);
        Visible = stop != null;
        RefreshTiles();
    }

    /// <summary>
    /// Hides the section and stops listening to the current stop.
    /// </summary>
    public void Clear()
    {
        SetStop(null);
        Visible = false;
    }

    /// <summary>
    /// Moves the UpgradesChanged subscription to the given stop, so the tiles
    /// refresh when an upgrade is bought or undone while the section is open.
    /// </summary>
    private void SetStop(BusStop stop)
    {
        if (_stop != null && IsInstanceValid(_stop))
        {
            _stop.UpgradesChanged -= RefreshTiles;
        }
        _stop = stop;
        if (_stop != null)
        {
            _stop.UpgradesChanged += RefreshTiles;
        }
    }

    private void RefreshTiles()
    {
        if (_stop == null) return;

        foreach (var tile in TilesContainer.GetChildren().OfType<UpgradeTile>())
        {
            tile.ShowStop(_stop);
        }
    }
}
