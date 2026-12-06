using Godot;
using System.Collections.Generic;
using System.Linq;
using static EditorState;

/// <summary>
/// Displays details and actions for the currently selected bus line, bus stop,
/// or house, and manages selection visuals such as route highlighting.
/// </summary>
public partial class InformationPanel : Control
{
    private Label _titleLabel;
    private Label _infoText;
    private Button _deleteBtn;
    private Button _editLineBtn;
    private Button _endBusLineButton;
    private Label _lineEditorStatusLabel;
    private Label _upgradesLabel;
    private Control _upgradesContainer;

    private Label TitleLabel => _titleLabel ??= GetNode<Label>("VBoxContainer/TitleLabel");
    private Label InfoText => _infoText ??= GetNode<Label>("VBoxContainer/InfoText");
    private Button EditLineBtn => _editLineBtn ??= GetNodeOrNull<Button>("VBoxContainer/EditBtn");
    private Button DeleteBtn => _deleteBtn ??= GetNodeOrNull<Button>("VBoxContainer/DeleteBtn");
    private Label UpgradesLabel => _upgradesLabel ??= GetNode<Label>("VBoxContainer/UpgradesLabel");
    private Control UpgradesContainer => _upgradesContainer ??= GetNode<Control>("VBoxContainer/UpgradesContainer");

    private BusLine _currentLine;
    private BusStop _currentStop;
    private House _currentHouse;
    private readonly List<BusLine> _highlightedLines = [];

    public enum InfoPanelType
    {
        None,
        BusLine,
        BusStop,
        House
    }

    private InfoPanelType _currentType;

    public override void _Ready()
    {
        LevelState.InformationPanel = this;
        Visible = false;

        _titleLabel = GetNode<Label>("VBoxContainer/TitleLabel");
        _infoText = GetNode<Label>("VBoxContainer/InfoText");
        _editLineBtn = GetNode<Button>("VBoxContainer/EditBtn");
        _deleteBtn = GetNode<Button>("VBoxContainer/DeleteBtn");
        _endBusLineButton = GetTree().CurrentScene.GetNode<Button>(Path.EndBusLineButtonNode);
        _lineEditorStatusLabel = GetTree().CurrentScene.GetNode<Label>(Path.LineEditorStatusLabelNode);

        _editLineBtn.Pressed += _onEditLineBtnPressed;
        _deleteBtn.Pressed += _onDeleteBtnPressed;
        LevelState.OnHouseStatusesUpdated += OnHouseStatusesUpdated;
    }

    public override void _ExitTree()
    {
        LevelState.OnHouseStatusesUpdated -= OnHouseStatusesUpdated;
        UnsubscribeBusLineEvents();
        ClearSelectedStop();
        ClearSelectedHouse();
    }

    public override void _Process(double delta)
    {
        // Hide the panel if the shown stop was deleted.
        if (_currentStop != null && !IsInstanceValid(_currentStop))
        {
            _currentStop = null;
            Visible = false;
        }

        switch (_currentType)
        {
            case InfoPanelType.None:
                Visible = false;
                break;
            case InfoPanelType.BusLine:
                if (_currentLine != SelectedBusLine && SelectedBusLine != null)
                {
                    ShowBusLine(SelectedBusLine);
                }
                break;
            case InfoPanelType.House:
                if (_currentHouse == null || !IsInstanceValid(_currentHouse))
                {
                    ClearSelectedHouse();
                    _currentType = InfoPanelType.None;
                    Visible = false;
                }
                break;
            case InfoPanelType.BusStop:
                if (_currentStop != null && GodotObject.IsInstanceValid(_currentStop) && _currentStop.IsInsideTree())
                {
                    int liveCount = _currentStop.GetHouseCount();
                    InfoText.Text = liveCount + " residents have access to this stop";
                    RefreshUpgradeTiles();
                }
                else
                {
                    _currentType = InfoPanelType.None;
                    _currentStop = null;
                    Visible = false;
                }
                break;
        }
    }

    /// <summary>
    /// Unsubscribes from the current bus line's events.
    /// </summary>
    private void UnsubscribeBusLineEvents()
    {
        if (_currentLine != null && IsInstanceValid(_currentLine))
        {
            _currentLine.OnPathChanged -= OnBusLinePathChanged;
            _currentLine.OnDeleted -= OnBusLineDeleted;
        }
    }

    /// <summary>
    /// Refreshes the bus line display when its path changes.
    /// </summary>
    private void OnBusLinePathChanged()
    {
        if (_currentType == InfoPanelType.BusLine)
        {
            RefreshBusLineDisplay();
        }
    }

    /// <summary>
    /// Clears the panel when the currently displayed bus line is deleted.
    /// </summary>
    private void OnBusLineDeleted()
    {
        UnsubscribeBusLineEvents();
        _currentType = InfoPanelType.None;
        _currentLine = null;
        Visible = false;
    }

