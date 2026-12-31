using Godot;
using BusRouting.Buildings.Destinations;
using BusRouting.Levels;
using BusRouting.Utils.Constants;


namespace BusRouting.UI.LevelHud.CityTasks;

/// <summary>
/// Collapsible top-left panel combining the current level's City Goal card
/// and the active Mayor's Request card.
/// </summary>
public partial class CityTasksPanel : VBoxContainer
{
    private static readonly Color GoalInProgressTextColor = new(0.22f, 0.25f, 0.3f, 1f);
    private static readonly Color GoalMetTextColor = new(0.18f, 0.62f, 0.34f, 1f);

    private Button _headerButton;
    private Label _chevronLabel;
    private VBoxContainer _contentContainer;
    private Label _stripPercentLabel;
    private GoalSatisfactionBar _goalSatisfactionBar;
    private Label _quotasLabel;
    private GoalsCompletedPopup _goalsCompletedPopup;

    private bool _isExpanded = true;
    private bool _hasShownGoalsCompletedPopup;
    private float _latestCitySatisfaction;
    private int _latestFilledQuotas;
    private int _latestTargetQuotas;

    public override void _Ready()
    {
        _headerButton = GetNode<Button>("HeaderButton");
        _chevronLabel = GetNode<Label>("HeaderButton/MarginContainer/HeaderRow/ChevronLabel");
        _contentContainer = GetNode<VBoxContainer>("ContentContainer");
        _stripPercentLabel = GetNode<Label>("SatisfactionStrip/VBox/Row/SatisfactionPercentLabel");
        _goalSatisfactionBar = GetNode<GoalSatisfactionBar>("SatisfactionStrip/VBox/GoalSatisfactionBar");
        _quotasLabel = GetNode<Label>("ContentContainer/CityGoalCard/VBox/QuotasLabel");
        _goalsCompletedPopup = GetNodeOrNull<GoalsCompletedPopup>("../GoalsCompletedPopup");

        _headerButton.Pressed += ToggleExpanded;
        LevelState.OnCitySatisfactionChanged += OnCitySatisfactionChanged;
        LevelState.OnHouseStatusesUpdated += RefreshQuotasDisplay;

        OnCitySatisfactionChanged(LevelState.CitySatisfaction);
        RefreshQuotasDisplay();
        // Level._Ready() sets LevelState.CurrentLevel after child UI nodes finish _Ready().
        CallDeferred(nameof(RefreshLevelGoalDisplays));
    }

    public override void _ExitTree()
    {
        LevelState.OnCitySatisfactionChanged -= OnCitySatisfactionChanged;
        LevelState.OnHouseStatusesUpdated -= RefreshQuotasDisplay;
    }

    private void RefreshLevelGoalDisplays()
    {
        OnCitySatisfactionChanged(LevelState.CitySatisfaction);
        RefreshQuotasDisplay();
    }

    private void ToggleExpanded()
    {
        _isExpanded = !_isExpanded;
        _contentContainer.Visible = _isExpanded;
        _chevronLabel.Text = _isExpanded ? "▴" : "▾";
    }

    private void OnCitySatisfactionChanged(float citySatisfaction)
    {
        _latestCitySatisfaction = citySatisfaction;
        float targetSatisfaction = (LevelState.CurrentLevel as Level)?.TargetCitySatisfaction
            ?? GlobalConstants.DefaultTargetSatisfaction;
        _goalSatisfactionBar.GoalFraction = targetSatisfaction;

        int percent = Mathf.RoundToInt(citySatisfaction * 100f);
        int goalPercent = Mathf.RoundToInt(targetSatisfaction * 100f);
        _stripPercentLabel.Text = $"{percent}% / {goalPercent}%";
        _goalSatisfactionBar.SetSatisfaction(citySatisfaction);

        TryTriggerGoalsCompletedPopup();
    }

    private void RefreshQuotasDisplay()
    {
        int filledQuotas = DestinationMetrics.CountFilledDestinationQuotas(
            LevelState.AllDestinations,
            LevelState.AllHouses);
        int targetQuotas = (LevelState.CurrentLevel as Level)?.TargetQuotasToFill
            ?? GlobalConstants.DefaultTargetQuotasToFill;

        _latestFilledQuotas = filledQuotas;
        _latestTargetQuotas = targetQuotas;

        _quotasLabel.Text = $"Quotas filled: {filledQuotas} / {targetQuotas}";

        bool goalMet = targetQuotas > 0 && filledQuotas >= targetQuotas;
        _quotasLabel.AddThemeColorOverride("font_color", goalMet ? GoalMetTextColor : GoalInProgressTextColor);

        TryTriggerGoalsCompletedPopup();
    }

    private void TryTriggerGoalsCompletedPopup()
    {
        if (_hasShownGoalsCompletedPopup || _goalsCompletedPopup == null || !DayState.IsDayActive)
            return;

        if (LevelGoalEvaluator.AreLevelGoalsMet(
                _latestCitySatisfaction,
                _goalSatisfactionBar.GoalFraction,
                _latestFilledQuotas,
                _latestTargetQuotas))
        {
            _hasShownGoalsCompletedPopup = true;
            _goalsCompletedPopup.ShowPopup();
        }
    }
}
