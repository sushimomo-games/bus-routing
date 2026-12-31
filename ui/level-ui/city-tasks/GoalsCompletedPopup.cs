using Godot;

namespace BusRouting.UI.LevelHud.CityTasks;

/// <summary>
/// Compact popover shown near the city tasks panel when all city goals are met.
/// </summary>
public partial class GoalsCompletedPopup : PanelContainer
{
    private Button _dismissButton;

    public override void _Ready()
    {
        Visible = false;

        _dismissButton = GetNode<Button>("VBox/FooterRow/DismissButton");
        _dismissButton.Pressed += Dismiss;
    }

    /// <summary>
    /// Displays the notification without interrupting gameplay.
    /// </summary>
    public void ShowPopup()
    {
        Visible = true;
    }

    private void Dismiss()
    {
        Visible = false;
    }
}

