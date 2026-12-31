using Godot;
using System.Collections.Generic;
using System.Linq;
using static BusRouting.BusLineEditing.EditorState;
using BusRouting.Buildings.Destinations;
using BusRouting.Buildings.Houses;
using BusRouting.BusLineEditing;
using BusRouting.BusStops;
using BusRouting.BusLines;
using BusRouting.Commutes;
using BusRouting.UI.LevelHud.Upgrades;
using BusRouting.Buildings;
using BusRouting.Levels;
using BusRouting.UI.LevelHud.BusLineListUI;
using BusRouting.Utils;
using BusRouting.Utils.Constants;
using BusRouting.Utils.ExtensionClasses;





namespace BusRouting.UI.LevelHud.InformationPanel;

/// <summary>
/// Displays details and actions for the currently selected bus line, bus stop,
/// or house, and manages selection visuals such as route highlighting.
/// </summary>
public partial class InformationPanel : Control
{
    private static readonly Color DefaultTitleColor = new(0.12f, 0.14f, 0.18f, 1f);

    private Label _titleLabel;
    private Button _closeBtn;
    private Label _infoText;
    private Button _deleteBtn;
    private Button _cancelDeleteBtn;
    private Button _confirmDeleteBtn;
    private Button _editLineBtn;
    private Control _lineEditorBanner;
    private Label _lineEditorStatusLabel;
    private BusStopUpgrades _upgrades;
    private VBoxContainer _deleteAffectedLinesContainer;
    private HouseItineraryView _itineraryView;

    private Label TitleLabel => _titleLabel ??= GetNode<Label>("VBoxContainer/HeaderRow/TitleLabel");
    private Button CloseBtn => _closeBtn ??= GetNodeOrNull<Button>("VBoxContainer/HeaderRow/CloseBtn");
    private Label InfoText => _infoText ??= GetNode<Label>("VBoxContainer/InfoText");
    private Button EditLineBtn => _editLineBtn ??= GetNodeOrNull<Button>("VBoxContainer/EditBtn");
    private Button DeleteBtn => _deleteBtn ??= GetNodeOrNull<Button>("VBoxContainer/DeleteBtn");
    private Button CancelDeleteBtn => _cancelDeleteBtn ??= GetNodeOrNull<Button>("VBoxContainer/CancelDeleteBtn");
    private Button ConfirmDeleteBtn => _confirmDeleteBtn ??= GetNodeOrNull<Button>("VBoxContainer/ConfirmDeleteBtn");
    private BusStopUpgrades Upgrades => _upgrades ??= GetNode<BusStopUpgrades>("VBoxContainer/BusStopUpgrades");
    private VBoxContainer DeleteAffectedLinesContainer =>
        _deleteAffectedLinesContainer ??= GetNodeOrNull<VBoxContainer>("VBoxContainer/DeleteAffectedLinesContainer");
    private HouseItineraryView ItineraryView => EnsureItineraryView();

    private BusLine _currentLine;
    private BusStop _currentStop;
    private House _currentHouse;
    private Destination _currentDestination;
    private readonly List<BusLine> _highlightedLines = [];
    private bool _isShowingDeleteConfirmation;

    public enum InfoPanelType
    {
        None,
        BusLine,
        BusStop,
        House,
        Destination
    }

    private InfoPanelType _currentType;

    public override void _Ready()
    {
        LevelState.InformationPanel = this;
        Visible = false;

        _titleLabel = GetNode<Label>("VBoxContainer/HeaderRow/TitleLabel");
        _closeBtn = GetNodeOrNull<Button>("VBoxContainer/HeaderRow/CloseBtn");
        _infoText = GetNode<Label>("VBoxContainer/InfoText");
        _editLineBtn = GetNode<Button>("VBoxContainer/EditBtn");
        _deleteBtn = GetNode<Button>("VBoxContainer/DeleteBtn");
        _cancelDeleteBtn = GetNodeOrNull<Button>("VBoxContainer/CancelDeleteBtn");
        _confirmDeleteBtn = GetNodeOrNull<Button>("VBoxContainer/ConfirmDeleteBtn");
        _lineEditorBanner = GetTree().CurrentScene.GetNode<Control>(Path.LineEditorBannerNode);
        _lineEditorStatusLabel = GetTree().CurrentScene.GetNode<Label>(Path.LineEditorStatusLabelNode);

        if (_closeBtn != null) _closeBtn.Pressed += ClosePanel;
        _editLineBtn.Pressed += _onEditLineBtnPressed;
        _deleteBtn.Pressed += _onDeleteBtnPressed;
        if (_cancelDeleteBtn != null) _cancelDeleteBtn.Pressed += OnCancelDeletePressed;
        if (_confirmDeleteBtn != null) _confirmDeleteBtn.Pressed += OnConfirmDeletePressed;
        LevelState.OnHouseStatusesUpdated += OnHouseStatusesUpdated;
    }