    /// <summary>
    /// Refreshes the displayed house info and route highlight after house
    /// commutes are recalculated.
    /// </summary>
    private void OnHouseStatusesUpdated()
    {
        if (_currentType != InfoPanelType.House) return;

        if (_currentHouse == null || !IsInstanceValid(_currentHouse))
        {
            ClearSelectedHouse();
            _currentType = InfoPanelType.None;
            Visible = false;
            return;
        }

        InfoText.Text = FormatHouseInfo(_currentHouse);
        HighlightCommute(_currentHouse.CurrentItinerary);
    }

    /// <summary>
    /// Selects and displays a bus line in the information panel.
    /// </summary>
    public void ShowBusLine(BusLine line)
    {
        UnsubscribeBusLineEvents();
        ClearSelectedStop();
        ClearSelectedHouse();

        SelectedBusLine = line;
        _currentType = InfoPanelType.BusLine;
        _currentLine = line;
        HideUpgrades();

        if (line == null || !IsInstanceValid(line)) return;

        line.OnPathChanged += OnBusLinePathChanged;
        line.OnDeleted += OnBusLineDeleted;

        RefreshBusLineDisplay();
    }

    private void RefreshBusLineDisplay()
    {
        if (_currentLine == null || !IsInstanceValid(_currentLine)) return;

        Visible = true;
        if (EditLineBtn != null) EditLineBtn.Visible = true;
        if (DeleteBtn != null) DeleteBtn.Visible = true;

        ResetTitleColor();
        TitleLabel.Text = _currentLine.ColorName + " " + "busline";
        TitleLabel.AddThemeColorOverride("font_color", _currentLine.Color);
        int stopCount = _currentLine.Path.OfType<BusStop>().Count();

        int totalResidents = 0;
        foreach (BusStop stop in _currentLine.Path.OfType<BusStop>())
        {
            totalResidents += stop.GetHouseCount();
        }
        InfoText.Text =
            $"Number of stops: {stopCount}\n\n" +
            $"Residents served: {totalResidents}\n\n" +
            $"Time to complete: {_currentLine.TimeToComplete:F2} minutes";
    }

    /// <summary>
    /// Enters bus line edit mode for the currently displayed bus line.
    /// </summary>
    public void _onEditLineBtnPressed()
    {
        SelectedBusLine = _currentLine;
        CurrentBusLineCreationStep = BusLineCreationStep.BeginningEdit;
        _lineEditorStatusLabel.Text = $"● Editing bus line: {_currentLine.ColorName}";

        _endBusLineButton.Visible = true;
        _lineEditorStatusLabel.Visible = true;
        Visible = false;
    }

    /// <summary>
    /// Deletes the currently displayed bus line or bus stop.
    /// </summary>
    public void _onDeleteBtnPressed()
    {
        Visible = false;

        if (_currentType == InfoPanelType.BusLine && _currentLine != null)
        {
            var busLineList = GetTree().CurrentScene.GetNode<BusLineList>(Path.BusLineListNode);
            busLineList.DeleteBusLine(_currentLine, undoable: true);
            _currentType = InfoPanelType.None;
        }
        else if (_currentType == InfoPanelType.BusStop && _currentStop != null)
        {
            var deletor = _currentStop.GetNodeOrNull<BusStopDeletor>("Deletor");
            deletor?.DeleteBusStop();
            _currentStop = null;
            _currentType = InfoPanelType.None;
        }
    }

    /// <summary>
    /// Selects a house, highlights its outline and commute route, and displays
    /// its commute details in the panel.
    /// </summary>
    public void ShowHouse(House house)
    {
        UnsubscribeBusLineEvents();
        ClearSelectedStop();
        ClearSelectedHouse();

        if (house == null || !IsInstanceValid(house)) return;

        _currentType = InfoPanelType.House;
        _currentHouse = house;
        _currentLine = null;

        house.SetSelected(true);
        HighlightCommute(house.CurrentItinerary);

        Visible = true;
        HideActionButtons();
        HideUpgrades();

        ResetTitleColor();
        TitleLabel.Text = $"{house.BuildingColor} House";
        TitleLabel.AddThemeColorOverride(
            "font_color",
            Building.BuildingColorPalette.GetValueOrDefault(house.BuildingColor, Colors.White));
        InfoText.Text = FormatHouseInfo(house);
    }

