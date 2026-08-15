using System.Text.Json;
using Godot;
using MedievalCardGame.Content;
using MedievalCardGame.Data;
using MedievalCardGame.Data.Conditions;
using MedievalCardGame.Data.Effects;
using MedievalCardGame.Diagnostics;
using MedievalCardGame.Domain;
using MedievalCardGame.Persistence;
using MedievalCardGame.Systems;
using MedievalCardGame.UI;

namespace MedievalCardGame.Cli;

public static class ProgressionTestRunner
{
    public static int Run(PackedScene? mainMenuScene, PackedScene? gameScreenScene)
    {
        GameLog.Configure(enabled: false, verbose: false);
        (string Name, Action Test)[] tests =
        [
            ("level curve", TestLevelCurve),
            ("progression CLI contract", TestCommandLineContract),
            ("dynasty lifecycle and scoring", TestDynastyLifecycle),
            ("heir-safe game over", TestHeirSafeGameOver),
            ("terminal content validation", TestTerminalContentValidation),
            ("unbounded faction values and overflow bands", TestUnboundedFactionValuesAndOverflowBands),
            ("availability requires faction bands", TestAvailabilityRequiresFactionBands),
            ("active save round trip", TestSaveRoundTrip),
            ("profile award idempotency", TestProfileAwardIdempotency),
            ("progression UI binding", () => TestProgressionUi(mainMenuScene, gameScreenScene)),
        ];

        int failures = 0;
        foreach ((string name, Action test) in tests)
        {
            try
            {
                test();
                Console.WriteLine($"[TEST][PASS] {name}");
            }
            catch (Exception exception)
            {
                failures++;
                Console.Error.WriteLine($"[TEST][FAIL] {name}: {exception.Message}");
            }
        }

        Console.WriteLine($"[TEST][SUMMARY] passed={tests.Length - failures} failed={failures}");
        return failures == 0 ? 0 : 2;
    }

    private static void TestLevelCurve()
    {
        AssertLevel(0, 1, 0, 100);
        AssertLevel(99, 1, 99, 100);
        AssertLevel(100, 2, 0, 135);
        AssertLevel(235, 3, 0, 182);
        AssertLevel(369, 3, 134, 182);
        AssertLevel(417, 4, 0, 246);
    }

    private static void TestCommandLineContract()
    {
        Assert(
            CommandLineOptions.TryParse(
                new[] { "--run-tests" },
                out CommandLineOptions options,
                out string parseError),
            parseError);
        Assert(options.RunTests, "The progression test command was not selected.");
        Assert(
            !CommandLineOptions.TryParse(
                new[] { "--run-tests", "--autoplay", "1" },
                out _,
                out _),
            "The parser accepted multiple command modes.");
    }

    private static void TestDynastyLifecycle()
    {
        ContentCatalog catalog = DemoContent.CreateCatalog();
        KingdomState state = catalog.CreateInitialState();
        Dictionary<FactionId, Godot.Vector2I> initialFactions = Enum.GetValues<FactionId>()
            .ToDictionary(factionId => factionId, state.GetFaction);
        GameSession session = new(state, randomSeed: 42);

        AdvanceToCurrentTurn(state, 59);
        AddHeir(catalog, state);
        session.ApplySuccession(Array.Empty<string>(), null, null);
        state.AdvanceTurn();

        AdvanceToCurrentTurn(state, 83);
        AddHeir(catalog, state);
        session.ApplySuccession(Array.Empty<string>(), null, null);
        state.AdvanceTurn();

        AdvanceToCurrentTurn(state, 123);
        session.EndGame(GameOverCause.NoHeir, "Test dynasty ended.");
        state.AdvanceTurn();

        DynastyRunSummary summary = session.GetCompletedRunSummary();
        AssertSequence(summary.RulerLifespans, 59, 24, 40);
        AssertEqual(123L, summary.TotalDecrees, "total decrees");
        AssertEqual(369L, summary.AwardedXp, "dynasty XP");
        AssertEqual(3, summary.RulerCount, "ruler count");
        foreach ((FactionId factionId, Godot.Vector2I faction) in initialFactions)
        {
            AssertEqual(faction, state.GetFaction(factionId), $"{factionId} persisted");
        }
    }