    public override void _ExitTree()
    {
        LevelState.OnHouseStatusesUpdated -= OnHouseStatusesUpdated;
        UnsubscribeBusLineEvents();
        ClearSelectedStop();
        ClearSelectedHouse();
        ClearSelectedDestination();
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
            case InfoPanelType.Destination:
                if (_currentDestination == null || !IsInstanceValid(_currentDestination))
                {
                    ClearSelectedDestination();
                    _currentType = InfoPanelType.None;
                    Visible = false;
                }
                break;
            case InfoPanelType.BusStop:
                if (_currentStop != null && GodotObject.IsInstanceValid(_currentStop) && _currentStop.IsInsideTree())
                {
                    if (!_isShowingDeleteConfirmation)
                    {
                        int liveCount = _currentStop.GetHouseCount();
                        InfoText.Text = liveCount + " residents have access to this stop";
                    }
                }
                else
                {
                    _currentType = InfoPanelType.None;
                    _currentStop = null;
                    Upgrades.Clear();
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
        if (_currentType == InfoPanelType.House)
        {
            if (_currentHouse == null || !IsInstanceValid(_currentHouse))
            {
                ClearSelectedHouse();
                _currentType = InfoPanelType.None;
                Visible = false;
                return;
            }

            InfoText.Text = FormatHouseInfo(_currentHouse);
            ItineraryView.ShowCommute(_currentHouse.CurrentItinerary);
            HighlightCommute(_currentHouse.CurrentItinerary);
        }
        else if (_currentType == InfoPanelType.Destination)
        {
            if (_currentDestination == null || !IsInstanceValid(_currentDestination))
            {
                ClearSelectedDestination();
                _currentType = InfoPanelType.None;
                Visible = false;
                return;
            }

            InfoText.Text = FormatDestinationInfo(_currentDestination);
        }
    }

    /// <summary>
    /// Selects and displays a bus line in the information panel.
    /// </summary>
    public void ShowBusLine(BusLine line)
    {
        UnsubscribeBusLineEvents();
        ClearSelectedStop();
        ClearSelectedHouse();
        ClearSelectedDestination();

        SelectedBusLine = line;
        _currentType = InfoPanelType.BusLine;
        _currentLine = line;

        if (line == null || !IsInstanceValid(line)) return;

        line.OnPathChanged += OnBusLinePathChanged;
        line.OnDeleted += OnBusLineDeleted;

        RefreshBusLineDisplay();
    }

    private void RefreshBusLineDisplay()
    {
        if (_currentLine == null || !IsInstanceValid(_currentLine)) return;

        Visible = true;
        HideDeleteConfirmationButtons();
        if (EditLineBtn != null) EditLineBtn.Visible = true;
        if (DeleteBtn != null) DeleteBtn.Visible = true;

        ResetTitleColor();
        TitleLabel.Text = _currentLine.ColorName + " Line";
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
        _lineEditorStatusLabel.Text = $"● Editing {_currentLine.ColorName} Line";

        _lineEditorBanner.Visible = true;
        Visible = false;
    }

    /// <summary>
    /// Closes the information panel when the player left-clicks empty map space
    /// outside the panel and away from clickable world targets.
    /// </summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !@event.IsLeftMouseClick())
            return;

        if (EditorState.CurrentBusLineCreationStep != BusLineCreationStep.NotCreating)
            return;

        Viewport viewport = GetViewport();
        Vector2 screenMousePosition = viewport != null
            ? viewport.GetMousePosition()
            : ((InputEventMouseButton)@event).Position;

        if (GetGlobalRect().HasPoint(screenMousePosition))
            return;

        Vector2 worldMousePosition = GetWorldMousePosition(screenMousePosition);
        if (IsPointOverClickableWorldTarget(worldMousePosition))
            return;

        ClosePanel();
    }

