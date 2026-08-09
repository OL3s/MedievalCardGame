using Godot;
using MedievalCardGame.Diagnostics;

namespace MedievalCardGame.Application;

public enum PreviewResolution
{
    Desktop,
    Phone,
}

public static class GameSettings
{
    private const string SettingsPath = "user://settings.cfg";
    private const bool DefaultFullscreen = false;
    private const bool DefaultShowFactionNames = true;
    private const bool DefaultReduceMotion = false;
    private const bool DefaultTapToAdvanceResults = false;
    private const bool DefaultEnableTutorial = true;
    private const PreviewResolution DefaultPreviewResolution = PreviewResolution.Desktop;
    private static readonly Vector2I DesktopWindowSize = new(1280, 720);
    private static readonly Vector2I PhoneWindowSize = new(675, 1200);

    public static bool Fullscreen { get; private set; } = DefaultFullscreen;
    public static bool ShowFactionNames { get; private set; } = DefaultShowFactionNames;
    public static bool ReduceMotion { get; private set; } = DefaultReduceMotion;
    public static bool TapToAdvanceResults { get; private set; } = DefaultTapToAdvanceResults;
    public static bool EnableTutorial { get; private set; } = DefaultEnableTutorial;
    public static PreviewResolution CurrentPreviewResolution { get; private set; } = DefaultPreviewResolution;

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
            int savedResolution = config
                .GetValue("display", "preview_resolution", (int)DefaultPreviewResolution)
                .AsInt32();
            CurrentPreviewResolution = Enum.IsDefined((PreviewResolution)savedResolution)
                ? (PreviewResolution)savedResolution
                : DefaultPreviewResolution;
        }

        ApplyDisplaySettings();
    }

    public static void SetFullscreen(bool enabled)
    {
        Fullscreen = enabled;
        ApplyDisplaySettings();
        Save();
    }

    public static void SetPreviewResolution(PreviewResolution resolution)
    {
        CurrentPreviewResolution = resolution;
        ApplyDisplaySettings();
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
        ApplyDisplaySettings();
        return TrySave(out error);
    }

    private static void ApplyDisplaySettings()
    {
        if (DisplayServer.GetName() == "headless" || OS.HasFeature("mobile"))
        {
            return;
        }

        DisplayServer.WindowSetMode(
            Fullscreen
                ? DisplayServer.WindowMode.Fullscreen
                : DisplayServer.WindowMode.Windowed);
        if (!Fullscreen)
        {
            DisplayServer.WindowSetSize(
                CurrentPreviewResolution == PreviewResolution.Phone
                    ? PhoneWindowSize
                    : DesktopWindowSize);
        }
    }

    private static void SetDefaults()
    {
        Fullscreen = DefaultFullscreen;
        ShowFactionNames = DefaultShowFactionNames;
        ReduceMotion = DefaultReduceMotion;
        TapToAdvanceResults = DefaultTapToAdvanceResults;
        EnableTutorial = DefaultEnableTutorial;
        CurrentPreviewResolution = DefaultPreviewResolution;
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
        config.SetValue("display", "preview_resolution", (int)CurrentPreviewResolution);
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
