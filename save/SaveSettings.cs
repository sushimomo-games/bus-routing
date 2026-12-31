using Godot;

namespace BusRouting.Save;

public static class SaveSettings
{
    private const string SaveSettingsPath = "user://player-settings.cfg";
    private const float DefaultVolume = -5.0f;

    public static void SavePlayerSettings(float volume)
    {
        ConfigFile config = new ConfigFile();

        config.SetValue("Audio", "SoundEffectVolume", volume);

        Error error = config.Save(SaveSettingsPath);

        if (error != Error.Ok) GD.PushError("Could not save player settings");
    }

    public static float LoadSoundEffectVolume()
    {
        ConfigFile config = new ConfigFile();

        if (!FileAccess.FileExists(SaveSettingsPath)) return DefaultVolume;

        Error error = config.Load(SaveSettingsPath);

        if (error != Error.Ok) return DefaultVolume;

        return (float)config.GetValue("Audio", "SoundEffectVolume", DefaultVolume);

    }
}