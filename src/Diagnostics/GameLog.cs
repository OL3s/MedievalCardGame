using Godot;

namespace MedievalCardGame.Diagnostics;

public static class GameLog
{
    public static bool Enabled { get; private set; }
    public static bool Verbose { get; private set; }

    public static void Configure(bool enabled, bool verbose)
    {
        Enabled = enabled;
        Verbose = enabled && verbose;
    }

    public static void Info(string category, string message)
    {
        if (Enabled)
        {
            GD.Print(Format(category, message));
        }
    }

    public static void Detail(string category, string message)
    {
        if (Verbose)
        {
            GD.Print(Format(category, message));
        }
    }

    public static void Warning(string category, string message)
    {
        if (Enabled)
        {
            GD.Print(Format($"WARN:{category}", message));
        }
    }

    public static void Error(string category, string message)
    {
        GD.PrintErr(Format($"ERROR:{category}", message));
    }

    public static string OneLine(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? "<empty>"
            : value.Replace('\r', ' ').Replace('\n', ' ').Trim();
    }

    private static string Format(string category, string message)
    {
        return $"[GAME][{category}] {OneLine(message)}";
    }
}