    private Vector2 GetWorldMousePosition(Vector2 screenMousePosition)
    {
        if (LevelState.CurrentLevel is Node2D levelNode && GodotObject.IsInstanceValid(levelNode))
        {
            return levelNode.GetGlobalMousePosition();
        }

        Viewport viewport = GetViewport();
        return viewport != null
            ? viewport.GetCanvasTransform().AffineInverse() * screenMousePosition
            : screenMousePosition;
    }

    private bool IsPointOverClickableWorldTarget(Vector2 worldPoint)
    {
        World2D world = (LevelState.CurrentLevel as Node2D)?.GetWorld2D() ?? GetViewport()?.World2D;
        if (world?.DirectSpaceState != null)
        {
            var query = new PhysicsPointQueryParameters2D
            {
                Position = worldPoint,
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
        }

        foreach (BusLine busLine in LevelState.AllBusLines)
        {
            if (!GodotObject.IsInstanceValid(busLine)
                || !GodotObject.IsInstanceValid(busLine.Visual)
                || !busLine.Visual.Visible)
            {
                continue;
            }

            if (busLine.Visual.GetDistanceToPoint(worldPoint) < BusLineVisual.ClickTolerance)
                return true;
        }

        return false;
    }

    private void ClosePanel()
    {
        HideDeleteConfirmationButtons();
        UnsubscribeBusLineEvents();
        ClearSelectedStop();
        ClearSelectedHouse();
        ClearSelectedDestination();
        _currentLine = null;
        _currentType = InfoPanelType.None;
        Visible = false;
    }

    /// <summary>
    /// Deletes the currently displayed bus line or bus stop.
    /// </summary>
    public void _onDeleteBtnPressed()
    {
        if (_currentType == InfoPanelType.BusLine && _currentLine != null)
        {
            ShowBusLineDeleteConfirmation(_currentLine);
            return;
        }

        if (_currentType == InfoPanelType.BusStop && _currentStop != null)
        {
            List<AffectedBusLineInfo> affectedLines =
                BusStopDeletionPlan.GetAffectedLines(_currentStop, LevelState.AllBusLines);

            if (affectedLines.Count > 0)
            {
                ShowBusStopDeleteConfirmation(_currentStop, affectedLines);
                return;
            }

            Visible = false;
            var deletor = _currentStop.GetNodeOrNull<BusStopDeletor>("Deletor");
            deletor?.DeleteBusStop();
            _currentStop = null;
            Upgrades.Clear();
            _currentType = InfoPanelType.None;
        }
    }

    private void ShowBusStopDeleteConfirmation(BusStop busStop, List<AffectedBusLineInfo> affectedLines)
    {
        if (busStop == null || !IsInstanceValid(busStop)) return;

        ClearDeleteAffectedLines();

        bool hasUnresolvedTwoStopLines = affectedLines.Any(
            affectedLine => affectedLine.Impact == BusLineStopImpact.TwoStopLine);

        ResetTitleColor();
        TitleLabel.Text = "Delete Bus Stop?";
        InfoText.Text = affectedLines.Count > 0
            ? "Deleting this stop will affect:"
            : "No bus lines are affected. Ready to delete this stop.";

        Upgrades.Clear();
        HideActionButtons();

        if (DeleteAffectedLinesContainer != null)
        {
            foreach (AffectedBusLineInfo affectedLine in affectedLines)
            {
                DeleteAffectedLinesContainer.AddChild(CreateAffectedBusLineCard(affectedLine));
            }
            DeleteAffectedLinesContainer.Visible = affectedLines.Count > 0;
        }

        if (CancelDeleteBtn != null) CancelDeleteBtn.Visible = true;
        if (ConfirmDeleteBtn != null)
        {
            ConfirmDeleteBtn.Visible = true;
            ConfirmDeleteBtn.Disabled = hasUnresolvedTwoStopLines;
        }
        _isShowingDeleteConfirmation = true;
    }

    private PanelContainer CreateAffectedBusLineCard(AffectedBusLineInfo affectedLine)
    {
        BusLine busLine = affectedLine.BusLine;

        var cardStyle = new StyleBoxFlat
        {
            BgColor = new Color(0.96f, 0.97f, 0.98f, 1f),
            BorderWidthLeft = 4,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            BorderColor = busLine.Color,
            ContentMarginLeft = 10,
            ContentMarginTop = 8,
            ContentMarginRight = 10,
            ContentMarginBottom = 8
        };

        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", cardStyle);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 6);
        card.AddChild(content);

        var lineTitle = new Label
        {
            Text = $"{busLine.ColorName} Line"
        };
        lineTitle.AddThemeColorOverride("font_color", DefaultTitleColor);
        lineTitle.AddThemeFontSizeOverride("font_size", 15);
        content.AddChild(lineTitle);

        string impactDescription = affectedLine.Impact switch
        {
            BusLineStopImpact.TwoStopLine => "Only 2 stops — resolve before deleting:",
            BusLineStopImpact.EndpointTruncate => "Will be shortened to the next stop",
            _ => "Stop will be bypassed"
        };

        var impactLabel = new Label
        {
            Text = impactDescription,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        impactLabel.AddThemeColorOverride("font_color", new Color(0.35f, 0.38f, 0.43f, 1f));
        impactLabel.AddThemeFontSizeOverride("font_size", 13);
        content.AddChild(impactLabel);

        if (affectedLine.Impact == BusLineStopImpact.TwoStopLine)
        {
            var buttonRow = new HBoxContainer();
            buttonRow.AddThemeConstantOverride("separation", 6);
            content.AddChild(buttonRow);

            var newStopButton = new Button
            {
                Text = "New Stop",
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(0, 30)
            };
            var deleteLineButton = new Button
            {
                Text = "Delete Line",
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(0, 30)
            };

            ApplyActionButtonStyle(newStopButton, new Color(0.18f, 0.21f, 0.26f, 1f), new Color(0.26f, 0.3f, 0.36f, 1f));
            ApplyActionButtonStyle(deleteLineButton, new Color(0.84f, 0.24f, 0.24f, 1f), new Color(0.74f, 0.18f, 0.18f, 1f));

            newStopButton.Pressed += () => StartEditingAffectedLine(busLine);
            deleteLineButton.Pressed += () => DeleteAffectedLineImmediately(busLine);

            buttonRow.AddChild(newStopButton);
            buttonRow.AddChild(deleteLineButton);
        }

        return card;
    }

    private void StartEditingAffectedLine(BusLine busLine)
    {
        if (busLine == null || !IsInstanceValid(busLine)) return;

        SelectedBusLine = busLine;
        CurrentBusLineCreationStep = BusLineCreationStep.BeginningEdit;
        _lineEditorStatusLabel.Text = $"● Editing {busLine.ColorName} Line";
        _lineEditorBanner.Visible = true;
        ClosePanel();
    }

    private void DeleteAffectedLineImmediately(BusLine busLine)
    {
        if (busLine == null || !IsInstanceValid(busLine)) return;

        var busLineList = GetTree().CurrentScene.GetNode<BusLineList>(Path.BusLineListNode);
        busLineList.DeleteBusLine(busLine, undoable: true);

        if (_currentStop != null && IsInstanceValid(_currentStop))
        {
            List<AffectedBusLineInfo> remainingLines =
                BusStopDeletionPlan.GetAffectedLines(_currentStop, LevelState.AllBusLines);
            ShowBusStopDeleteConfirmation(_currentStop, remainingLines);
        }
    }

    private static void ApplyActionButtonStyle(Button button, Color normalColor, Color hoverColor)
    {
        var normalStyle = new StyleBoxFlat
        {
            BgColor = normalColor,
            ContentMarginLeft = 6,
            ContentMarginTop = 4,
            ContentMarginRight = 6,
            ContentMarginBottom = 4
        };
        var hoverStyle = new StyleBoxFlat
        {
            BgColor = hoverColor,
            ContentMarginLeft = 6,
            ContentMarginTop = 4,
            ContentMarginRight = 6,
            ContentMarginBottom = 4
        };

        button.AddThemeStyleboxOverride("normal", normalStyle);
        button.AddThemeStyleboxOverride("hover", hoverStyle);
        button.AddThemeStyleboxOverride("pressed", hoverStyle);
        button.AddThemeColorOverride("font_color", Colors.White);
        button.AddThemeColorOverride("font_hover_color", Colors.White);
        button.AddThemeFontSizeOverride("font_size", 13);
    }

    private void ClearDeleteAffectedLines()
    {
        if (DeleteAffectedLinesContainer == null) return;

        foreach (Node child in DeleteAffectedLinesContainer.GetChildren())
        {
            child.QueueFree();
        }
        DeleteAffectedLinesContainer.Visible = false;
    }

    private void ShowBusLineDeleteConfirmation(BusLine busLine)
    {
        if (busLine == null || !IsInstanceValid(busLine)) return;

        int servedResidentCount = busLine.GetServedHouses().Count;

        ResetTitleColor();
        TitleLabel.Text = $"Delete {busLine.ColorName} Line?";
        TitleLabel.AddThemeColorOverride("font_color", busLine.Color);
        InfoText.Text = FormatBusLineDeleteWarning(servedResidentCount);

        HideActionButtons();
        if (CancelDeleteBtn != null) CancelDeleteBtn.Visible = true;
        if (ConfirmDeleteBtn != null) ConfirmDeleteBtn.Visible = true;
        _isShowingDeleteConfirmation = true;
    }

    private void OnCancelDeletePressed()
    {
        if (_currentType == InfoPanelType.BusLine && _currentLine != null && IsInstanceValid(_currentLine))
        {
            RefreshBusLineDisplay();
        }
        else if (_currentType == InfoPanelType.BusStop && _currentStop != null && IsInstanceValid(_currentStop))
        {
            ShowBusStop(_currentStop);
        }
        else
        {
            ClosePanel();
        }
    }

    private void OnConfirmDeletePressed()
    {
        HideDeleteConfirmationButtons();
        Visible = false;

        if (_currentType == InfoPanelType.BusLine && _currentLine != null && IsInstanceValid(_currentLine))
        {
            var busLineList = GetTree().CurrentScene.GetNode<BusLineList>(Path.BusLineListNode);
            busLineList.DeleteBusLine(_currentLine, undoable: true);
            _currentType = InfoPanelType.None;
        }
        else if (_currentType == InfoPanelType.BusStop && _currentStop != null && IsInstanceValid(_currentStop))
        {
            var deletor = _currentStop.GetNodeOrNull<BusStopDeletor>("Deletor");
            deletor?.DeleteBusStop();
            _currentStop = null;
            Upgrades.Clear();
            _currentType = InfoPanelType.None;
        }
    }

    /// <summary>
    /// Formats the confirmation warning shown before deleting a bus line.
    /// </summary>
    public static string FormatBusLineDeleteWarning(int servedResidentCount)
    {
        string residentWord = servedResidentCount == 1 ? "resident" : "residents";
        return $"Are you sure you want to delete this bus line?\n\n" +
               $"This line serves {servedResidentCount} {residentWord}.";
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
        ClearSelectedDestination();

        if (house == null || !IsInstanceValid(house)) return;

        _currentType = InfoPanelType.House;
        _currentHouse = house;
        _currentLine = null;

        house.SetSelected(true);
        HighlightCommute(house.CurrentItinerary);

        Visible = true;
        HideActionButtons();

        ResetTitleColor();
        TitleLabel.Text = $"{house.BuildingColor} House";
        TitleLabel.AddThemeColorOverride(
            "font_color",
            Building.BuildingColorPalette.GetValueOrDefault(house.BuildingColor, Colors.White));
        InfoText.Text = FormatHouseInfo(house);
        ItineraryView.ShowCommute(house.CurrentItinerary);
    }

    /// <summary>
    /// Selects a bus stop and displays its access count and upgrades.
    /// </summary>
    public void ShowBusStop(BusStop stop, int count = 0)
    {
        UnsubscribeBusLineEvents();
        ClearSelectedStop();
        ClearSelectedHouse();
        ClearSelectedDestination();

        _currentType = InfoPanelType.BusStop;
        _currentStop = stop;
        _currentStop.SetWalkRadiusPersistence(true);

        Visible = true;

        HideDeleteConfirmationButtons();
        if (DeleteBtn != null) DeleteBtn.Visible = true;
        if (EditLineBtn != null) EditLineBtn.Visible = false;

        int liveCount = stop.GetHouseCount();

        ResetTitleColor();
        TitleLabel.Text = "Bus Stop";
        InfoText.Text = liveCount + " residents have access to this stop";

        Upgrades.ShowStop(stop);
    }

    /// <summary>
    /// Clears the currently selected bus stop, turns off walk radius persistence,
    /// and hides its upgrades.
    /// </summary>
    public void ClearSelectedStop()
    {
        if (_currentStop != null && IsInstanceValid(_currentStop))
        {
            _currentStop.SetWalkRadiusPersistence(false);
        }
        _currentStop = null;
        Upgrades.Clear();
    }

    /// <summary>
    /// Deselects the currently selected house and clears its outline and route highlight.
    /// </summary>
    public void ClearSelectedHouse()
    {
        ClearRouteHighlight();
        _itineraryView?.Clear();

        if (_currentHouse != null && IsInstanceValid(_currentHouse))
        {
            _currentHouse.SetSelected(false);
        }
        _currentHouse = null;
    }

    /// <summary>
    /// Selects a destination and displays its quota progress, expected riders,
    /// average commuter satisfaction, and connected bus lines in the panel.
    /// </summary>
    public void ShowDestination(Destination destination)
    {
        UnsubscribeBusLineEvents();
        ClearSelectedStop();
        ClearSelectedHouse();
        ClearSelectedDestination();

        if (destination == null || !IsInstanceValid(destination)) return;

        _currentType = InfoPanelType.Destination;
        _currentDestination = destination;
        _currentLine = null;

        destination.SetSelected(true);

        Visible = true;
        HideActionButtons();

        ResetTitleColor();
        TitleLabel.Text = $"{destination.BuildingColor} Destination";
        TitleLabel.AddThemeColorOverride(
            "font_color",
            Building.BuildingColorPalette.GetValueOrDefault(destination.BuildingColor, DefaultTitleColor));
        InfoText.Text = FormatDestinationInfo(destination);
    }

    /// <summary>
    /// Deselects the currently selected destination and clears its outline.
    /// </summary>
    public void ClearSelectedDestination()
    {
        if (_currentDestination != null && IsInstanceValid(_currentDestination))
        {
            _currentDestination.SetSelected(false);
        }
        _currentDestination = null;
    }

    /// <summary>
    /// Formats a destination's quota progress, expected riders, average
    /// commuter satisfaction, and connected bus lines for the information panel.
    /// </summary>
    public static string FormatDestinationInfo(Destination destination)
    {
        var commutingHouses = LevelState.AllHouses
            .Where(house => house != null && house.CurrentItinerary?.Destination == destination);

        IEnumerable<string> connectedBusLineNames = destination.ReachableBusStop is BusStop reachableStop
            ? LevelState.AllBusLines
                .Where(busLine => busLine.ContainsNode(reachableStop))
                .Select(busLine => busLine.ColorName)
            : [];

        DestinationMetrics metrics = DestinationMetrics.Calculate(
            destination.ResidentQuota,
            commutingHouses,
            connectedBusLineNames);

        return metrics.FormatForInfoPanel();
    }

    /// <summary>
    /// Formats a house's bus usage probability, satisfaction emoji, and total
    /// commute time for display in the information panel. The visual itinerary
    /// breakdown is rendered separately by <see cref="HouseItineraryView"/>.
    /// </summary>
    public static string FormatHouseInfo(House house)
    {
        if (house.CurrentItinerary == null)
        {
            return "No commute available";
        }

        return $"Bus Usage Probability: {house.BusUsageProbability:P1}\n" +
               $"Satisfaction: {Satisfaction.GetEmoji(house.ResidentSatisfaction)}\n" +
               $"Total Time: {house.CurrentItinerary.TotalTimeMinutes:F1} min";
    }

    private HouseItineraryView EnsureItineraryView()
    {
        if (_itineraryView != null && IsInstanceValid(_itineraryView))
        {
            return _itineraryView;
        }

        var container = GetNode<VBoxContainer>("VBoxContainer");
        _itineraryView = container.GetNodeOrNull<HouseItineraryView>("HouseItineraryView");
        if (_itineraryView == null)
        {
            _itineraryView = new HouseItineraryView
            {
                Name = "HouseItineraryView",
                Visible = false
            };
            container.AddChild(_itineraryView);
            container.MoveChild(_itineraryView, InfoText.GetIndex() + 1);
        }

        return _itineraryView;
    }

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
        TitleLabel.AddThemeColorOverride("font_color", DefaultTitleColor);
    }

    private void HideActionButtons()
    {
        if (EditLineBtn != null) EditLineBtn.Visible = false;
        if (DeleteBtn != null) DeleteBtn.Visible = false;
        HideDeleteConfirmationButtons();
    }

    private void HideDeleteConfirmationButtons()
    {
        _isShowingDeleteConfirmation = false;
        ClearDeleteAffectedLines();
        if (CancelDeleteBtn != null) CancelDeleteBtn.Visible = false;
        if (ConfirmDeleteBtn != null)
        {
            ConfirmDeleteBtn.Visible = false;
            ConfirmDeleteBtn.Disabled = false;
        }
    }
}
