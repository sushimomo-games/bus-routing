using Godot;
using BusRouting.UI.Menus.Settings;
using BusRouting.Utils.Constants;



namespace BusRouting.UI.Menus.MainMenu;

/// <summary>
/// Barebones main menu with Play, Settings, and Quit actions.
/// </summary>
public partial class MainMenu : Control
{
    [Export]
    public string LevelScenePath { get; set; } = Path.DefaultLevelScene;

    private SettingsMenu _settingsMenu;

    public override void _Ready()
    {
        _settingsMenu = GetNode<SettingsMenu>("SettingsMenu");

        GetNode<Button>("MenuContainer/PlayButton").Pressed += OnPlayPressed;
        GetNode<Button>("MenuContainer/SettingsButton").Pressed += OnSettingsPressed;
        GetNode<Button>("MenuContainer/QuitButton").Pressed += OnQuitPressed;
    }

    private void OnPlayPressed()
    {
        Error changeError = GetTree().ChangeSceneToFile(LevelScenePath);
        if (changeError != Error.Ok)
        {
            GD.PushError($"Could not load level scene '{LevelScenePath}': {changeError}");
        }
    }

    private void OnSettingsPressed()
    {
        _settingsMenu.Show();
    }

    private void OnQuitPressed()
    {
        GetTree().Quit();
    }
}
