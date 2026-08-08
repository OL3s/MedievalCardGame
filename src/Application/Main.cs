using Godot;
using MedievalCardGame.Cli;
using MedievalCardGame.Content;
using MedievalCardGame.Diagnostics;
using MedievalCardGame.Dev;
using MedievalCardGame.Persistence;
using MedievalCardGame.Systems;
using MedievalCardGame.UI;

namespace MedievalCardGame.Application;

public partial class Main : Node
{
	[Export] public PackedScene? MainMenuScene { get; set; }
	[Export] public PackedScene? GameScreenScene { get; set; }
	[Export] public PackedScene? DevMenuScene { get; set; }
	[Export] public PackedScene? AssetGalleryScene { get; set; }

	public string? SavePathOverride { get; set; }

	private ContentCatalog? _catalog;
	private SaveManager? _saveManager;
	private CanvasItem? _currentScreen;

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

		if (options.ResetSettings)
		{
			GameLog.Configure(enabled: true, verbose: false);
			bool reset = GameSettings.ResetToDefaults(out string resetError);
			if (reset)
			{
				GameLog.Info("SETTINGS", "Reset settings to defaults");
			}
			else
			{
				GameLog.Error("SETTINGS", resetError);
			}

			GetTree().Quit(reset ? 0 : 2);
			return;
		}

		if (options.AbandonRun)
		{
			GameLog.Configure(enabled: true, verbose: false);
			bool abandoned = new SaveManager(SavePathOverride).DeleteSave(out _);
			GetTree().Quit(abandoned ? 0 : 2);
			return;
		}

		if (options.AutoplayEvents.HasValue)
		{
			GameLog.Configure(enabled: true, verbose: true);
			AutoplayResult result = AutoplayRunner.Run(options.AutoplayEvents.Value, options.Seed);
			GetTree().Quit(result.ExitCode);
			return;
		}

		if (options.AssetGalleryOutput is not null)
		{
			GameLog.Configure(enabled: true, verbose: false);
			if (AssetGalleryScene is null)
			{
				GameLog.Error("ASSET_GALLERY", "Asset gallery scene is not configured");
				GetTree().Quit(2);
				return;
			}

			AddChild(new AssetGalleryCaptureRunner
			{
				GalleryScene = AssetGalleryScene,
				Catalog = DemoContent.CreateCatalog(),
				OutputDirectory = options.AssetGalleryOutput,
			});
			return;
		}

		GameLog.Configure(enabled: OS.IsDebugBuild(), verbose: OS.IsDebugBuild());
		GameLog.Info("APP", "Starting interactive game");

		if (MainMenuScene is null || GameScreenScene is null)
		{
			GameLog.Error("APP", "Interactive scenes are not configured");
			GetTree().Quit(2);
			return;
		}

		GameSettings.Load();
		_catalog = DemoContent.CreateCatalog();
		_saveManager = new SaveManager(SavePathOverride);
		ShowMainMenu();
	}

	private void ShowMainMenu(string status = "", bool focusDevTools = false)
	{
		bool continueAvailable = _saveManager!.HasValidSave(_catalog!, out string saveError);
		if (string.IsNullOrWhiteSpace(status)
			&& _saveManager.SaveExists
			&& !continueAvailable)
		{
			status = saveError;
		}

		MainMenu menu = MainMenuScene!.Instantiate<MainMenu>();
		menu.ContinueAvailable = continueAvailable;
		menu.FocusDevToolsOnReady = focusDevTools;
		menu.StatusText = status;
		menu.ContinueRequested += ContinueRun;
		menu.NewRunRequested += StartNewRun;
		menu.AbandonRunRequested += AbandonRun;
		if (OS.IsDebugBuild() && DevMenuScene is not null && AssetGalleryScene is not null)
		{
			menu.DevToolsRequested += ShowDevMenu;
		}
		menu.ExitRequested += () => GetTree().Quit();
		ReplaceScreen(menu);
	}

	private void ShowDevMenu()
	{
		if (!OS.IsDebugBuild() || DevMenuScene is null)
		{
			ShowMainMenu();
			return;
		}

		DevMenu menu = DevMenuScene.Instantiate<DevMenu>();
		menu.AssetGalleryRequested += ShowAssetGallery;
		menu.BackRequested += () => ShowMainMenu(focusDevTools: true);
		ReplaceScreen(menu);
	}

	private void ShowAssetGallery()
	{
		if (!OS.IsDebugBuild() || AssetGalleryScene is null)
		{
			ShowDevMenu();
			return;
		}

		AssetGallery gallery = AssetGalleryScene.Instantiate<AssetGallery>();
		gallery.Catalog = _catalog;
		gallery.BackRequested += ShowDevMenu;
		ReplaceScreen(gallery);
	}

	private void ContinueRun()
	{
		if (_saveManager!.TryLoad(_catalog!, out GameSession? session, out string error)
			&& session is not null)
		{
			ShowGame(session);
			return;
		}

		ShowMainMenu(error);
	}

	private void StartNewRun()
	{
		GameSession session = new(_catalog!.CreateInitialState());
		if (!_saveManager!.SaveBetweenTurns(session, out string error))
		{
			ShowMainMenu($"A new run could not be saved. The previous run was kept. {error}");
			return;
		}

		ShowGame(session);
	}

	private void AbandonRun()
	{
		if (!_saveManager!.DeleteSave(out string error))
		{
			ShowMainMenu(error);
			return;
		}

		ShowMainMenu();
	}

	private void ShowGame(GameSession session)
	{
		GameScreen gameScreen = GameScreenScene!.Instantiate<GameScreen>();
		gameScreen.Session = session;
		gameScreen.BetweenTurnsReached += SaveRun;
		gameScreen.RunEnded += () => DeleteRun(gameScreen);
		gameScreen.NewRunRequested += StartNewRun;
		gameScreen.MenuRequested += () => ShowMainMenu();
		ReplaceScreen(gameScreen);
	}

	private void SaveRun(GameSession session)
	{
		if (!_saveManager!.SaveBetweenTurns(session, out string error))
		{
			Callable.From(
				() => ShowMainMenu(
					$"Autosave failed, so the run was paused before the next event. {error}"))
				.CallDeferred();
		}
	}

	private void DeleteRun(GameScreen gameScreen)
	{
		if (!_saveManager!.InvalidateTerminalSave(out string error))
		{
			GameLog.Error("SAVE", $"Terminal run could not invalidate Continue. {error}");
			gameScreen.SetRunEndWarning(
				"Warning: the old autosave could not be invalidated. Begin a new run before quitting.");
		}
	}

	private void ReplaceScreen(CanvasItem nextScreen)
	{
		if (_currentScreen is not null && IsInstanceValid(_currentScreen))
		{
			RemoveChild(_currentScreen);
			_currentScreen.QueueFree();
		}

		_currentScreen = nextScreen;
		AddChild(nextScreen);
	}
}