    /// <summary>
    /// Selects a bus stop and displays its access count and upgrades.
    /// </summary>
    public void ShowBusStop(BusStop stop, int count = 0)
    {
        UnsubscribeBusLineEvents();
        ClearSelectedStop();
        ClearSelectedHouse();

        _currentType = InfoPanelType.BusStop;
        SetCurrentStop(stop);
        _currentStop.SetWalkRadiusPersistence(true);

        Visible = true;

        if (DeleteBtn != null) DeleteBtn.Visible = true;
        if (EditLineBtn != null) EditLineBtn.Visible = false;

        int liveCount = stop.GetHouseCount();

        ResetTitleColor();
        TitleLabel.Text = "Bus Stop";
        InfoText.Text = liveCount + " residents have access to this stop";

        UpgradesLabel.Visible = true;
        UpgradesContainer.Visible = true;
        RefreshUpgradeTiles();
    }

    /// <summary>
    /// Clears the currently selected bus stop and turns off walk radius persistence.
    /// </summary>
    public void ClearSelectedStop()
    {
        if (_currentStop != null && IsInstanceValid(_currentStop))
        {
            _currentStop.SetWalkRadiusPersistence(false);
        }
        SetCurrentStop(null);
    }

    /// <summary>
    /// Deselects the currently selected house and clears its outline and route highlight.
    /// </summary>
    public void ClearSelectedHouse()
    {
        ClearRouteHighlight();

        if (_currentHouse != null && IsInstanceValid(_currentHouse))
        {
            _currentHouse.SetSelected(false);
        }
        _currentHouse = null;
    }

    /// <summary>
    /// Formats a house's bus usage probability, satisfaction emoji, and itinerary
    /// for display in the information panel.
    /// </summary>
    public static string FormatHouseInfo(House house)
    {
        if (house.CurrentItinerary == null)
        {
            return "No commute available";
        }

        return $"Bus Usage Probability: {house.BusUsageProbability:P1}\n" +
               $"Satisfaction: {FormatSatisfactionEmoji(house.ResidentSatisfaction)}\n" +
               $"Itinerary:\n" +
               $"Total Time: {house.CurrentItinerary.TotalTimeMinutes:F1} min\n" +
               $"{string.Join("\n", house.CurrentItinerary.GetDirections())}";
    }

    /// <summary>
    /// Maps a resident's satisfaction score (0 to 1) to its display emoji.
    /// </summary>
    public static string FormatSatisfactionEmoji(float satisfaction) => satisfaction switch
    {
        < GlobalConstants.VeryDissatisfiedThreshold => GlobalConstants.VeryDissatisfiedEmoji,
        < GlobalConstants.DissatisfiedThreshold => GlobalConstants.DissatisfiedEmoji,
        < GlobalConstants.NeutralThreshold => GlobalConstants.NeutralEmoji,
        < GlobalConstants.SatisfiedThreshold => GlobalConstants.SatisfiedEmoji,
        _ => GlobalConstants.VerySatisfiedEmoji
    };

    private void HighlightCommute(Commute commute)
    {
        ClearRouteHighlight();
        if (commute == null) return;

        foreach (var segment in commute.Itinerary.OfType<RideSegment>())
        {
            if (GodotObject.IsInstanceValid(segment.Line) && segment.Line.Visual != null)
            {
                segment.Line.Visual.HighlightPath(segment.GetPathNodes());
                _highlightedLines.Add(segment.Line);
            }
        }
    }

    private void ClearRouteHighlight()
    {
        foreach (var line in _highlightedLines)
        {
            if (GodotObject.IsInstanceValid(line) && line.Visual != null)
            {
                line.Visual.ClearHighlight();
            }
        }
        _highlightedLines.Clear();
    }

    private void ResetTitleColor()
    {
        TitleLabel.Modulate = Colors.White;
        TitleLabel.RemoveThemeColorOverride("font_color");
    }

    /// <summary>
    /// Hides the upgrades section and stops listening to the current stop.
    /// </summary>
    private void HideUpgrades()
    {
        SetCurrentStop(null);
        UpgradesLabel.Visible = false;
        UpgradesContainer.Visible = false;
    }

    /// <summary>
    /// Moves the UpgradesChanged subscription to the given stop, so the tiles
    /// refresh when an upgrade is bought or undone while the panel is open.
    /// </summary>
    private void SetCurrentStop(BusStop stop)
    {
        if (_currentStop != null && IsInstanceValid(_currentStop))
        {
            _currentStop.UpgradesChanged -= RefreshUpgradeTiles;
        }
        _currentStop = stop;
        if (_currentStop != null)
        {
            _currentStop.UpgradesChanged += RefreshUpgradeTiles;
        }
    }

    private void RefreshUpgradeTiles()
    {
        foreach (var tile in UpgradesContainer.GetChildren().OfType<UpgradeTile>())
        {
            tile.ShowStop(_currentStop);
        }
    }

    private void HideActionButtons()
    {
        if (EditLineBtn != null) EditLineBtn.Visible = false;
        if (DeleteBtn != null) DeleteBtn.Visible = false;
    }
}
