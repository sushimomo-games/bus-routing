using Godot;
using BusRouting.Levels;


namespace BusRouting.UI.LevelHud;

/// <summary>
/// Displays the city's overall transit satisfaction as a 0–100 progress bar.
/// Listens to <see cref="LevelState.OnCitySatisfactionChanged"/> rather than
/// computing satisfaction itself.
/// </summary>
public partial class SatisfactionProgressBar : ProgressBar
{
    public override void _Ready()
    {
        MinValue = 0;
        MaxValue = 100;

        LevelState.OnCitySatisfactionChanged += UpdateProgressBar;
        UpdateProgressBar(LevelState.CitySatisfaction);
    }

    public override void _ExitTree()
    {
        LevelState.OnCitySatisfactionChanged -= UpdateProgressBar;
    }

    /// <summary>
    /// Updates the progress bar from a normalized satisfaction value (0 to 1).
    /// </summary>
    private void UpdateProgressBar(float citySatisfaction)
    {
        Value = Mathf.Clamp(citySatisfaction * 100f, MinValue, MaxValue);
    }
}
