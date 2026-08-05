using Godot;
using MedievalCardGame.Diagnostics;

namespace MedievalCardGame.Application;

public static class GameSettings
{
    private const string SettingsPath = "user://settings.cfg";

    public static bool Fullscreen { get; private set; }
    public static bool ReduceMotion { get; private set; }

    public static void Load()
    {
        ConfigFile config = new();
        if (config.Load(SettingsPath) == Error.Ok)
        {
            Fullscreen = config.GetValue("display", "fullscreen", false).AsBool();
            ReduceMotion = config.GetValue("accessibility", "reduce_motion", false).AsBool();
        }

        ApplyFullscreen();
    }

    public static void SetFullscreen(bool enabled)
    {
        Fullscreen = enabled;
        ApplyFullscreen();
        Save();
    }

    public static void SetReduceMotion(bool enabled)
    {
        ReduceMotion = enabled;
        Save();
    }

    private static void ApplyFullscreen()
    {
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }

        DisplayServer.WindowSetMode(
            Fullscreen
                ? DisplayServer.WindowMode.Fullscreen
                : DisplayServer.WindowMode.Windowed);
    }

    private static void Save()
    {
        ConfigFile config = new();
        config.SetValue("display", "fullscreen", Fullscreen);
        config.SetValue("accessibility", "reduce_motion", ReduceMotion);
        Error error = config.Save(SettingsPath);
        if (error != Error.Ok)
        {
            GameLog.Warning("SETTINGS", $"Could not save settings: {error}");
        }
    }
}
