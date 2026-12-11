using Godot;
using System;
using System.Threading.Tasks.Dataflow;


public partial class SettingsMenu : PanelContainer
{
    private Button _closeMenuButton, _exitGameButton, _saveButton, _resetButton;
    public static Slider _audioAdjust;


    public override void _Ready()
    {
        Visible = false;

        _audioAdjust = GetNode<Slider>("SettingsVBox/VolumeContainer/VolumeSlider");
        _exitGameButton = GetNode<Button>("SettingsVBox/ExitGameButton");
        _saveButton = GetNode<Button>("SettingsVBox/SaveButton");
        _resetButton = GetNode<Button>("SettingsVBox/ResetButton");
        _closeMenuButton = GetNode<Button>("SettingsVBox/CloseMenuButton");

        _audioAdjust.ValueChanged += _onAudioLevelChanged;
        _exitGameButton.Pressed += _onExitGameButtonPressed;
        _saveButton.Pressed += _onSaveButtonPressed;
        _resetButton.Pressed += _onResetButtonPressed;
        _closeMenuButton.Pressed += _onCloseMenuButtonPressed;

        _audioAdjust.Value = Mathf.InverseLerp(-20.0f, 7.0f, SoundManager.Instance.SoundEffectVolume) * 100.0f;

    }


    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
        {
            if (keyEvent.Keycode == Key.Escape)
            {
                if (Visible) hideMenu();
                else showMenu();
            }
        }
    }


    private void _onAudioLevelChanged(double audioLevel)
    {
        SoundManager.Instance.SoundEffectVolume = Mathf.Lerp(-20.0f, 7.0f, (float)audioLevel / 100.0f);
    }


    private void _onExitGameButtonPressed()
    {
        SaveGame.SaveCurrentLevel();
        SaveSettings.SavePlayerSettings(SoundManager.Instance.SoundEffectVolume);
        GetTree().Quit();
    }


    private void _onCloseMenuButtonPressed()
    {
        hideMenu();
    }


    private void showMenu()
    {
        Show();
        GetTree().Paused = true;
    }


    private void hideMenu()
    {
        Hide();
        GetTree().Paused = false;
    }

    public void _onSaveButtonPressed()
    {
        if (SaveGame.SaveCurrentLevel())
        {
            SaveSettings.SavePlayerSettings(SoundManager.Instance.SoundEffectVolume);
            GD.Print("Level saved.");
        }
        else
        {
            GD.PushError("Could not save the level.");
        }
    }

    public void _onResetButtonPressed()
    {
        GD.Print("Reset clicked!");

        SaveGame.ResetGame();
    }

}
