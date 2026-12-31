using Godot;
using System;
using System.Threading.Tasks.Dataflow;
using BusRouting.Save;
using BusRouting.Sound;


namespace BusRouting.UI.Menus.Settings;

/// <summary>
/// This script is to be attached to the SettingsMenu node.
/// It handles the functionality of the settings menu, including audio adjustment,
/// exiting the game, and resetting the saved state of the game.
/// </summary>
public partial class SettingsMenu : Control
{
    private Button _closeMenuButton, _exitGameButton, _resetButton;
    private Label _volumeValueLabel;
    public static Slider _audioAdjust;

    public override void _Ready()
    {
        Visible = false;

        _audioAdjust = GetNode<Slider>("SettingsPanel/SettingsVBox/VolumeContainer/VolumeSlider");
        _volumeValueLabel = GetNodeOrNull<Label>("SettingsPanel/SettingsVBox/VolumeContainer/VolumeHeaderRow/VolumeValueLabel");
        _exitGameButton = GetNode<Button>("SettingsPanel/SettingsVBox/ExitGameButton");
        _resetButton = GetNode<Button>("SettingsPanel/SettingsVBox/ResetButton");
        _closeMenuButton = GetNode<Button>("SettingsPanel/SettingsVBox/HeaderRow/CloseMenuButton");

        _audioAdjust.ValueChanged += _onAudioLevelChanged;
        _exitGameButton.Pressed += _onExitGameButtonPressed;
        _resetButton.Pressed += _onResetButtonPressed;
        _closeMenuButton.Pressed += _onCloseMenuButtonPressed;

        _audioAdjust.Value = Mathf.InverseLerp(-20.0f, 7.0f, SoundManager.Instance.SoundEffectVolume) * 100.0f;
        UpdateVolumeValueLabel(_audioAdjust.Value);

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
        UpdateVolumeValueLabel(audioLevel);
    }

    private void UpdateVolumeValueLabel(double audioLevel)
    {
        if (_volumeValueLabel != null)
        {
            _volumeValueLabel.Text = $"{Mathf.RoundToInt(audioLevel)}%";
        }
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

    public void _onResetButtonPressed()
    {
        GD.Print("Reset clicked!");

        SaveGame.ResetGame();
    }

}
