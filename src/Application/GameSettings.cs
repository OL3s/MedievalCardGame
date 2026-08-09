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
    private const bool DefaultShowIndicatorNames = true;
    private const bool DefaultReduceMotion = false;
    private const bool DefaultTapToAdvanceResults = false;
    private const bool DefaultEnableTutorial = true;
    private const PreviewResolution DefaultPreviewResolution = PreviewResolution.Desktop;
    private static readonly Vector2I DesktopWindowSize = new(1280, 720);
    private static readonly Vector2I PhoneWindowSize = new(675, 1200);

    public static bool Fullscreen { get; private set; } = DefaultFullscreen;
    public static bool ShowIndicatorNames { get; private set; } = DefaultShowIndicatorNames;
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
            ShowIndicatorNames = config
                .GetValue(
                    "display",
                    "show_indicator_names",
                    config.GetValue(
                        "display",
                        "show_faction_names",
                        DefaultShowIndicatorNames))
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

    public static void SetShowIndicatorNames(bool enabled)
    {
        ShowIndicatorNames = enabled;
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

        DisplayServer.WindowMode desiredMode = Fullscreen
            ? DisplayServer.WindowMode.Fullscreen
            : DisplayServer.WindowMode.Windowed;
        if (DisplayServer.WindowGetMode() != desiredMode)
        {
            DisplayServer.WindowSetMode(desiredMode);
        }

        if (!Fullscreen)
        {
            // Linux window managers may finish a mode/configure request after this callback.
            // Deferring the size avoids waiting for unrelated window movement to apply it.
            Callable.From(ApplyWindowedPreviewSize).CallDeferred();
        }
    }

    private static void ApplyWindowedPreviewSize()
    {
        if (DisplayServer.WindowGetMode() != DisplayServer.WindowMode.Windowed)
        {
            return;
        }

        Window window = ((SceneTree)Engine.GetMainLoop()).Root;
        Vector2I requestedSize = CurrentPreviewResolution == PreviewResolution.Phone
            ? PhoneWindowSize
            : DesktopWindowSize;
        Vector2I fittedSize = FitWindowToUsableScreen(window, requestedSize);
        if (window.Size != fittedSize)
        {
            window.Size = fittedSize;
            Callable.From(window.MoveToCenter).CallDeferred();
        }
    }

    private static Vector2I FitWindowToUsableScreen(Window window, Vector2I requestedSize)
    {
        Rect2I usableScreen = DisplayServer.ScreenGetUsableRect(window.CurrentScreen);
        Vector2I decorationSize = window.GetSizeWithDecorations() - window.Size;
        Vector2I availableClientSize = usableScreen.Size - new Vector2I(
            Math.Max(0, decorationSize.X),
            Math.Max(0, decorationSize.Y));
        if (availableClientSize.X <= 0 || availableClientSize.Y <= 0)
        {
            return requestedSize;
        }

        double scale = Math.Min(
            1.0,
            Math.Min(
                (double)availableClientSize.X / requestedSize.X,
                (double)availableClientSize.Y / requestedSize.Y));
        return new Vector2I(
            Math.Max(1, (int)Math.Floor(requestedSize.X * scale)),
            Math.Max(1, (int)Math.Floor(requestedSize.Y * scale)));
    }

    private static void SetDefaults()
    {
        Fullscreen = DefaultFullscreen;
        ShowIndicatorNames = DefaultShowIndicatorNames;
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
        config.SetValue("display", "show_indicator_names", ShowIndicatorNames);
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