    private static void TestHeirSafeGameOver()
    {
        ContentCatalog catalog = DemoContent.CreateCatalog();
        KingdomState state = catalog.CreateInitialState();
        AddHeir(catalog, state);
        GameSession session = new(state, randomSeed: 42);

        bool threw = false;
        try
        {
            session.EndGame(GameOverCause.NoHeir, "Invalid ending");
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }

        Assert(threw, "Game over must reject an active heir.");
        Assert(!session.IsGameOver, "Rejected game over mutated terminal state.");
    }

    private static void TestSaveRoundTrip()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            string savePath = System.IO.Path.Combine(directory, "autosave.json");
            ContentCatalog catalog = DemoContent.CreateCatalog();
            KingdomState state = catalog.CreateInitialState();
            GameSession session = new(state, randomSeed: 42);
            state.SetResource(KingdomResourceId.Food, -150);
            state.SetFactionValue(FactionId.Military, FactionProperty.Power, -40);
            state.SetFactionValue(FactionId.Nobility, FactionProperty.Power, 175);
            state.SetFactionValue(FactionId.Military, FactionProperty.Loyalty, -40);
            state.SetFactionValue(FactionId.Nobility, FactionProperty.Loyalty, 175);
            AdvanceToCurrentTurn(state, 12);
            AddHeir(catalog, state);
            session.ApplySuccession(Array.Empty<string>(), null, null);
            state.AdvanceTurn();

            GameSession persistedSession = GameSession.Restore(
                state,
                session.Generation,
                session.RandomSeed,
                session.RandomState,
                session.RunId,
                session.GetCompletedReignLifespansSnapshot(),
                new Dictionary<string, int>(StringComparer.Ordinal)
                {
                    ["lean-harvest"] = state.CurrentTurn - 1,
                },
                new Dictionary<string, int>(StringComparer.Ordinal)
                {
                    ["lean-harvest"] = state.CurrentTurn - 1,
                });

            SaveManager manager = new(savePath);
            Assert(manager.SaveBetweenTurns(persistedSession, out string saveError), saveError);
            Assert(manager.TryLoad(catalog, out GameSession? restored, out string loadError), loadError);
            Assert(restored is not null, "The restored session was null.");
            AssertEqual(persistedSession.RunId, restored!.RunId, "run ID");
            AssertEqual(persistedSession.Generation, restored.Generation, "restored reign");
            AssertSequence(restored.GetCompletedReignLifespansSnapshot(), 12);
            AssertEqual(persistedSession.ProjectedDynastyXp, restored.ProjectedDynastyXp, "restored XP");
            AssertEqual(-150, restored.State.GetResource(KingdomResourceId.Food), "restored resource debt");
            AssertEqual(
                -40,
                restored.State.GetFactionValue(FactionId.Military, FactionProperty.Power),
                "restored Power debt");
            AssertEqual(
                175,
                restored.State.GetFactionValue(FactionId.Nobility, FactionProperty.Power),
                "restored Power overcharge");
            AssertEqual(
                -40,
                restored.State.GetFactionValue(FactionId.Military, FactionProperty.Loyalty),
                "restored Loyalty debt");
            AssertEqual(
                175,
                restored.State.GetFactionValue(FactionId.Nobility, FactionProperty.Loyalty),
                "restored Loyalty overcharge");

            SaveGameDto invalid = JsonSerializer.Deserialize<SaveGameDto>(
                System.IO.File.ReadAllText(savePath))!;
            invalid.Version = 4;
            System.IO.File.WriteAllText(savePath, JsonSerializer.Serialize(invalid));
            Assert(
                !manager.HasValidSave(catalog, out _),
                "The save manager accepted the signed-Loyalty save version.");

