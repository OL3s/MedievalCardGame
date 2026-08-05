using Godot;
using MedievalCardGame.Diagnostics;

namespace MedievalCardGame.Application;

public static class GameSettings
{
    private const string SettingsPath = "user://settings.cfg";
    private const bool DefaultFullscreen = false;
    private const bool DefaultShowFactionNames = true;
    private const bool DefaultReduceMotion = false;
    private const bool DefaultTapToAdvanceResults = false;
    private const bool DefaultEnableTutorial = true;

    public static bool Fullscreen { get; private set; } = DefaultFullscreen;
    public static bool ShowFactionNames { get; private set; } = DefaultShowFactionNames;
    public static bool ReduceMotion { get; private set; } = DefaultReduceMotion;
    public static bool TapToAdvanceResults { get; private set; } = DefaultTapToAdvanceResults;
    public static bool EnableTutorial { get; private set; } = DefaultEnableTutorial;

    public static void Load()
    {
        SetDefaults();
        ConfigFile config = new();
        if (config.Load(SettingsPath) == Error.Ok)
        {
            Fullscreen = config.GetValue("display", "fullscreen", DefaultFullscreen).AsBool();
            ShowFactionNames = config
                .GetValue("display", "show_faction_names", DefaultShowFactionNames)
                .AsBool();
            ReduceMotion = config
                .GetValue("accessibility", "reduce_motion", DefaultReduceMotion)
                .AsBool();
            TapToAdvanceResults = config
                .GetValue(
                    "accessibility",
                    "tap_to_advance_results",
                    DefaultTapToAdvanceResults)
                .AsBool();
            EnableTutorial = config
                .GetValue("gameplay", "enable_tutorial", DefaultEnableTutorial)
                .AsBool();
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

    public static void SetShowFactionNames(bool enabled)
    {
        ShowFactionNames = enabled;
        Save();
    }

    public static void SetTapToAdvanceResults(bool enabled)
    {
        TapToAdvanceResults = enabled;
        Save();
    }

    public static void SetEnableTutorial(bool enabled)
    {
        EnableTutorial = enabled;
        Save();
    }

    public static bool ResetToDefaults(out string error)
    {
        SetDefaults();
        ApplyFullscreen();
        return TrySave(out error);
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

    private static void SetDefaults()
    {
        Fullscreen = DefaultFullscreen;
        ShowFactionNames = DefaultShowFactionNames;
        ReduceMotion = DefaultReduceMotion;
        TapToAdvanceResults = DefaultTapToAdvanceResults;
        EnableTutorial = DefaultEnableTutorial;
    }

    private static void Save()
    {
        if (!TrySave(out string error))
        {
            GameLog.Warning("SETTINGS", error);
        }
    }

    private static bool TrySave(out string error)
    {
        ConfigFile config = new();
        config.SetValue("display", "fullscreen", Fullscreen);
        config.SetValue("display", "show_faction_names", ShowFactionNames);
        config.SetValue("accessibility", "reduce_motion", ReduceMotion);
        config.SetValue("accessibility", "tap_to_advance_results", TapToAdvanceResults);
        config.SetValue("gameplay", "enable_tutorial", EnableTutorial);
        Error saveError = config.Save(SettingsPath);
        if (saveError != Error.Ok)
        {
            error = $"Could not save settings: {saveError}";
            return false;
        }

        error = string.Empty;
        return true;
    }
}
