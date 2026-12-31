using Godot;
using BusRouting.Utils.Constants;

namespace BusRouting.UI.LevelHud.CityTasks;

/// <summary>
/// Sharp-cornered satisfaction progress bar that displays a shaded goal zone
/// up to <see cref="GoalFraction"/>, a crisp goal marker line, and switches
/// its fill color to green once city satisfaction meets or exceeds the goal.
/// </summary>
public partial class GoalSatisfactionBar : Control
{
    private static readonly Color TrackColor = new(0.88f, 0.9f, 0.93f, 1f);
    private static readonly Color GoalZoneColor = new(0.78f, 0.81f, 0.86f, 1f);
    private static readonly Color InProgressFillColor = new(0.22f, 0.25f, 0.3f, 1f);
    private static readonly Color GoalMetFillColor = new(0.18f, 0.62f, 0.34f, 1f);
    private static readonly Color GoalMarkerColor = new(0.18f, 0.21f, 0.26f, 1f);

    [Export]
    public float GoalFraction { get; set; } = GlobalConstants.DefaultTargetSatisfaction;

    private float _currentSatisfaction;

    public void SetSatisfaction(float satisfaction)
    {
        _currentSatisfaction = Mathf.Clamp(satisfaction, 0f, 1f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 size = Size;
        if (size.X <= 0f || size.Y <= 0f)
            return;

        float goalX = Mathf.Clamp(GoalFraction, 0f, 1f) * size.X;
        float fillWidth = _currentSatisfaction * size.X;
        bool goalMet = _currentSatisfaction >= GoalFraction;

        // Base track (0% -> 100%)
        DrawRect(new Rect2(Vector2.Zero, size), TrackColor, filled: true);

        // Shaded target zone (0% -> GoalFraction)
        if (goalX > 0f)
        {
            DrawRect(new Rect2(0f, 0f, goalX, size.Y), GoalZoneColor, filled: true);
        }

        // Live satisfaction fill
        if (fillWidth > 0f)
        {
            Color fillColor = goalMet ? GoalMetFillColor : InProgressFillColor;
            DrawRect(new Rect2(0f, 0f, fillWidth, size.Y), fillColor, filled: true);
        }

        // Crisp vertical goal marker line
        DrawLine(new Vector2(goalX, 0f), new Vector2(goalX, size.Y), GoalMarkerColor, 2.0f);
    }
}
