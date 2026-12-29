using Godot;

/// <summary>
/// Collapsible top-left panel combining the current level's City Goal card
/// and the active Mayor's Request card.
/// </summary>
public partial class CityTasksPanel : VBoxContainer
{
    private Button _headerButton;
    private Label _chevronLabel;
    private VBoxContainer _contentContainer;
    private Label _stripPercentLabel;
    private GoalSatisfactionBar _goalSatisfactionBar;

    private bool _isExpanded = true;

    public override void _Ready()
    {
        _headerButton = GetNode<Button>("HeaderButton");
        _chevronLabel = GetNode<Label>("HeaderButton/MarginContainer/HeaderRow/ChevronLabel");
        _contentContainer = GetNode<VBoxContainer>("ContentContainer");
        _stripPercentLabel = GetNode<Label>("SatisfactionStrip/VBox/Row/SatisfactionPercentLabel");
        _goalSatisfactionBar = GetNode<GoalSatisfactionBar>("SatisfactionStrip/VBox/GoalSatisfactionBar");

        _headerButton.Pressed += ToggleExpanded;
        LevelState.OnCitySatisfactionChanged += OnCitySatisfactionChanged;
        OnCitySatisfactionChanged(LevelState.CitySatisfaction);
    }

    public override void _ExitTree()
    {
        LevelState.OnCitySatisfactionChanged -= OnCitySatisfactionChanged;
    }

    private void ToggleExpanded()
    {
        _isExpanded = !_isExpanded;
        _contentContainer.Visible = _isExpanded;
        _chevronLabel.Text = _isExpanded ? "▴" : "▾";
    }

    private void OnCitySatisfactionChanged(float citySatisfaction)
    {
        int percent = Mathf.RoundToInt(citySatisfaction * 100f);
        int goalPercent = Mathf.RoundToInt(_goalSatisfactionBar.GoalFraction * 100f);
        _stripPercentLabel.Text = $"{percent}% / {goalPercent}%";
        _goalSatisfactionBar.SetSatisfaction(citySatisfaction);
    }
}
