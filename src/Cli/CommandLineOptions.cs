using System.Globalization;

namespace MedievalCardGame.Cli;

public sealed record CommandLineOptions(int? AutoplayEvents, ulong? Seed, bool ShowHelp)
{
    public const int MaximumAutoplayEvents = 100_000;

    public static string HelpText =>
        "Crown and Consequence command-line tools\n"
        + "\n"
        + "Usage:\n"
        + "  godot --headless --path . -- --autoplay <event-count> [--seed <number>]\n"
        + "  godot --headless --path . -- --help\n"
        + "\n"
        + "Options:\n"
        + "  --autoplay <event-count>  Resolve up to this many events using random valid choices.\n"
        + "  --seed <number>            Reproduce event and choice selection for an autoplay run.\n"
        + "  --help, -h                 Print this help text.\n"
        + "\n"
        + "Autoplay exits 0 after reaching the limit or a valid game over, 2 if no event can be\n"
        + "drawn, and 64 when command-line arguments are invalid.";

    public static bool TryParse(
        IReadOnlyList<string> arguments,
        out CommandLineOptions options,
        out string error)
    {
        int? autoplayEvents = null;
        ulong? seed = null;
        bool showHelp = false;

        for (int index = 0; index < arguments.Count; index++)
        {
            string argument = arguments[index];

            if (argument is "--help" or "-h")
            {
                showHelp = true;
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

            return Fail($"Unknown argument: {argument}", out options, out error);
        }

        if (seed.HasValue && !autoplayEvents.HasValue)
        {
            return Fail("--seed requires --autoplay", out options, out error);
        }

        options = new CommandLineOptions(autoplayEvents, seed, showHelp);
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
        options = new CommandLineOptions(null, null, false);
        error = message;
        return false;
    }
}