            invalid.Version = SaveManager.CurrentVersion;
            invalid.CompletedReignLifespans[0] = 0;
            System.IO.File.WriteAllText(savePath, JsonSerializer.Serialize(invalid));
            Assert(
                !manager.HasValidSave(catalog, out _),
                "The save manager accepted a non-positive ruler lifespan.");
        }
        finally
        {
            TryDeleteDirectory(directory);
        }
    }


    private static void TestUnboundedFactionValuesAndOverflowBands()
    {
        KingdomState state = new();
        AssertEqual(
            KingdomState.NeutralFactionLoyalty,
            state.GetFactionValue(FactionId.Military, FactionProperty.Loyalty),
            "initial Loyalty");
        state.SetFactionValue(FactionId.Military, FactionProperty.Power, -40);
        state.ChangeFactionValue(FactionId.Military, FactionProperty.Power, -20);
        AssertEqual(-60, state.GetFactionValue(FactionId.Military, FactionProperty.Power), "Power debt");
        state.ChangeFactionValue(FactionId.Military, FactionProperty.Power, 30);
        AssertEqual(-30, state.GetFactionValue(FactionId.Military, FactionProperty.Power), "Power debt recovery");
        AssertEqual(
            (long)FactionPowerBand.Frail,
            state.GetFactionMetric(FactionId.Military, FactionMetric.PowerBand),
            "debt Power band");
        AssertEqual(0L, state.GetFactionMetric(FactionId.Military, FactionMetric.Influence), "debt Influence");

        state.SetFactionValue(FactionId.Military, FactionProperty.Power, 175);
        state.ChangeFactionValue(FactionId.Military, FactionProperty.Power, -25);
        state.SetFactionValue(FactionId.Military, FactionProperty.Loyalty, 75);
        AssertEqual(150, state.GetFactionValue(FactionId.Military, FactionProperty.Power), "Power overcharge spending");
        AssertEqual(
            (long)FactionPowerBand.Dominant,
            state.GetFactionMetric(FactionId.Military, FactionMetric.PowerBand),
            "overcharged Power band");
        AssertEqual(
            5000L,
            state.GetFactionMetric(FactionId.Military, FactionMetric.Influence),
            "overcharged Influence");

        state.SetFactionValue(FactionId.Military, FactionProperty.Loyalty, 150);
        state.ChangeFactionValue(FactionId.Military, FactionProperty.Loyalty, -25);
        AssertEqual(
            125,
            state.GetFactionValue(FactionId.Military, FactionProperty.Loyalty),
            "Loyalty overcharge spending");
        AssertEqual(
            (long)FactionLoyaltyBand.Devoted,
            state.GetFactionMetric(FactionId.Military, FactionMetric.LoyaltyBand),
            "overcharged Loyalty band");
        AssertEqual(10000L, state.GetFactionMetric(FactionId.Military, FactionMetric.Influence), "overcharged Loyalty Influence");

        state.SetFactionValue(FactionId.Military, FactionProperty.Loyalty, -40);
        state.ChangeFactionValue(FactionId.Military, FactionProperty.Loyalty, -20);
        state.ChangeFactionValue(FactionId.Military, FactionProperty.Loyalty, 30);
        AssertEqual(-30, state.GetFactionValue(FactionId.Military, FactionProperty.Loyalty), "Loyalty debt recovery");
        AssertEqual(
            (long)FactionLoyaltyBand.Hostile,
            state.GetFactionMetric(FactionId.Military, FactionMetric.LoyaltyBand),
            "debt Loyalty band");
        AssertEqual(-10000L, state.GetFactionMetric(FactionId.Military, FactionMetric.Influence), "debt Loyalty Influence");

        AssertEqual(0.0f, ConsequenceIndicator.CalculateUnderflowFraction(0), "zero underflow");
        AssertEqual(0.5f, ConsequenceIndicator.CalculateUnderflowFraction(-50), "half underflow");
        AssertEqual(1.0f, ConsequenceIndicator.CalculateUnderflowFraction(-150), "capped underflow");
        AssertEqual(0.0f, ConsequenceIndicator.CalculateOverchargeFraction(100), "zero overcharge");
        AssertEqual(0.5f, ConsequenceIndicator.CalculateOverchargeFraction(150), "half overcharge");
        AssertEqual(1.0f, ConsequenceIndicator.CalculateOverchargeFraction(250), "capped overcharge");
        AssertEqual(1, ConsequenceIndicator.CalculateOverflowSegmentCount(-1, 4), "first debt tier");
        AssertEqual(1, ConsequenceIndicator.CalculateOverflowSegmentCount(-25, 4), "first debt tier upper boundary");
        AssertEqual(2, ConsequenceIndicator.CalculateOverflowSegmentCount(-26, 4), "second debt tier");
        AssertEqual(1, ConsequenceIndicator.CalculateOverflowSegmentCount(101, 4), "first overcharge tier");
        AssertEqual(1, ConsequenceIndicator.CalculateOverflowSegmentCount(125, 4), "first overcharge tier upper boundary");
        AssertEqual(2, ConsequenceIndicator.CalculateOverflowSegmentCount(126, 4), "second overcharge tier");
        AssertEqual(4, ConsequenceIndicator.CalculateOverflowSegmentCount(250, 4), "capped overflow tier");
        AssertEqual(0, FactionIndicator.CalculateStrengthLevel(-1), "below-range block tag");
        AssertEqual(0, FactionIndicator.CalculateStrengthLevel(19), "Frail upper boundary");
        AssertEqual(1, FactionIndicator.CalculateStrengthLevel(20), "Weak lower boundary");
        AssertEqual(3, FactionIndicator.CalculateStrengthLevel(79), "Strong upper boundary");
        AssertEqual(4, FactionIndicator.CalculateStrengthLevel(80), "Dominant lower boundary");
        AssertEqual(4, FactionIndicator.CalculateStrengthLevel(101), "above-range block tag");
        AssertEqual(0, FactionIndicator.CalculateLoyaltyLevel(-1), "below-range Loyalty tag");
        AssertEqual(0, FactionIndicator.CalculateLoyaltyLevel(19), "Hostile upper boundary");
        AssertEqual(1, FactionIndicator.CalculateLoyaltyLevel(20), "Opposed lower boundary");
        AssertEqual(2, FactionIndicator.CalculateLoyaltyLevel(40), "Uncertain lower boundary");
        AssertEqual(3, FactionIndicator.CalculateLoyaltyLevel(60), "Supportive lower boundary");
        AssertEqual(4, FactionIndicator.CalculateLoyaltyLevel(80), "Devoted lower boundary");
        AssertEqual(4, FactionIndicator.CalculateLoyaltyLevel(101), "above-range Loyalty tag");
        AssertEqual(0, ResourceIndicator.CalculateFrameIndex(-1), "resource debt frame");
        AssertEqual(4, ResourceIndicator.CalculateFrameIndex(101), "resource overcharge frame");

        state.SetResource(KingdomResourceId.Gold, -40);
        state.ChangeResource(KingdomResourceId.Gold, -20);
        state.ChangeResource(KingdomResourceId.Gold, 30);
        AssertEqual(-30, state.GetResource(KingdomResourceId.Gold), "resource debt recovery");

        state.SetFactionValue(FactionId.Military, FactionProperty.Power, int.MaxValue);
        state.ChangeFactionValue(FactionId.Military, FactionProperty.Power, 1);
        AssertEqual(int.MaxValue, state.GetFactionValue(FactionId.Military, FactionProperty.Power), "maximum integer Power");
        state.SetResource(KingdomResourceId.Gold, int.MinValue);
        state.ChangeResource(KingdomResourceId.Gold, -1);
        AssertEqual(int.MinValue, state.GetResource(KingdomResourceId.Gold), "minimum integer resource");
        state.SetFactionValue(FactionId.Military, FactionProperty.Loyalty, int.MaxValue);
        state.ChangeFactionValue(FactionId.Military, FactionProperty.Loyalty, 1);
        AssertEqual(int.MaxValue, state.GetFactionValue(FactionId.Military, FactionProperty.Loyalty), "maximum integer Loyalty");
    }

    private static void TestAvailabilityRequiresFactionBands()
    {
        AssertRawAvailabilityRejected(onChoice: false);
        AssertRawAvailabilityRejected(onChoice: true);
        AssertInvalidBandRejected(powerBand: true);
        AssertInvalidBandRejected(powerBand: false);
    }

    private static void AssertInvalidBandRejected(bool powerBand)
    {
        DeckResource deck = new() { Id = "default", DisplayName = "Default" };
        SingleEvent eventResource = new()
        {
            Id = powerBand ? "invalid-power-band" : "invalid-loyalty-band",
            Title = "Invalid Band",
            Description = "This content must be rejected.",
        };
        eventResource.Conditions.Add(new FactionCondition
        {
            FactionId = FactionId.Military,
            Metric = powerBand ? FactionMetric.PowerBand : FactionMetric.LoyaltyBand,
            PowerBandValue = (FactionPowerBand)5,
            LoyaltyBandValue = (FactionLoyaltyBand)(-1),
        });
        eventResource.Choices.Add(new EventChoice
        {
            PreviewText = "Continue",
            ResultText = "Continued.",
        });
        deck.Events.Add(eventResource);

        bool threw = false;
        try
        {
            _ = new ContentCatalog(new[] { deck }, Array.Empty<EventAbstract>(), new[] { "default" });
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }

        Assert(threw, $"The catalog accepted an invalid {(powerBand ? "Power" : "Loyalty")}Band tag.");
    }

    private static void AssertRawAvailabilityRejected(bool onChoice)
    {
        DeckResource deck = new() { Id = "default", DisplayName = "Default" };
        SingleEvent eventResource = new()
        {
            Id = onChoice ? "raw-choice-condition" : "raw-event-condition",
            Title = "Raw Condition",
            Description = "This content must be rejected.",
        };
        EventChoice choice = new()
        {
            PreviewText = "Continue",
            ResultText = "Continued.",
        };
        FactionCondition rawCondition = new()
        {
            FactionId = FactionId.Military,
            Metric = onChoice ? FactionMetric.Loyalty : FactionMetric.Power,
            Comparison = ComparisonOperator.GreaterThanOrEqual,
            Value = 40,
        };
        if (onChoice)
        {
            choice.Conditions.Add(rawCondition);
        }
        else
        {
            eventResource.Conditions.Add(rawCondition);
        }

        eventResource.Choices.Add(choice);
        deck.Events.Add(eventResource);
        bool threw = false;
        try
        {
            _ = new ContentCatalog(new[] { deck }, Array.Empty<EventAbstract>(), new[] { "default" });
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }

        Assert(threw, $"The catalog accepted raw faction availability on an {(onChoice ? "choice" : "event")}.");
    }

    private static void TestTerminalContentValidation()
    {
        DeckResource deck = new()
        {
            Id = "default",
            DisplayName = "Default",
        };
        SingleEvent malformedDeath = new()
        {
            Id = "malformed-death",
            Title = "Malformed Death",
            Description = "This event must be rejected.",
        };
        EventChoice malformedChoice = new()
        {
            PreviewText = "End the dynasty",
            ResultText = "The dynasty ends.",
        };
        malformedChoice.Effects.Add(new GameOverEffect
        {
            Cause = GameOverCause.NoHeir,
            Reason = "No heir remains.",
        });
        malformedDeath.Choices.Add(malformedChoice);
        deck.Events.Add(malformedDeath);

        bool threw = false;
        try
        {
            _ = new ContentCatalog(new[] { deck }, Array.Empty<EventAbstract>(), new[] { "default" });
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }

        Assert(threw, "The catalog accepted a game-over choice without an inactive-heir condition.");

        DeckResource onDrawDeck = new()
        {
            Id = "default",
            DisplayName = "Default",
        };
        SingleEvent onDrawDeath = new()
        {
            Id = "on-draw-death",
            Title = "On-Draw Death",
            Description = "This event must also be rejected.",
        };
        onDrawDeath.OnDrawEffects.Add(new GameOverEffect
        {
            Cause = GameOverCause.NoHeir,
            Reason = "No heir remains.",
        });
        onDrawDeath.Choices.Add(new EventChoice
        {
            PreviewText = "Continue",
            ResultText = "Continue.",
        });
        onDrawDeck.Events.Add(onDrawDeath);

        threw = false;
        try
        {
            _ = new ContentCatalog(
                new[] { onDrawDeck },
                Array.Empty<EventAbstract>(),
                new[] { "default" });
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }

        Assert(threw, "The catalog accepted an on-draw game-over effect.");
    }

    private static void TestProfileAwardIdempotency()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            string profilePath = System.IO.Path.Combine(directory, "profile.json");
            ProfileManager manager = new(profilePath);
            DynastyRunSummary summary = new(Guid.NewGuid().ToString("D"), new[] { 59, 24, 40 });

            Assert(
                manager.Award(summary, out PlayerProfile first, out bool firstAwarded, out string firstError),
                firstError);
            Assert(firstAwarded, "The first award was not recorded.");
            AssertEqual(369L, first.LifetimeXp, "first lifetime XP");

            Assert(
                manager.Award(summary, out PlayerProfile second, out bool secondAwarded, out string secondError),
                secondError);
            Assert(!secondAwarded, "A duplicate run ID awarded XP twice.");
            AssertEqual(369L, second.LifetimeXp, "idempotent lifetime XP");
            AssertEqual(1, second.CompletedDynasties.Count, "completed dynasty count");

            ProfileManager reloadedManager = new(profilePath);
            Assert(reloadedManager.TryLoad(out PlayerProfile reloaded, out string loadError), loadError);
            AssertEqual(369L, reloaded.LifetimeXp, "reloaded lifetime XP");
            AssertSequence(reloaded.CompletedDynasties[0].RulerLifespans, 59, 24, 40);

            ProfileManager failingManager = new(directory);
            Assert(
                !failingManager.Award(summary, out _, out _, out _),
                "A profile award unexpectedly succeeded when the destination was a directory.");
        }
        finally
        {
            TryDeleteDirectory(directory);
        }
    }

    private static void TestProgressionUi(PackedScene? mainMenuScene, PackedScene? gameScreenScene)
    {
        Assert(mainMenuScene is not null, "The main-menu scene is not configured.");
        Assert(gameScreenScene is not null, "The game-screen scene is not configured.");
        SceneTree tree = (SceneTree)Engine.GetMainLoop();
        CompletedDynasty completed = new(
            Guid.NewGuid().ToString("D"),
            DateTimeOffset.UtcNow,
            new[] { 59, 24, 40 });
        PlayerProfile profile = new(new[] { completed });

        MainMenu menu = mainMenuScene!.Instantiate<MainMenu>();
        menu.Profile = profile;
        tree.Root.AddChild(menu);
        AssertEqual("LV 3", menu.GetNode<Label>("%ProfileLevelLabel").Text, "menu level label");
        AssertEqual(134.0, menu.GetNode<ProgressBar>("%ProfileProgressBar").Value, "menu XP bar");
        Assert(!menu.GetNode<Button>("%HistoryButton").Disabled, "Dynasty History remained disabled.");
        menu.GetNode<Button>("%HistoryButton").EmitSignal(BaseButton.SignalName.Pressed);
        Assert(menu.GetNode<PanelContainer>("%HistoryPanel").Visible, "Dynasty History did not open.");
        Assert(
            menu.GetNode<RichTextLabel>("%HistoryText").Text.Contains("369 XP", StringComparison.Ordinal),
            "Dynasty History omitted the completed award.");
        tree.Root.RemoveChild(menu);
        menu.Free();

        GameScreen gameScreen = gameScreenScene!.Instantiate<GameScreen>();
        gameScreen.Profile = profile;
        gameScreen.Session = new GameSession(DemoContent.CreateInitialState(), randomSeed: 42);
        tree.Root.AddChild(gameScreen);
        AssertEqual("LV 3", gameScreen.GetNode<Label>("%LevelLabel").Text, "game level label");
        AssertEqual("TURN 1  ·  REIGN 1", gameScreen.GetNode<Label>("%RunLabel").Text, "game run label");
        AssertEqual("0 XP", gameScreen.GetNode<Label>("%XpLabel").Text, "game XP bar label");
        Assert(
            !gameScreen.GetNode<TextureButton>("%MenuButton").Visible,
            "The gameplay header menu button should remain hidden.");
        Assert(
            !ProjectSettings.GetSetting("application/config/quit_on_go_back").AsBool(),
            "Android Back should use screen navigation instead of quitting automatically.");
        tree.Root.RemoveChild(gameScreen);
        gameScreen.Free();
    }

    private static void AssertLevel(long xp, int level, long current, long required)
    {
        LevelProgress progress = DynastyProgression.GetLevelProgress(xp);
        AssertEqual(level, progress.Level, $"level at {xp} XP");
        AssertEqual(current, progress.CurrentLevelXp, $"current XP at {xp} XP");
        AssertEqual(required, progress.RequiredLevelXp, $"required XP at {xp} XP");
    }

    private static void AdvanceToCurrentTurn(KingdomState state, int targetTurn)
    {
        while (state.CurrentTurn < targetTurn)
        {
            state.AdvanceTurn();
        }
    }

    private static void AddHeir(ContentCatalog catalog, KingdomState state)
    {
        Assert(catalog.TryGetDeck("heir", out DeckResource? heir) && heir is not null, "Missing heir deck.");
        state.AddDeck(heir!);
    }

    private static string CreateTemporaryDirectory()
    {
        string directory = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"medieval-progression-tests-{Guid.NewGuid():N}");
        System.IO.Directory.CreateDirectory(directory);
        return directory;
    }

    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            System.IO.Directory.Delete(directory, recursive: true);
        }
        catch
        {
            // A failed cleanup should not hide the test result that produced the directory.
        }
    }

    private static void AssertSequence(IReadOnlyList<int> actual, params int[] expected)
    {
        Assert(
            actual.SequenceEqual(expected),
            $"Expected [{string.Join(",", expected)}], got [{string.Join(",", actual)}].");
    }

    private static void AssertEqual<T>(T expected, T actual, string label)
        where T : notnull
    {
        Assert(EqualityComparer<T>.Default.Equals(expected, actual),
            $"Expected {label} to be {expected}, got {actual}.");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
