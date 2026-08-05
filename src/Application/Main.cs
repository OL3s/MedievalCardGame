using Godot;
using MedievalCardGame.Cli;
using MedievalCardGame.Diagnostics;

namespace MedievalCardGame.Application;

public partial class Main : Node
{
    [Export] public PackedScene? GameScreenScene { get; set; }

    public override void _Ready()
    {
        string[] arguments = OS.GetCmdlineUserArgs();
        if (!CommandLineOptions.TryParse(arguments, out CommandLineOptions options, out string error))
        {
            GameLog.Configure(enabled: true, verbose: true);
            GameLog.Error("CLI", error);
            GD.Print(CommandLineOptions.HelpText);
            GetTree().Quit(64);
            return;
        }

        if (options.ShowHelp)
        {
            GD.Print(CommandLineOptions.HelpText);
            GetTree().Quit();
            return;
        }

        if (options.AutoplayEvents.HasValue)
        {
            GameLog.Configure(enabled: true, verbose: true);
            AutoplayResult result = AutoplayRunner.Run(options.AutoplayEvents.Value, options.Seed);
            GetTree().Quit(result.ExitCode);
            return;
        }

        GameLog.Configure(enabled: OS.IsDebugBuild(), verbose: OS.IsDebugBuild());
        GameLog.Info("APP", "Starting interactive game");

        if (GameScreenScene is null)
        {
            GameLog.Error("APP", "GameScreenScene is not configured");
            GetTree().Quit(2);
            return;
        }

        AddChild(GameScreenScene.Instantiate());
    }
}
