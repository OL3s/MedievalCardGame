using System.Globalization;

namespace MedievalCardGame.Cli;

public sealed record CommandLineOptions(
    int? AutoplayEvents,
    ulong? Seed,
    string? AssetGalleryOutput,
    bool ShowHelp,
    bool ResetSettings,
    bool AbandonRun,
    bool RunTests)
{
    public const int MaximumAutoplayEvents = 100_000;

    public static string HelpText =>
        "Feudal Simulator command-line tools\n"
        + "\n"
        + "Usage:\n"
        + "  godot --headless --path . -- --autoplay <event-count> [--seed <number>]\n"
        + "  godot --path . -- --capture-asset-gallery <output-directory>\n"
        + "  godot --headless --path . -- --reset-settings\n"
        + "  godot --headless --path . -- --abandon-run\n"
        + "  godot --headless --path . -- --run-tests\n"
        + "  godot --headless --path . -- --help\n"
        + "\n"
        + "Options:\n"
        + "  --autoplay <event-count>  Resolve up to this many events using random valid choices.\n"
        + "  --seed <number>            Reproduce event and choice selection for an autoplay run.\n"
        + "  --capture-asset-gallery    Render the complete production asset gallery as PNG pages.\n"
        + "  --reset-settings           Restore every player setting to its default value.\n"
        + "  --abandon-run              Finalize the current autosave and award its projected XP.\n"
        + "  --run-tests                Run deterministic assertion-based gameplay tests.\n"
        + "  --help, -h                 Print this help text.\n"
        + "\n"
        + "Choose one command mode per invocation. Commands exit 0 on success, 2 on an\n"
        + "operational failure, and 64 when command-line arguments are invalid.";

    public static bool TryParse(
        IReadOnlyList<string> arguments,
        out CommandLineOptions options,
        out string error)
    {
        int? autoplayEvents = null;
        ulong? seed = null;
        string? assetGalleryOutput = null;
        bool showHelp = false;
        bool resetSettings = false;
        bool abandonRun = false;
        bool runTests = false;

        for (int index = 0; index < arguments.Count; index++)
        {
            string argument = arguments[index];

            if (argument is "--help" or "-h")
            {
                if (showHelp)
                {
                    return Fail("--help may only be provided once", out options, out error);
                }

                showHelp = true;
                continue;
            }

            if (argument == "--reset-settings")
            {
                if (resetSettings)
                {
                    return Fail(
                        "--reset-settings may only be provided once",
                        out options,
                        out error);
                }

                resetSettings = true;
                continue;
            }

            if (argument == "--abandon-run")
            {
                if (abandonRun)
                {
                    return Fail(
                        "--abandon-run may only be provided once",
                        out options,
                        out error);
                }

                abandonRun = true;
                continue;
            }

            if (argument == "--run-tests")
            {
                if (runTests)
                {
                    return Fail("--run-tests may only be provided once", out options, out error);
                }

                runTests = true;
                continue;
            }

            if (TryReadValue(arguments, ref index, argument, "--autoplay", out string? autoplayValue))
            {
                if (autoplayEvents.HasValue)
                {
                    return Fail("--autoplay may only be provided once", out options, out error);
                }

                if (!int.TryParse(
                        autoplayValue,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out int parsedCount)
                    || parsedCount <= 0
                    || parsedCount > MaximumAutoplayEvents)
                {
                    return Fail(
                        $"--autoplay must be between 1 and {MaximumAutoplayEvents}",
                        out options,
                        out error);
                }

                autoplayEvents = parsedCount;
                continue;
            }

            if (TryReadValue(arguments, ref index, argument, "--seed", out string? seedValue))
            {
                if (seed.HasValue)
                {
                    return Fail("--seed may only be provided once", out options, out error);
                }

                if (!ulong.TryParse(
                        seedValue,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out ulong parsedSeed))
                {
                    return Fail(
                        "--seed must be an unsigned whole number",
                        out options,
                        out error);
                }

                seed = parsedSeed;
                continue;
            }

            if (TryReadValue(
                    arguments,
                    ref index,
                    argument,
                    "--capture-asset-gallery",
                    out string? galleryOutput))
            {
                if (assetGalleryOutput is not null)
                {
                    return Fail(
                        "--capture-asset-gallery may only be provided once",
                        out options,
                        out error);
                }

                if (string.IsNullOrWhiteSpace(galleryOutput)
                    || galleryOutput.StartsWith("-", StringComparison.Ordinal))
                {
                    return Fail(
                        "--capture-asset-gallery requires an output directory",
                        out options,
                        out error);
                }

                assetGalleryOutput = galleryOutput;
                continue;
            }

            return Fail($"Unknown argument: {argument}", out options, out error);
        }

        if (seed.HasValue && !autoplayEvents.HasValue)
        {
            return Fail("--seed requires --autoplay", out options, out error);
        }

        int commandModeCount = (autoplayEvents.HasValue ? 1 : 0)
            + (assetGalleryOutput is not null ? 1 : 0)
            + (showHelp ? 1 : 0)
            + (resetSettings ? 1 : 0)
            + (abandonRun ? 1 : 0)
            + (runTests ? 1 : 0);
        if (commandModeCount > 1)
        {
            return Fail("Choose only one command mode", out options, out error);
        }

        options = new CommandLineOptions(
            autoplayEvents,
            seed,
            assetGalleryOutput,
            showHelp,
            resetSettings,
            abandonRun,
            runTests);
        error = string.Empty;
        return true;
    }

    private static bool TryReadValue(
        IReadOnlyList<string> arguments,
        ref int index,
        string argument,
        string optionName,
        out string? value)
    {
        if (argument.StartsWith($"{optionName}=", StringComparison.Ordinal))
        {
            value = argument[(optionName.Length + 1)..];
            return true;
        }

        if (!string.Equals(argument, optionName, StringComparison.Ordinal))
        {
            value = null;
            return false;
        }

        if (index + 1 >= arguments.Count)
        {
            value = string.Empty;
            return true;
        }

        index++;
        value = arguments[index];
        return true;
    }

    private static bool Fail(
        string message,
        out CommandLineOptions options,
        out string error)
    {
        options = new CommandLineOptions(null, null, null, false, false, false, false);
        error = message;
        return false;
    }
}
