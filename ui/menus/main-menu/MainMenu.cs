using Godot;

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

        GetNode<Button>("CenterContainer/VBoxContainer/PlayButton").Pressed += OnPlayPressed;
        GetNode<Button>("CenterContainer/VBoxContainer/SettingsButton").Pressed += OnSettingsPressed;
        GetNode<Button>("CenterContainer/VBoxContainer/QuitButton").Pressed += OnQuitPressed;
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
