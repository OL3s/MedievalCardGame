using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using MedievalCardGame.Application;
using MedievalCardGame.Content;
using MedievalCardGame.Data;
using MedievalCardGame.Data.Conditions;
using MedievalCardGame.Data.Effects;
using MedievalCardGame.Data.Weights;
using MedievalCardGame.Diagnostics;
using MedievalCardGame.Domain;
using MedievalCardGame.Persistence;
using MedievalCardGame.Systems;
using MedievalCardGame.UI;

namespace MedievalCardGame.Cli;

public static class ProgressionTestRunner
{
    public static int Run(
        PackedScene? mainMenuScene,
        PackedScene? gameScreenScene,
        PackedScene? runEndScene)
    {
        GameLog.Configure(enabled: false, verbose: false);
        (string Name, Action Test)[] tests =
        [
            ("level curve", TestLevelCurve),
            ("progression CLI contract", TestCommandLineContract),
            ("dynasty lifecycle and scoring", TestDynastyLifecycle),
            ("deterministic dynasty heraldry", TestDynastyHeraldry),
            ("abandonment scoring and finalization", TestAbandonmentFinalization),
            ("heir-safe game over", TestHeirSafeGameOver),
            ("terminal content validation", TestTerminalContentValidation),
            ("unbounded faction values and overflow bands", TestUnboundedFactionValuesAndOverflowBands),
            ("resource bands and value changes", TestResourceBandsAndValueChanges),
            ("choice-driven event effects", TestChoiceDrivenEventEffects),
            ("availability requires faction bands", TestAvailabilityRequiresFactionBands),
            ("content manifest round trip", TestContentManifestRoundTrip),
            ("active save round trip", TestSaveRoundTrip),
            ("profile award idempotency", TestProfileAwardIdempotency),
            ("progression UI binding", () =>
                TestProgressionUi(mainMenuScene, gameScreenScene, runEndScene)),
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
        ContentCatalog catalog = LoadProductionCatalog();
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
        AssertEqual(1845L, summary.AwardedXp, "dynasty XP");
        AssertEqual(3, summary.RulerCount, "ruler count");
        foreach ((FactionId factionId, Godot.Vector2I faction) in initialFactions)
        {
            AssertEqual(faction, state.GetFaction(factionId), $"{factionId} persisted");
        }
    }

    private static void TestHeirSafeGameOver()
    {
        ContentCatalog catalog = LoadProductionCatalog();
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

    private static void TestDynastyHeraldry()
    {
        AssertEqual(DynastyHeraldry.Version1ShapeCount, Enum.GetValues<ShieldShape>().Length, "v1 shape count");
        AssertEqual(DynastyHeraldry.Version1PatternCount, Enum.GetValues<ShieldPattern>().Length, "v1 pattern count");
        AssertEqual(DynastyHeraldry.Version1ColorCount, Enum.GetValues<HeraldicColor>().Length, "v1 color count");
        AssertEqual(DynastyHeraldry.Version1ChargeCount, Enum.GetValues<HeraldicCharge>().Length, "v1 charge count");
        int expectedCombinations = DynastyHeraldry.Version1ShapeCount
            * DynastyHeraldry.Version1PatternCount
            * DynastyHeraldry.Version1ChargeCount
            * ((4 * 8) + (8 * 4));
        AssertEqual(expectedCombinations, DynastyHeraldry.CombinationCount, "heraldry combination count");
        AssertEqual(
            new DynastyShieldDesign(
                ShieldShape.Heater,
                ShieldPattern.Fess,
                HeraldicColor.PaleBlue,
                HeraldicCharge.Anchor,
                HeraldicColor.Navy),
            DynastyHeraldry.Generate("00000000-0000-0000-0000-000000000001"),
            "first frozen heraldry fixture");
        AssertEqual(
            new DynastyShieldDesign(
                ShieldShape.Swiss,
                ShieldPattern.Bend,
                HeraldicColor.Umber,
                HeraldicCharge.Star,
                HeraldicColor.PaleBlue),
            DynastyHeraldry.Generate("01234567-89ab-cdef-0123-456789abcdef"),
            "second frozen heraldry fixture");
        AssertEqual(
            DynastyHeraldry.Generate("01234567-89AB-CDEF-0123-456789ABCDEF"),
            DynastyHeraldry.Generate("{01234567-89ab-cdef-0123-456789abcdef}"),
            "canonical run ID heraldry");

        HashSet<DynastyShieldDesign> designs = new();
        HashSet<ShieldShape> shapes = new();
        HashSet<ShieldPattern> patterns = new();
        HashSet<HeraldicCharge> charges = new();
        for (int index = 0; index < 2_048; index++)
        {
            DynastyShieldDesign design = DynastyHeraldry.Generate(
                new Guid(index, 0, 0, new byte[8]).ToString("D"));
            Assert(DynastyHeraldry.HasReadableContrast(design), "Generated shield lacks contrast.");
            designs.Add(design);
            shapes.Add(design.Shape);
            patterns.Add(design.Pattern);
            charges.Add(design.Charge);
        }

        Assert(designs.Count >= 1_950, "Generated shield sample has excessive collisions.");
        AssertEqual(Enum.GetValues<ShieldShape>().Length, shapes.Count, "sampled shield shapes");
        AssertEqual(Enum.GetValues<ShieldPattern>().Length, patterns.Count, "sampled shield patterns");
        AssertEqual(Enum.GetValues<HeraldicCharge>().Length, charges.Count, "sampled shield charges");

        foreach (HeraldicColor fieldColor in Enum.GetValues<HeraldicColor>())
        {
            foreach (HeraldicColor chargeColor in Enum.GetValues<HeraldicColor>())
            {
                DynastyShieldDesign design = new(
                    ShieldShape.Heater,
                    ShieldPattern.Saltire,
                    fieldColor,
                    HeraldicCharge.Crown,
                    chargeColor);
                if (DynastyHeraldry.HasReadableContrast(design))
                {
                    Assert(
                        DynastyShield.CalculateMinimumContrast(design) >= 3.0,
                        $"Low-contrast heraldry pair: {fieldColor}/{chargeColor}");
                }
            }
        }
    }

    private static void TestAbandonmentFinalization()
    {
        ContentCatalog catalog = LoadProductionCatalog();
        GameSession emptySession = new(catalog.CreateInitialState(), randomSeed: 42);
        DynastyRunSummary emptySummary = emptySession.GetAbandonedRunSummary();
        AssertSequence(emptySummary.RulerLifespans, 0);
        AssertEqual(0L, emptySummary.AwardedXp, "empty abandonment XP");
        bool rejectedZeroGameOver = false;
        try
        {
            _ = new DynastyRunSummary(Guid.NewGuid().ToString("D"), new[] { 0 });
        }
        catch (ArgumentException)
        {
            rejectedZeroGameOver = true;
        }

        Assert(rejectedZeroGameOver, "A game-over summary accepted a zero-length reign.");

        KingdomState state = catalog.CreateInitialState();
        GameSession session = new(state, randomSeed: 42);
        AdvanceToCurrentTurn(state, 12);
        AddHeir(catalog, state);
        session.ApplySuccession(Array.Empty<string>(), null, null);
        state.AdvanceTurn();
        AdvanceToCurrentTurn(state, 20);

        DynastyRunSummary summary = session.GetAbandonedRunSummary();
        AssertSequence(summary.RulerLifespans, 12, 7);
        AssertEqual(19L, summary.TotalDecrees, "abandoned total decrees");
        AssertEqual(190L, summary.AwardedXp, "abandoned dynasty XP");
        AssertEqual(session.ProjectedDynastyXp, summary.AwardedXp, "projected abandonment XP");

        string directory = CreateTemporaryDirectory();
        try
        {
            string savePath = System.IO.Path.Combine(directory, "autosave.json");
            string profilePath = System.IO.Path.Combine(directory, "profile.json");
            SaveManager saveManager = new(savePath);
            ProfileManager profileManager = new(profilePath);
            Assert(saveManager.SaveBetweenTurns(session, out string saveError), saveError);

            RunFinalization finalization = RunFinalizer.Finalize(
                session,
                DynastyEndKind.Abandoned,
                PlayerProfile.Empty,
                profileManager,
                saveManager);
            Assert(finalization.Succeeded, finalization.Warning);
            Assert(finalization.NewlyAwarded, "Abandonment was not newly awarded.");
            AssertEqual(190L, finalization.UpdatedProfile.LifetimeXp, "abandoned lifetime XP");
            AssertEqual(
                DynastyEndKind.Abandoned,
                finalization.UpdatedProfile.CompletedDynasties[0].EndKind,
                "abandoned profile end kind");
            Assert(!System.IO.File.Exists(savePath), "Abandonment retained the autosave.");

            ProfileManager reloadedProfileManager = new(profilePath);
            Assert(
                reloadedProfileManager.TryLoad(out PlayerProfile reloadedProfile, out string loadError),
                loadError);
            AssertEqual(
                DynastyEndKind.Abandoned,
                reloadedProfile.CompletedDynasties[0].EndKind,
                "reloaded abandonment end kind");

            RunFinalization duplicate = RunFinalizer.Finalize(
                session,
                DynastyEndKind.Abandoned,
                finalization.UpdatedProfile,
                profileManager,
                saveManager);
            Assert(duplicate.Succeeded, duplicate.Warning);
            Assert(!duplicate.NewlyAwarded, "Duplicate abandonment awarded XP twice.");
            AssertEqual(190L, duplicate.UpdatedProfile.LifetimeXp, "duplicate abandonment XP");

            string retainedSavePath = System.IO.Path.Combine(directory, "retained-autosave.json");
            SaveManager retainedSaveManager = new(retainedSavePath);
            Assert(retainedSaveManager.SaveBetweenTurns(session, out saveError), saveError);
            ProfileManager failingProfileManager = new(directory);
            RunFinalization failed = RunFinalizer.Finalize(
                session,
                DynastyEndKind.Abandoned,
                finalization.UpdatedProfile,
                failingProfileManager,
                retainedSaveManager);
            Assert(!failed.AwardPersisted, "A failing profile write reported a persisted award.");
            Assert(System.IO.File.Exists(retainedSavePath), "Failed progression deleted the autosave.");
        }
        finally
        {
            TryDeleteDirectory(directory);
        }
    }

    private static void TestSaveRoundTrip()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            string savePath = System.IO.Path.Combine(directory, "autosave.json");
            ContentCatalog catalog = LoadProductionCatalog();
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

            DynastyShieldDesign persistedShield = new(
                ShieldShape.Banner,
                ShieldPattern.Saltire,
                HeraldicColor.Ivory,
                HeraldicCharge.Ship,
                HeraldicColor.Navy);
            GameSession persistedSession = GameSession.Restore(
                state,
                session.Generation,
                session.RandomSeed,
                session.RandomState,
                session.RunId,
                persistedShield,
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
            Assert(
                manager.TryGetContinueRunInfo(
                    catalog,
                    out ContinueRunInfo? continueRunInfo,
                    out string continueError),
                continueError);
            Assert(continueRunInfo is not null, "Validated Continue metadata was null.");
            AssertEqual(persistedSession.RunId, continueRunInfo!.RunId, "Continue run ID");
            AssertEqual(persistedSession.State.CurrentTurn, continueRunInfo.CurrentTurn, "Continue turn");
            AssertEqual(persistedSession.Generation, continueRunInfo.Generation, "Continue reign");
            AssertEqual(persistedSession.ShieldDesign, continueRunInfo.ShieldDesign, "Continue shield");
            Assert(manager.TryLoad(catalog, out GameSession? restored, out string loadError), loadError);
            Assert(restored is not null, "The restored session was null.");
            AssertEqual(persistedSession.RunId, restored!.RunId, "run ID");
            AssertEqual(persistedSession.Generation, restored.Generation, "restored reign");
            AssertSequence(restored.GetCompletedReignLifespansSnapshot(), 12);
            AssertEqual(persistedSession.ProjectedDynastyXp, restored.ProjectedDynastyXp, "restored XP");
            AssertEqual(persistedSession.ShieldDesign, restored.ShieldDesign, "restored shield");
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
            invalid.Version = 5;
            invalid.Shield = null;
            System.IO.File.WriteAllText(savePath, JsonSerializer.Serialize(invalid));
            Assert(manager.TryLoad(catalog, out GameSession? migrated, out string migrationError), migrationError);
            AssertEqual(
                DynastyHeraldry.Generate(persistedSession.RunId),
                migrated!.ShieldDesign,
                "version-5 shield migration");

            invalid.Version = 4;
            System.IO.File.WriteAllText(savePath, JsonSerializer.Serialize(invalid));
            Assert(
                !manager.HasValidSave(catalog, out _),
                "The save manager accepted the signed-Loyalty save version.");

            invalid.Version = SaveManager.CurrentVersion;
            invalid.Shield = null;
            System.IO.File.WriteAllText(savePath, JsonSerializer.Serialize(invalid));
            Assert(
                !manager.HasValidSave(catalog, out _),
                "The current save version accepted missing dynasty heraldry.");

            invalid.Shield = new DynastyShieldDto
            {
                Shape = (int)persistedSession.ShieldDesign.Shape,
                Pattern = (int)persistedSession.ShieldDesign.Pattern,
                FieldColor = (int)persistedSession.ShieldDesign.FieldColor,
                Charge = (int)persistedSession.ShieldDesign.Charge,
                ChargeColor = (int)persistedSession.ShieldDesign.ChargeColor,
            };
            string validCurrentJson = JsonSerializer.Serialize(invalid);
            JsonObject partialShieldSave = JsonNode.Parse(validCurrentJson)!.AsObject();
            partialShieldSave["Shield"]!.AsObject().Remove("Shape");
            System.IO.File.WriteAllText(savePath, partialShieldSave.ToJsonString());
            Assert(
                !manager.HasValidSave(catalog, out _),
                "The current save version accepted a partial dynasty shield.");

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
        AssertInvalidResourceBandRejected();
        AssertInvalidResourceBandWeightRejected();
        AssertInvalidValueChangeRejected();
        AssertExcessChoiceConditionsRejected();
    }

    private static void TestResourceBandsAndValueChanges()
    {
        AssertEqual(ResourceBand.Depleted, ResourceBands.GetBand(int.MinValue), "minimum resource band");
        AssertEqual(ResourceBand.Depleted, ResourceBands.GetBand(19), "Depleted upper boundary");
        AssertEqual(ResourceBand.Scarce, ResourceBands.GetBand(20), "Scarce lower boundary");
        AssertEqual(ResourceBand.Scarce, ResourceBands.GetBand(39), "Scarce upper boundary");
        AssertEqual(ResourceBand.Steady, ResourceBands.GetBand(40), "Steady lower boundary");
        AssertEqual(ResourceBand.Steady, ResourceBands.GetBand(59), "Steady upper boundary");
        AssertEqual(ResourceBand.Abundant, ResourceBands.GetBand(60), "Abundant lower boundary");
        AssertEqual(ResourceBand.Abundant, ResourceBands.GetBand(79), "Abundant upper boundary");
        AssertEqual(ResourceBand.Overflowing, ResourceBands.GetBand(80), "Overflowing lower boundary");
        AssertEqual(ResourceBand.Overflowing, ResourceBands.GetBand(int.MaxValue), "maximum resource band");

        AssertEqual(-5, ValueChanges.GetDelta(ValueChange.MinorLoss), "minor loss");
        AssertEqual(-10, ValueChanges.GetDelta(ValueChange.ModerateLoss), "moderate loss");
        AssertEqual(-20, ValueChanges.GetDelta(ValueChange.MajorLoss), "major loss");
        AssertEqual(5, ValueChanges.GetDelta(ValueChange.MinorGain), "minor gain");
        AssertEqual(10, ValueChanges.GetDelta(ValueChange.ModerateGain), "moderate gain");
        AssertEqual(20, ValueChanges.GetDelta(ValueChange.MajorGain), "major gain");
        AssertEqual(50, FactionPowerScaling.GetPercentage(FactionPowerBand.Frail), "Frail multiplier");
        AssertEqual(75, FactionPowerScaling.GetPercentage(FactionPowerBand.Weak), "Weak multiplier");
        AssertEqual(100, FactionPowerScaling.GetPercentage(FactionPowerBand.Established), "Established multiplier");
        AssertEqual(150, FactionPowerScaling.GetPercentage(FactionPowerBand.Strong), "Strong multiplier");
        AssertEqual(200, FactionPowerScaling.GetPercentage(FactionPowerBand.Dominant), "Dominant multiplier");
        AssertEqual(3, FactionPowerScaling.ResolveDelta(ValueChange.MinorGain, FactionPowerBand.Frail), "rounded Frail minor gain");
        AssertEqual(8, FactionPowerScaling.ResolveDelta(ValueChange.ModerateGain, FactionPowerBand.Weak), "rounded Weak moderate gain");
        AssertEqual(-40, FactionPowerScaling.ResolveDelta(ValueChange.MajorLoss, FactionPowerBand.Dominant), "Dominant major loss");

        KingdomState state = new();
        state.SetResource(KingdomResourceId.Gold, 20);
        ResourceCondition scarceGold = new()
        {
            ResourceId = KingdomResourceId.Gold,
            Comparison = ComparisonOperator.GreaterThanOrEqual,
            BandValue = ResourceBand.Scarce,
        };
        Assert(scarceGold.IsMet(state), "Scarce Gold did not satisfy the visible-band requirement.");
        state.SetResource(KingdomResourceId.Gold, 19);
        Assert(!scarceGold.IsMet(state), "Depleted Gold satisfied a Scarce requirement.");
        ResourceWeightModifier depletedPressure = new()
        {
            ResourceId = KingdomResourceId.Gold,
            Comparison = ComparisonOperator.Equal,
            BandValue = ResourceBand.Depleted,
            WeightChange = 25.0f,
        };
        AssertEqual(
            25.0f,
            depletedPressure.GetAdjustment(state, new RandomNumberGenerator()),
            "resource-band weight modifier");
        ConditionalWeightModifier combinedPressure = new() { WeightChange = 100.0f };
        combinedPressure.Conditions.Add(new ResourceCondition
        {
            ResourceId = KingdomResourceId.Gold,
            Comparison = ComparisonOperator.Equal,
            BandValue = ResourceBand.Depleted,
        });
        combinedPressure.Conditions.Add(new DeckCondition
        {
            DeckId = "bankruptcy",
            MustBeActive = false,
        });
        AssertEqual(
            100.0f,
            combinedPressure.GetAdjustment(state, new RandomNumberGenerator()),
            "AND-gated weight modifier");
        state.AddDeck(new DeckResource { Id = "bankruptcy" });
        AssertEqual(
            0.0f,
            combinedPressure.GetAdjustment(state, new RandomNumberGenerator()),
            "AND-gated inactive-deck weight modifier");
        state.RemoveDeck("bankruptcy");

        GameSession session = new(state, randomSeed: 42);
        new ResourceEffect
        {
            ResourceId = KingdomResourceId.Gold,
            Change = ValueChange.MajorLoss,
        }.Apply(session);
        AssertEqual(-1, state.GetResource(KingdomResourceId.Gold), "tagged resource effect");
        new FactionEffect
        {
            FactionId = FactionId.Peasantry,
            Property = FactionProperty.Loyalty,
            Change = ValueChange.ModerateGain,
        }.Apply(session);
        AssertEqual(60, state.GetFactionValue(FactionId.Peasantry, FactionProperty.Loyalty), "tagged faction effect");

        state.SetFactionValue(FactionId.Peasantry, FactionProperty.Power, 59);
        EffectAbstract[] orderedEffects =
        {
            new FactionEffect
            {
                FactionId = FactionId.Peasantry,
                Property = FactionProperty.Power,
                Change = ValueChange.ModerateGain,
            },
            new FactionPowerScaledResourceEffect
            {
                ResourceId = KingdomResourceId.Food,
                ScalingFactionId = FactionId.Peasantry,
                BaseChange = ValueChange.ModerateGain,
            },
        };
        EffectProjection projection = new(state);
        projection.Apply(orderedEffects);
        AssertEqual(69, projection.Factions[(FactionId.Peasantry, FactionProperty.Power)], "projected ordered Power");
        AssertEqual(65, projection.Resources[KingdomResourceId.Food], "projected Strong-scaled Food");
        foreach (EffectAbstract effect in orderedEffects)
        {
            effect.Apply(session);
        }

        AssertEqual(69, state.GetFactionValue(FactionId.Peasantry, FactionProperty.Power), "resolved ordered Power");
        AssertEqual(65, state.GetResource(KingdomResourceId.Food), "resolved Strong-scaled Food");

        DeckResource revoltDeck = new() { Id = "peasant-revolt", BaseWeight = 2.0f };
        foreach (FactionPowerBand band in new[]
                 {
                     FactionPowerBand.Weak,
                     FactionPowerBand.Established,
                     FactionPowerBand.Strong,
                     FactionPowerBand.Dominant,
                 })
        {
            revoltDeck.WeightModifiers.Add(new FactionWeightModifier
            {
                FactionId = FactionId.Peasantry,
                Metric = FactionMetric.PowerBand,
                Comparison = ComparisonOperator.GreaterThanOrEqual,
                PowerBandValue = band,
                WeightChange = 2.0f,
            });
        }

        EventSelector selector = new(new RandomNumberGenerator(), new EventResolver());
        foreach ((int power, float expectedWeight) in new[]
                 {
                     (19, 2.0f),
                     (20, 4.0f),
                     (40, 6.0f),
                     (60, 8.0f),
                     (80, 10.0f),
                 })
        {
            state.SetFactionValue(FactionId.Peasantry, FactionProperty.Power, power);
            AssertEqual(expectedWeight, selector.CalculateDeckWeight(revoltDeck, state), $"revolt weight at {power} Power");
        }
    }

    private static void AssertInvalidResourceBandRejected()
    {
        DeckResource deck = CreateValidationDeck("invalid-resource-band", out SingleEvent eventResource);
        eventResource.Conditions.Add(new ResourceCondition
        {
            ResourceId = KingdomResourceId.Food,
            BandValue = (ResourceBand)5,
        });
        AssertCatalogRejected(deck, "The catalog accepted an invalid resource-band tag.");
    }

    private static void AssertExcessChoiceConditionsRejected()
    {
        DeckResource deck = CreateValidationDeck("excess-choice-conditions", out SingleEvent eventResource);
        for (int index = 0; index <= ContentCatalog.MaximumChoiceConditions; index++)
        {
            eventResource.Choices[0].Conditions.Add(new ResourceCondition
            {
                ResourceId = KingdomResourceId.Food,
                Comparison = ComparisonOperator.GreaterThanOrEqual,
                BandValue = ResourceBand.Scarce,
            });
        }

        AssertCatalogRejected(deck, "The catalog accepted more choice conditions than the panel can present.");
    }

    private static void AssertInvalidValueChangeRejected()
    {
        DeckResource deck = CreateValidationDeck("invalid-value-change", out SingleEvent eventResource);
        eventResource.Choices[0].Effects.Add(new ResourceEffect
        {
            ResourceId = KingdomResourceId.Food,
            Change = ValueChange.Unspecified,
        });
        AssertCatalogRejected(deck, "The catalog accepted an unspecified value-change tag.");
    }

    private static void AssertInvalidResourceBandWeightRejected()
    {
        DeckResource deck = CreateValidationDeck("invalid-resource-weight-band", out SingleEvent eventResource);
        eventResource.WeightModifiers.Add(new ResourceWeightModifier
        {
            ResourceId = KingdomResourceId.Food,
            BandValue = (ResourceBand)(-1),
            WeightChange = 10.0f,
        });
        AssertCatalogRejected(deck, "The catalog accepted an invalid resource-band weight tag.");
    }

    private static DeckResource CreateValidationDeck(string eventId, out SingleEvent eventResource)
    {
        DeckResource deck = new() { Id = "default", DisplayName = "Default" };
        eventResource = new SingleEvent
        {
            Id = eventId,
            Title = "Invalid Content",
            Description = "This content must be rejected.",
        };
        eventResource.Choices.Add(new EventChoice
        {
            PreviewText = "Continue",
            ResultText = "Continued.",
        });
        deck.Events.Add(eventResource);
        return deck;
    }

    private static void AssertCatalogRejected(DeckResource deck, string message)
    {
        bool threw = false;
        try
        {
            _ = new ContentCatalog(new[] { deck }, deck.Events, new[] { "default" });
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }

        Assert(threw, message);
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
            _ = new ContentCatalog(new[] { deck }, deck.Events, new[] { "default" });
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
            _ = new ContentCatalog(new[] { deck }, deck.Events, new[] { "default" });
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
            _ = new ContentCatalog(new[] { deck }, deck.Events, new[] { "default" });
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }

        Assert(threw, "The catalog accepted a game-over choice without an inactive-heir condition.");
    }

    private static void TestChoiceDrivenEventEffects()
    {
        ContentCatalog catalog = LoadProductionCatalog();
        Assert(
            catalog.TryGetEvent("market-town-founded", out EventAbstract? marketTown),
            "Missing market-town-founded event.");
        KingdomState state = catalog.CreateInitialState();
        int initialGold = state.GetResource(KingdomResourceId.Gold);
        state.QueueFollowUp(marketTown!);
        GameSession session = new(state, randomSeed: 42);

        Assert(session.DrawNextEvent(), "The queued market-town event was not drawn.");
        Assert(
            ReferenceEquals(marketTown, session.CurrentEvent),
            "The queued market-town event was not presented.");
        Assert(session.CurrentEventSourceDeck is null, "A queued event reported a source deck.");
        AssertEqual(initialGold, state.GetResource(KingdomResourceId.Gold), "Gold after event draw");
        AssertEqual(1, session.ActiveChoices.Count, "market-town active choice count");

        Assert(session.ResolveChoice(0) is not null, "The market-town choice did not resolve.");
        Assert(session.CurrentEventSourceDeck is null, "Resolved event source provenance was not cleared.");
        AssertEqual(initialGold + 5, state.GetResource(KingdomResourceId.Gold), "Gold after market-town choice");

        SingleEvent sharedEvent = new()
        {
            Id = "shared-source-event",
            Title = "Shared Source Event",
            Description = "One event appears in two decks.",
        };
        sharedEvent.Choices.Add(new EventChoice
        {
            PreviewText = "Proceed",
            ResultText = "The source deck remains known.",
        });
        DeckResource excludedDeck = new() { Id = "excluded-source", BaseWeight = 0.0f };
        excludedDeck.Events.Add(sharedEvent);
        DeckResource selectedDeck = new() { Id = "selected-source", BaseWeight = 1.0f };
        selectedDeck.Events.Add(sharedEvent);
        KingdomState sourceState = new();
        sourceState.AddDeck(excludedDeck);
        sourceState.AddDeck(selectedDeck);
        GameSession sourceSession = new(sourceState, randomSeed: 42);
        Assert(sourceSession.DrawNextEvent(), "The shared source event was not drawn.");
        Assert(
            ReferenceEquals(sharedEvent, sourceSession.CurrentEvent)
            && ReferenceEquals(selectedDeck, sourceSession.CurrentEventSourceDeck),
            "A normal draw did not retain the deck actually selected.");
    }

    private static void TestContentManifestRoundTrip()
    {
        ContentCatalog production = LoadProductionCatalog();
        AssertEqual(13, production.Decks.Count, "production deck count");
        AssertEqual(2000, production.Events.Count, "production event count");
        Assert(
            production.Events.Values.All(eventResource =>
                eventResource.ResourcePath.StartsWith("res://content/events/", StringComparison.Ordinal)),
            "A production event is not a standalone content resource.");
        EventAbstract[] generatedEvents = production.Events.Values.Where(eventResource =>
            eventResource.ResourcePath.StartsWith(
                "res://content/events/expanded/",
                StringComparison.Ordinal)).ToArray();
        AssertEqual(1864, generatedEvents.Length, "generated expansion event count");
        Assert(
            generatedEvents.All(eventResource =>
                eventResource.Description.StartsWith("[img=", StringComparison.Ordinal)
                && eventResource.Description.Contains("\n[b]", StringComparison.Ordinal)
                && eventResource.Description.Contains("[/b]\n", StringComparison.Ordinal)),
            "A generated event does not use the icon, bold event, and supporting-text description structure.");
        Assert(
            production.Events.Values.All(eventResource =>
                !string.IsNullOrWhiteSpace(eventResource.Title)
                && !string.IsNullOrWhiteSpace(eventResource.Description)
                && eventResource.Choices.All(choice =>
                    !string.IsNullOrWhiteSpace(choice.PreviewText)
                    && !string.IsNullOrWhiteSpace(choice.ResultText))),
            "Production content contains missing player-facing text.");
        Assert(
            production.Events.Keys.All(id =>
                id.Length > 0
                && id[0] != '-'
                && id[^1] != '-'
                && id.All(character =>
                    character is >= 'a' and <= 'z'
                    || character is >= '0' and <= '9'
                    || character == '-')),
            "Production content contains a non-kebab-case stable event ID.");
        AssertEqual(
            generatedEvents.Length,
            generatedEvents.Select(eventResource => eventResource.Title).Distinct(StringComparer.Ordinal).Count(),
            "unique generated event title count");

        EventResolver resolver = new();
        Dictionary<string, int> expandedDeckCounts = new(StringComparer.Ordinal)
        {
            ["default"] = 600,
            ["peace"] = 300,
            ["war"] = 300,
            ["single"] = 160,
            ["married"] = 170,
            ["heir"] = 120,
            ["starvation"] = 100,
            ["plague"] = 108,
            ["bankruptcy"] = 100,
        };
        foreach ((string deckId, int expectedCount) in expandedDeckCounts)
        {
            Assert(production.TryGetDeck(deckId, out DeckResource? deck), $"Missing expanded deck {deckId}.");
            AssertEqual(expectedCount, deck!.Events.Count, $"{deckId} direct event count");
            Assert(
                deck.Events.All(eventResource => resolver.GetActiveChoices(
                    eventResource,
                    CreateStateWithDeck(production, deck)).Count > 0),
                $"Expanded deck {deckId} contains an event without a choice in its baseline state.");
        }

        Dictionary<string, string> revoltResolutions = new(StringComparer.Ordinal)
        {
            ["military-coup"] = "coup-the-final-settlement",
            ["noble-rebellion"] = "settlement-of-the-rebellion",
            ["church-interdict"] = "interdict-concordat",
            ["peasant-revolt"] = "revolt-final-settlement",
        };
        Dictionary<string, FactionId> revoltFactions = new(StringComparer.Ordinal)
        {
            ["military-coup"] = FactionId.Military,
            ["noble-rebellion"] = FactionId.Nobility,
            ["church-interdict"] = FactionId.Church,
            ["peasant-revolt"] = FactionId.Peasantry,
        };
        EventSelector selector = new(new RandomNumberGenerator(), resolver);
        foreach ((string revoltDeckId, string resolutionId) in revoltResolutions)
        {
            Assert(
                production.TryGetDeck(revoltDeckId, out DeckResource? revoltDeck),
                $"Missing revolt deck {revoltDeckId}.");
            AssertEqual(10, revoltDeck!.Events.Count, $"{revoltDeckId} direct event count");
            Assert(
                production.TryGetEvent(resolutionId, out EventAbstract? resolution)
                && revoltDeck.Events.Contains(resolution!),
                $"Revolt deck {revoltDeckId} is missing its exact authored resolution.");
            Assert(
                resolution!.Choices.All(choice => choice.Effects.OfType<DeckEffect>().Any(effect =>
                    effect.Operation == DeckOperation.Remove
                    && effect.ReplacedOrRemovedDeckId == revoltDeckId)),
                $"A {resolutionId} choice does not remove {revoltDeckId}.");

            foreach ((int power, float expectedWeight) in new[]
                     {
                         (10, 2.0f),
                         (30, 4.0f),
                         (50, 6.0f),
                         (70, 8.0f),
                         (90, 10.0f),
                     })
            {
                KingdomState revoltState = production.CreateInitialState();
                revoltState.AddDeck(revoltDeck);
                revoltState.SetFactionValue(revoltFactions[revoltDeckId], FactionProperty.Power, power);
                AssertEqual(
                    expectedWeight,
                    selector.CalculateDeckWeight(revoltDeck, revoltState),
                    $"{revoltDeckId} weight at {power} Power");
                List<EventAbstract> eligible = revoltDeck.Events
                    .Where(eventResource => ConditionEvaluator.AllMet(eventResource.Conditions, revoltState))
                    .ToList();
                Assert(eligible.Count >= 3, $"{revoltDeckId} has inadequate coverage at {power} Power.");
                Assert(
                    eligible.All(eventResource => resolver.GetActiveChoices(eventResource, revoltState).Count > 0),
                    $"{revoltDeckId} contains an eligible event without a fallback at {power} Power.");
            }
        }

        Dictionary<string, string> revoltOnsets = new(StringComparer.Ordinal)
        {
            ["military-coup-begins"] = "military-coup",
            ["noble-rebellion-begins"] = "noble-rebellion",
            ["church-interdict-begins"] = "church-interdict",
            ["peasant-revolt-begins"] = "peasant-revolt",
        };
        Assert(production.TryGetDeck("default", out DeckResource? defaultDeck), "Missing default deck.");
        AssertDefaultChoiceShape(defaultDeck!);
        foreach ((string onsetId, string revoltDeckId) in revoltOnsets)
        {
            Assert(
                production.TryGetEvent(onsetId, out EventAbstract? onset)
                && defaultDeck!.Events.Contains(onset!),
                $"Missing default-deck revolt onset {onsetId}.");
            Assert(
                onset!.Choices.All(choice => choice.Effects.OfType<DeckEffect>().Any(effect =>
                    effect.Operation == DeckOperation.Add
                    && effect.DeckId == revoltDeckId)),
                $"An {onsetId} choice does not start {revoltDeckId}.");
            KingdomState onsetState = production.CreateInitialState();
            onsetState.SetFactionValue(
                revoltFactions[revoltDeckId],
                FactionProperty.Loyalty,
                0);
            Assert(
                ConditionEvaluator.AllMet(onset.Conditions, onsetState),
                $"Revolt onset {onsetId} is unavailable for its Hostile faction.");
        }

        Assert(production.TryGetDeck("plague", out DeckResource? plagueDeck), "Missing plague deck.");
        Assert(
            production.TryGetEvent("sickness-at-saltmarsh-quay", out EventAbstract? plagueOnset)
            && defaultDeck!.Events.Contains(plagueOnset!),
            "Missing default-deck plague onset.");
        Assert(
            plagueOnset!.Choices.All(choice => choice.Effects.OfType<DeckEffect>().Any(effect =>
                effect.Operation == DeckOperation.Add
                && effect.DeckId == "plague")),
            "A plague-onset choice does not activate plague.");
        KingdomState plagueInactiveState = production.CreateInitialState();
        Assert(
            ConditionEvaluator.AllMet(plagueOnset.Conditions, plagueInactiveState),
            "The plague onset is unavailable before plague begins.");
        plagueInactiveState.AddDeck(plagueDeck!);
        Assert(
            !ConditionEvaluator.AllMet(plagueOnset.Conditions, plagueInactiveState),
            "The plague onset remains available while plague is active.");

        EventAbstract[] plagueRecoveries = plagueDeck!.Events.Where(eventResource =>
            eventResource.Choices.All(choice => choice.Effects.OfType<DeckEffect>().Any(effect =>
                effect.Operation == DeckOperation.Remove
                && effect.ReplacedOrRemovedDeckId == "plague"))).ToArray();
        AssertEqual(6, plagueRecoveries.Length, "plague recovery event count");

        Assert(production.TryGetDeck("bankruptcy", out DeckResource? bankruptcyDeck), "Missing bankruptcy deck.");
        Assert(
            production.TryGetEvent("the-empty-royal-vault", out EventAbstract? bankruptcyOnset)
            && defaultDeck!.Events.Contains(bankruptcyOnset!),
            "Missing default-deck bankruptcy onset.");
        Assert(
            bankruptcyOnset!.Choices.All(choice => choice.Effects.OfType<DeckEffect>().Any(effect =>
                effect.Operation == DeckOperation.Add
                && effect.DeckId == "bankruptcy")),
            "A bankruptcy-onset choice does not activate bankruptcy.");
        KingdomState solventState = production.CreateInitialState();
        Assert(
            !ConditionEvaluator.AllMet(bankruptcyOnset.Conditions, solventState),
            "The bankruptcy onset is available while Gold is Steady.");
        solventState.SetResource(KingdomResourceId.Gold, 10);
        Assert(
            ConditionEvaluator.AllMet(bankruptcyOnset.Conditions, solventState),
            "The bankruptcy onset is unavailable while Gold is Scarce and bankruptcy is inactive.");
        solventState.AddDeck(bankruptcyDeck!);
        Assert(
            !ConditionEvaluator.AllMet(bankruptcyOnset.Conditions, solventState),
            "The bankruptcy onset remains available while bankruptcy is active.");

        EventAbstract[] bankruptcyRecoveries = bankruptcyDeck!.Events.Where(eventResource =>
            eventResource.Choices.All(choice => choice.Effects.OfType<DeckEffect>().Any(effect =>
                effect.Operation == DeckOperation.Remove
                && effect.ReplacedOrRemovedDeckId == "bankruptcy"))).ToArray();
        AssertEqual(6, bankruptcyRecoveries.Length, "bankruptcy recovery event count");

        Assert(
            production.TryGetEvent("fever-in-the-royal-chamber", out EventAbstract? plagueDeath),
            "Missing plague terminal event.");
        KingdomState successionState = production.CreateInitialState();
        successionState.AddDeck(plagueDeck);
        successionState.AddDeck(bankruptcyDeck);
        Assert(production.TryGetDeck("heir", out DeckResource? heirDeck), "Missing heir deck.");
        successionState.AddDeck(heirDeck!);
        successionState.QueueFollowUp(plagueDeath!);
        GameSession plagueSession = new(successionState, randomSeed: 42);
        Assert(plagueSession.DrawNextEvent(), "The queued plague terminal event was not drawn.");
        AssertEqual(1, plagueSession.ActiveChoices.Count, "heir-active plague terminal choice count");
        Assert(
            plagueSession.ActiveChoices[0].Effects.Any(effect => effect is SuccessionEffect),
            "The heir-active plague terminal branch is not succession.");
        Assert(plagueSession.ResolveChoice(0) is not null, "Plague succession did not resolve.");
        Assert(successionState.IsDeckActive("plague"), "Plague did not survive succession.");
        Assert(successionState.IsDeckActive("bankruptcy"), "Bankruptcy did not survive succession.");
        Assert(!successionState.IsDeckActive("heir"), "Succession did not consume the heir deck.");

        AssertCrisisLifecycleProbabilities(production, selector, resolver);

        Assert(production.TryGetEvent("marriage-proposal", out EventAbstract? marriage), "Missing marriage event.");
        Assert(production.TryGetEvent("wedding-feast", out EventAbstract? wedding), "Missing wedding follow-up.");
        Assert(
            ReferenceEquals(marriage!.Choices[0].NextEvent, wedding),
            "NextEventId did not bind to the canonical follow-up.");
        DeckEffect marriageTransition = marriage.Choices[0].Effects.OfType<DeckEffect>().Single();
        Assert(production.TryGetDeck("married", out DeckResource? married), "Missing married deck.");
        Assert(
            ReferenceEquals(marriageTransition.Deck, married),
            "DeckEffect.DeckId did not bind to the canonical deck.");

        DeckResource omittedEventDeck = CreateValidationDeck("omitted-event", out _);
        AssertCatalogRejected(
            omittedEventDeck,
            Array.Empty<EventAbstract>(),
            "The catalog accepted a deck event omitted from the manifest event registry.");

        DeckResource invalidModifierDeck = CreateValidationDeck("invalid-deck-modifier", out _);
        invalidModifierDeck.WeightModifiers.Add(new DeckWeightModifier
        {
            DeckId = "missing-deck",
            MustBeActive = true,
            WeightChange = 1.0f,
        });
        AssertCatalogRejected(
            invalidModifierDeck,
            invalidModifierDeck.Events,
            "The catalog accepted a deck weight modifier with an unknown deck ID.");

        string resourcePath = $"user://content-manifest-{Guid.NewGuid():N}.tres";
        string absolutePath = ProjectSettings.GlobalizePath(resourcePath);
        try
        {
            DeckResource deck = new()
            {
                Id = "default",
                DisplayName = "Default",
                BaseWeight = 1.0f,
            };
            SingleEvent eventResource = new()
            {
                Id = "manifest-event",
                Title = "Manifest Event",
                Description = "A serialized event is ready for review.",
            };
            EventChoice choice = new()
            {
                PreviewText = "Continue",
                ResultText = "The manifest remains intact.",
            };
            choice.Effects.Add(new ResourceEffect
            {
                ResourceId = KingdomResourceId.Gold,
                Change = ValueChange.MinorGain,
            });
            eventResource.Choices.Add(choice);
            deck.Events.Add(eventResource);

            ContentManifest manifest = new()
            {
                InitialDeckIds = new[] { "default" },
            };
            manifest.Decks.Add(deck);
            manifest.Events.Add(eventResource);
            AssertEqual(Error.Ok, ResourceSaver.Save(manifest, resourcePath), "manifest save");
            Assert(
                ContentCatalogLoader.TryLoad(resourcePath, out ContentCatalog? catalog, out string error),
                error);
            Assert(catalog is not null, "The loaded content catalog was null.");
            Assert(catalog!.TryGetDeck("default", out _), "The loaded manifest omitted its deck.");
            Assert(catalog.TryGetEvent("manifest-event", out _), "The loaded manifest omitted its event.");
            Assert(
                !ContentCatalogLoader.TryLoad(resourcePath + ".missing", out _, out _),
                "The loader accepted a missing manifest path.");
        }
        finally
        {
            if (System.IO.File.Exists(absolutePath))
            {
                System.IO.File.Delete(absolutePath);
            }
        }
    }

    private static void AssertDefaultChoiceShape(DeckResource defaultDeck)
    {
        foreach (EventAbstract eventResource in defaultDeck.Events)
        {
            int unconditionalCount = eventResource.Choices.Count(choice => choice.Conditions.Count == 0);
            Assert(
                unconditionalCount is 1 or 2,
                $"Default event {eventResource.Id} has {unconditionalCount} unconditional choices.");
            foreach (EventChoice choice in eventResource.Choices.Where(choice => choice.Conditions.Count > 0))
            {
                Assert(
                    choice.Conditions.Any(condition => condition is ResourceCondition
                        || condition is FactionCondition faction
                        && faction.Metric is FactionMetric.PowerBand or FactionMetric.LoyaltyBand),
                    $"Default event {eventResource.Id} has a conditional choice without a resource, Power, or Loyalty gate.");
            }
        }
    }

    private static void AssertCrisisLifecycleProbabilities(
        ContentCatalog catalog,
        EventSelector selector,
        EventResolver resolver)
    {
        Assert(catalog.TryGetDeck("default", out DeckResource? defaultDeck), "Missing default deck.");
        Assert(catalog.TryGetDeck("starvation", out DeckResource? starvationDeck), "Missing starvation deck.");
        Assert(catalog.TryGetDeck("bankruptcy", out DeckResource? bankruptcyDeck), "Missing bankruptcy deck.");
        Assert(catalog.TryGetEvent("starvation-begins", out EventAbstract? starvationOnset), "Missing starvation onset.");
        Assert(catalog.TryGetEvent("empty-markets", out EventAbstract? starvationRecovery), "Missing starvation recovery.");
        Assert(catalog.TryGetEvent("the-empty-royal-vault", out EventAbstract? bankruptcyOnset), "Missing bankruptcy onset.");
        Assert(catalog.TryGetEvent("sickness-at-saltmarsh-quay", out EventAbstract? plagueOnset), "Missing plague onset.");

        KingdomState starvationOnsetState = catalog.CreateInitialState();
        starvationOnsetState.SetResource(KingdomResourceId.Food, 19);
        Assert(
            CalculateDrawProbability(
                starvationOnsetState,
                defaultDeck!,
                eventResource => ReferenceEquals(eventResource, starvationOnset),
                selector,
                resolver) > 0.99,
            "Starvation onset is not more than 99% likely at Depleted Food.");
        starvationOnsetState.SetResource(KingdomResourceId.Food, 20);
        Assert(
            !ConditionEvaluator.AllMet(starvationOnset!.Conditions, starvationOnsetState),
            "Starvation onset remains eligible above Depleted Food.");
        AssertEqual(-1, starvationOnset.MaximumAppearances, "starvation onset appearance cap");
        AssertEqual(0, starvationOnset.Cooldown, "starvation onset cooldown");

        KingdomState starvationRecoveryState = catalog.CreateInitialState();
        starvationRecoveryState.AddDeck(starvationDeck!);
        starvationRecoveryState.SetResource(KingdomResourceId.Food, 39);
        Assert(
            !ConditionEvaluator.AllMet(starvationRecovery!.Conditions, starvationRecoveryState),
            "Starvation recovery is eligible below Steady Food.");
        starvationRecoveryState.SetResource(KingdomResourceId.Food, 40);
        Assert(
            CalculateDrawProbability(
                starvationRecoveryState,
                starvationDeck!,
                eventResource => ReferenceEquals(eventResource, starvationRecovery),
                selector,
                resolver) > 0.99,
            "Starvation recovery is not more than 99% likely at Steady Food.");
        Assert(
            starvationRecovery!.Choices.All(choice => choice.Effects.OfType<DeckEffect>().Any(effect =>
                effect.Operation == DeckOperation.Remove
                && effect.ReplacedOrRemovedDeckId == "starvation")),
            "A starvation recovery choice does not remove starvation.");

        KingdomState bankruptcyOnsetState = catalog.CreateInitialState();
        bankruptcyOnsetState.SetResource(KingdomResourceId.Gold, 19);
        Assert(
            CalculateDrawProbability(
                bankruptcyOnsetState,
                defaultDeck!,
                eventResource => ReferenceEquals(eventResource, bankruptcyOnset),
                selector,
                resolver) > 0.99,
            "Bankruptcy onset is not more than 99% likely at Depleted Gold.");
        bankruptcyOnsetState.SetResource(KingdomResourceId.Gold, 20);
        Assert(
            !ConditionEvaluator.AllMet(bankruptcyOnset!.Conditions, bankruptcyOnsetState),
            "Bankruptcy onset remains eligible above Depleted Gold.");
        AssertEqual(-1, bankruptcyOnset.MaximumAppearances, "bankruptcy onset appearance cap");
        AssertEqual(0, bankruptcyOnset.Cooldown, "bankruptcy onset cooldown");

        KingdomState bankruptcyRecoveryState = catalog.CreateInitialState();
        bankruptcyRecoveryState.AddDeck(bankruptcyDeck!);
        bankruptcyRecoveryState.SetResource(KingdomResourceId.Gold, 39);
        EventAbstract[] bankruptcyRecoveries = bankruptcyDeck!.Events.Where(eventResource =>
            eventResource.Choices.All(choice => choice.Effects.OfType<DeckEffect>().Any(effect =>
                effect.Operation == DeckOperation.Remove
                && effect.ReplacedOrRemovedDeckId == "bankruptcy"))).ToArray();
        Assert(
            bankruptcyRecoveries.All(eventResource =>
                !ConditionEvaluator.AllMet(eventResource.Conditions, bankruptcyRecoveryState)),
            "A bankruptcy recovery is eligible below Steady Gold.");
        bankruptcyRecoveryState.SetResource(KingdomResourceId.Gold, 40);
        Assert(
            CalculateDrawProbability(
                bankruptcyRecoveryState,
                bankruptcyDeck!,
                bankruptcyRecoveries.Contains,
                selector,
                resolver) > 0.99,
            "Bankruptcy recovery is not more than 99% likely at Steady Gold.");

        KingdomState plagueState = catalog.CreateInitialState();
        plagueState.SetResource(KingdomResourceId.Food, 19);
        float depletedPlagueWeight = selector.CalculateEventWeight(plagueOnset!, plagueState);
        plagueState.SetResource(KingdomResourceId.Food, 50);
        AssertEqual(
            depletedPlagueWeight,
            selector.CalculateEventWeight(plagueOnset!, plagueState),
            "plague onset Food independence");

        AssertCrisisCanRecur(
            catalog,
            starvationOnset!,
            starvationRecovery!,
            starvationDeck!,
            KingdomResourceId.Food,
            randomSeed: 42);
        AssertCrisisCanRecur(
            catalog,
            bankruptcyOnset!,
            bankruptcyRecoveries[0],
            bankruptcyDeck!,
            KingdomResourceId.Gold,
            randomSeed: 43);
    }

    private static void AssertCrisisCanRecur(
        ContentCatalog catalog,
        EventAbstract onset,
        EventAbstract recovery,
        DeckResource crisisDeck,
        KingdomResourceId resourceId,
        ulong randomSeed)
    {
        KingdomState state = catalog.CreateInitialState();
        state.SetResource(resourceId, 19);
        state.QueueFollowUp(onset);
        GameSession session = new(state, randomSeed);
        Assert(session.DrawNextEvent(), $"The queued {crisisDeck.Id} onset was not drawn.");
        Assert(session.ResolveChoice(0) is not null, $"The {crisisDeck.Id} onset did not resolve.");
        Assert(state.IsDeckActive(crisisDeck.Id), $"The {crisisDeck.Id} onset did not add its deck.");

        state.SetResource(resourceId, 40);
        state.QueueFollowUp(recovery);
        Assert(session.DrawNextEvent(), $"The queued {crisisDeck.Id} recovery was not drawn.");
        Assert(session.ResolveChoice(0) is not null, $"The {crisisDeck.Id} recovery did not resolve.");
        Assert(!state.IsDeckActive(crisisDeck.Id), $"The {crisisDeck.Id} recovery did not remove its deck.");

        state.SetResource(resourceId, 19);
        Assert(session.DrawNextEvent(), $"No event was drawn after {crisisDeck.Id} returned to Depleted.");
        Assert(
            ReferenceEquals(onset, session.CurrentEvent),
            $"The cooldown-free {crisisDeck.Id} onset was not selected after the crisis recurred.");
    }

    private static double CalculateDrawProbability(
        KingdomState state,
        DeckResource targetDeck,
        Func<EventAbstract, bool> isTargetEvent,
        EventSelector selector,
        EventResolver resolver)
    {
        DeckResource[] selectableDecks = DeckManager.GetSelectableDecks(state)
            .Where(deck => deck.Events.Any(eventResource =>
                ConditionEvaluator.AllMet(eventResource.Conditions, state)
                && resolver.GetActiveChoices(eventResource, state).Count > 0))
            .ToArray();
        double totalDeckWeight = selectableDecks.Sum(deck =>
            Math.Max(0.0f, selector.CalculateDeckWeight(deck, state)));
        double targetDeckProbability = selector.CalculateDeckWeight(targetDeck, state) / totalDeckWeight;

        EventAbstract[] eligibleEvents = targetDeck.Events.Where(eventResource =>
            ConditionEvaluator.AllMet(eventResource.Conditions, state)
            && resolver.GetActiveChoices(eventResource, state).Count > 0).ToArray();
        double totalEventWeight = eligibleEvents.Sum(eventResource =>
            Math.Max(0.0f, selector.CalculateEventWeight(eventResource, state)));
        double targetEventWeight = eligibleEvents.Where(isTargetEvent).Sum(eventResource =>
            Math.Max(0.0f, selector.CalculateEventWeight(eventResource, state)));
        return targetDeckProbability * targetEventWeight / totalEventWeight;
    }

    private static KingdomState CreateStateWithDeck(ContentCatalog catalog, DeckResource deck)
    {
        KingdomState state = catalog.CreateInitialState();
        state.AddDeck(deck);
        return state;
    }

    private static void AssertCatalogRejected(
        DeckResource deck,
        IEnumerable<EventAbstract> events,
        string message)
    {
        bool threw = false;
        try
        {
            _ = new ContentCatalog(new[] { deck }, events, new[] { "default" });
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }

        Assert(threw, message);
    }

    private static void TestProfileAwardIdempotency()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            string profilePath = System.IO.Path.Combine(directory, "profile.json");
            ProfileManager manager = new(profilePath);
            DynastyShieldDesign persistedShield = new(
                ShieldShape.Round,
                ShieldPattern.Chevron,
                HeraldicColor.Forest,
                HeraldicCharge.Stag,
                HeraldicColor.Gold);
            DynastyRunSummary summary = new(
                Guid.NewGuid().ToString("D"),
                new[] { 59, 24, 40 },
                shieldDesign: persistedShield);

            Assert(
                manager.Award(summary, out PlayerProfile first, out bool firstAwarded, out string firstError),
                firstError);
            Assert(firstAwarded, "The first award was not recorded.");
            AssertEqual(1845L, first.LifetimeXp, "first lifetime XP");

            Assert(
                manager.Award(summary, out PlayerProfile second, out bool secondAwarded, out string secondError),
                secondError);
            Assert(!secondAwarded, "A duplicate run ID awarded XP twice.");
            AssertEqual(1845L, second.LifetimeXp, "idempotent lifetime XP");
            AssertEqual(1, second.CompletedDynasties.Count, "completed dynasty count");

            ProfileManager reloadedManager = new(profilePath);
            Assert(reloadedManager.TryLoad(out PlayerProfile reloaded, out string loadError), loadError);
            AssertEqual(1845L, reloaded.LifetimeXp, "reloaded lifetime XP");
            AssertSequence(reloaded.CompletedDynasties[0].RulerLifespans, 59, 24, 40);
            AssertEqual(summary.ShieldDesign, reloaded.CompletedDynasties[0].ShieldDesign, "profile shield");

            PlayerProfileDto versionOne = JsonSerializer.Deserialize<PlayerProfileDto>(
                System.IO.File.ReadAllText(profilePath))!;
            versionOne.CompletedDynasties[0].ScoringVersion = 1;
            System.IO.File.WriteAllText(profilePath, JsonSerializer.Serialize(versionOne));
            Assert(
                !reloadedManager.TryLoad(out _, out _),
                "An obsolete profile with an invalid one-XP award was reset as valid.");

            versionOne.CompletedDynasties[0].AwardedXp = 369;
            System.IO.File.WriteAllText(profilePath, JsonSerializer.Serialize(versionOne));
            Assert(
                reloadedManager.TryLoad(out PlayerProfile obsoleteScoringProfile, out string obsoleteError),
                obsoleteError);
            AssertEqual(
                0,
                obsoleteScoringProfile.CompletedDynasties.Count,
                "obsolete scoring profile dynasty count");

            versionOne.CompletedDynasties[0].ScoringVersion = CompletedDynasty.CurrentScoringVersion;
            versionOne.CompletedDynasties[0].AwardedXp = 1845;
            versionOne.CompletedDynasties[0].EndKind = null;
            System.IO.File.WriteAllText(profilePath, JsonSerializer.Serialize(versionOne));
            Assert(
                !reloadedManager.TryLoad(out _, out _),
                "A version-3 profile accepted a missing ending kind.");

            versionOne.CompletedDynasties[0].EndKind = DynastyEndKind.GameOver;
            versionOne.CompletedDynasties[0].Shield = null;
            System.IO.File.WriteAllText(profilePath, JsonSerializer.Serialize(versionOne));
            Assert(
                !reloadedManager.TryLoad(out _, out _),
                "A version-3 profile accepted missing dynasty heraldry.");

            versionOne.Version = 2;
            System.IO.File.WriteAllText(profilePath, JsonSerializer.Serialize(versionOne));
            Assert(
                reloadedManager.TryLoad(out PlayerProfile versionTwo, out string versionTwoError),
                versionTwoError);
            AssertEqual(
                DynastyHeraldry.Generate(summary.RunId),
                versionTwo.CompletedDynasties[0].ShieldDesign,
                "version-2 shield migration");

            versionOne.Version = 1;
            versionOne.CompletedDynasties[0].EndKind = null;
            System.IO.File.WriteAllText(profilePath, JsonSerializer.Serialize(versionOne));
            Assert(
                reloadedManager.TryLoad(out PlayerProfile migrated, out string migrationError),
                migrationError);
            AssertEqual(
                DynastyEndKind.GameOver,
                migrated.CompletedDynasties[0].EndKind,
                "version-1 ending migration");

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

    private static void TestProgressionUi(
        PackedScene? mainMenuScene,
        PackedScene? gameScreenScene,
        PackedScene? runEndScene)
    {
        Assert(mainMenuScene is not null, "The main-menu scene is not configured.");
        Assert(gameScreenScene is not null, "The game-screen scene is not configured.");
        Assert(runEndScene is not null, "The run-end scene is not configured.");
        SceneTree tree = (SceneTree)Engine.GetMainLoop();
        CompletedDynasty completed = new(
            Guid.NewGuid().ToString("D"),
            DateTimeOffset.UtcNow,
            new[] { 59, 24, 40 });
        PlayerProfile profile = new(new[] { completed });

        MainMenu menu = mainMenuScene!.Instantiate<MainMenu>();
        menu.Profile = profile;
        tree.Root.AddChild(menu);
        Assert(menu.GetNode<Button>("%NewRunButton").Visible, "New Run was hidden without a save.");
        Assert(!menu.GetNode<Button>("%ContinueButton").Visible, "Continue was visible without a save.");
        Assert(!menu.GetNode<Button>("%AbandonRunButton").Visible, "Abandon was visible without a save.");
        AssertEqual("LV 7", menu.GetNode<Label>("%ProfileLevelLabel").Text, "menu level label");
        AssertEqual(402.0, menu.GetNode<ProgressBar>("%ProfileProgressBar").Value, "menu XP bar");
        Assert(!menu.GetNode<Button>("%HistoryButton").Disabled, "Dynasty History remained disabled.");
        menu.GetNode<Button>("%HistoryButton").EmitSignal(BaseButton.SignalName.Pressed);
        Assert(menu.GetNode<PanelContainer>("%HistoryPanel").Visible, "Dynasty History did not open.");
        VBoxContainer historyEntries = menu.GetNode<VBoxContainer>("%HistoryEntries");
        AssertEqual(1, historyEntries.GetChildCount(), "history shield entry count");
        Assert(
            historyEntries.GetChild(0).FindChild("DynastyShield", recursive: true, owned: false)
                is DynastyShield,
            "Dynasty History omitted the completed shield.");
        Assert(
            historyEntries.FindChildren("*", "Label", recursive: true, owned: false)
                .OfType<Label>()
                .Any(label => label.Text.Contains("×5 XP ×3 = 1,845 XP", StringComparison.Ordinal)),
            "Dynasty History omitted the five-XP decree value from its equation.");
        tree.Root.RemoveChild(menu);
        menu.Free();

        MainMenu activeRunMenu = mainMenuScene.Instantiate<MainMenu>();
        activeRunMenu.ContinueAvailable = true;
        activeRunMenu.ContinueRunInfo = new ContinueRunInfo(
            "00000000-0000-0000-0000-000000000001",
            12,
            2,
            DynastyHeraldry.Generate("00000000-0000-0000-0000-000000000001"));
        tree.Root.AddChild(activeRunMenu);
        Assert(activeRunMenu.GetNode<Button>("%ContinueButton").Visible, "Continue was hidden.");
        Assert(activeRunMenu.GetNode<Button>("%AbandonRunButton").Visible, "Abandon was hidden.");
        Assert(!activeRunMenu.GetNode<Button>("%NewRunButton").Visible, "New Run remained visible.");
        Assert(activeRunMenu.GetNode<Control>("%ActiveRunIdentity").Visible, "Active shield row was hidden.");
        AssertEqual(
            DynastyHeraldry.Generate(activeRunMenu.ContinueRunInfo.RunId),
            activeRunMenu.GetNode<DynastyShield>("%ActiveRunShield").Design,
            "Continue shield design");
        activeRunMenu.GetNode<Button>("%AbandonRunButton").EmitSignal(BaseButton.SignalName.Pressed);
        Assert(
            activeRunMenu.GetNode<Control>("%AbandonRunConfirmation").Visible,
            "Abandon confirmation did not open.");
        tree.Root.RemoveChild(activeRunMenu);
        activeRunMenu.Free();

        GameScreen gameScreen = gameScreenScene!.Instantiate<GameScreen>();
        gameScreen.Profile = profile;
        ContentCatalog uiCatalog = LoadProductionCatalog();
        KingdomState uiState = uiCatalog.CreateInitialState();
        Assert(uiCatalog.TryGetEvent("border-invasion", out EventAbstract? borderInvasion), "Missing border invasion.");
        uiState.QueueFollowUp(borderInvasion!);
        GameSession gameSession = new(uiState, randomSeed: 42);
        gameScreen.Session = gameSession;
        gameScreen.Catalog = uiCatalog;
        tree.Root.AddChild(gameScreen);
        AssertEqual("LV 7", gameScreen.GetNode<Label>("%LevelLabel").Text, "game level label");
        AssertEqual("TURN 1  ·  REIGN 1", gameScreen.GetNode<Label>("%RunLabel").Text, "game run label");
        AssertEqual("0 XP", gameScreen.GetNode<Label>("%XpLabel").Text, "game XP bar label");
        AssertEqual(
            "FEUDAL\nSIMULATOR",
            gameScreen.GetNode<Label>("Header/Margin/Row/Title").Text,
            "notch-safe gameplay title");
        AssertEqual(
            "ROYAL DECREE · FOLLOW-UP",
            gameScreen.GetNode<Label>("%CardOrnamentLabel").Text,
            "queued decree source label");
        Assert(
            !gameScreen.GetNode<TextureRect>("%CardSourceDeckIcon").Visible,
            "A queued decree displayed a source deck icon.");
        AssertEqual(
            DynastyHeraldry.Generate(gameSession.RunId),
            gameScreen.GetNode<DynastyShield>("%DynastyShield").Design,
            "gameplay shield design");
        Assert(
            !gameScreen.GetNode<TextureButton>("%MenuButton").Visible,
            "The gameplay header menu button should remain hidden.");
        Assert(
            !ProjectSettings.GetSetting("application/config/quit_on_go_back").AsBool(),
            "Android Back should use screen navigation instead of quitting automatically.");
        Control choiceHintLayer = gameScreen.GetNode<Control>("%ChoiceHintLayer");
        AssertEqual(3, choiceHintLayer.GetChildCount(), "border-invasion choice hint count");
        PanelContainer conditionalHint = (PanelContainer)choiceHintLayer.GetChild(0);
        PanelContainer unconditionalHint = (PanelContainer)choiceHintLayer.GetChild(1);
        PanelContainer resourceHint = (PanelContainer)choiceHintLayer.GetChild(2);
        AssertEqual(88.0f, conditionalHint.Size.Y, "conditional choice panel height");
        StyleBoxFlat conditionalStyle = (StyleBoxFlat)conditionalHint.GetThemeStylebox("panel");
        StyleBoxFlat unconditionalStyle = (StyleBoxFlat)unconditionalHint.GetThemeStylebox("panel");
        Assert(
            conditionalStyle.BorderColor != unconditionalStyle.BorderColor
            && conditionalStyle.BorderWidthLeft > unconditionalStyle.BorderWidthLeft,
            "Conditional choices do not have a distinct color and border treatment.");
        ChoiceConditionView powerRequirements = (ChoiceConditionView)conditionalHint.FindChild(
            "ChoiceConditions",
            recursive: true,
            owned: false);
        VBoxContainer powerRequirement = (VBoxContainer)powerRequirements.GetChild(0);
        AssertEqual(1, powerRequirements.RequirementCount, "power requirement glyph count");
        AssertEqual(
            "Military Power: Weak or better",
            powerRequirement.TooltipText,
            "power requirement tooltip");
        AssertEqual(
            HudAssets.GetFactionIconPath(FactionId.Military),
            ((TextureRect)powerRequirement.GetChild(0)).Texture.ResourcePath,
            "power requirement faction glyph");
        AssertEqual(
            "res://assets/icons/changes/positive.svg",
            ((TextureRect)powerRequirement.GetChild(1)).Texture.ResourcePath,
            "power requirement direction glyph");

        ChoiceConditionView resourceRequirements = (ChoiceConditionView)resourceHint.FindChild(
            "ChoiceConditions",
            recursive: true,
            owned: false);
        VBoxContainer resourceRequirement = (VBoxContainer)resourceRequirements.GetChild(0);
        AssertEqual(
            "Gold: Scarce or better",
            resourceRequirement.TooltipText,
            "resource requirement tooltip");
        AssertEqual(
            HudAssets.GetResourceIconPath(KingdomResourceId.Gold),
            ((TextureRect)resourceRequirement.GetChild(0)).Texture.ResourcePath,
            "resource requirement glyph");

        EventChoice combinedRequirementChoice = new();
        combinedRequirementChoice.Conditions.Add(new FactionCondition
        {
            FactionId = FactionId.Nobility,
            Metric = FactionMetric.LoyaltyBand,
            Comparison = ComparisonOperator.GreaterThanOrEqual,
            LoyaltyBandValue = FactionLoyaltyBand.Supportive,
        });
        combinedRequirementChoice.Conditions.Add(new DeckCondition
        {
            DeckId = "heir",
            MustBeActive = false,
        });
        ChoiceConditionView combinedRequirements = ChoiceConditionView.Create(
            combinedRequirementChoice,
            deckId => uiCatalog.TryGetDeck(deckId, out DeckResource? deck) ? deck : null);
        AssertEqual(2, combinedRequirements.RequirementCount, "combined requirement glyph count");
        VBoxContainer loyaltyRequirement = (VBoxContainer)combinedRequirements.GetChild(0);
        VBoxContainer deckRequirement = (VBoxContainer)combinedRequirements.GetChild(1);
        AssertEqual(
            "Nobility Loyalty: Supportive or better",
            loyaltyRequirement.TooltipText,
            "loyalty requirement tooltip");
        AssertEqual(
            HudAssets.GetLoyaltyIconPath((int)FactionLoyaltyBand.Supportive),
            ((TextureRect)loyaltyRequirement.GetChild(1)).Texture.ResourcePath,
            "loyalty requirement face glyph");
        AssertEqual("Heir is inactive", deckRequirement.TooltipText, "deck requirement tooltip");
        AssertEqual(
            uiCatalog.Decks["heir"].Icon!.ResourcePath,
            ((TextureRect)deckRequirement.GetChild(0)).Texture.ResourcePath,
            "deck requirement glyph");
        AssertEqual(
            "res://assets/icons/changes/negative.svg",
            ((TextureRect)deckRequirement.GetChild(1)).Texture.ResourcePath,
            "inactive deck glyph");
        combinedRequirements.Free();

        EventCard eventCard = gameScreen.GetNode<EventCard>("%EventCard");
        eventCard._UnhandledKeyInput(new InputEventKey
        {
            Keycode = Key.Up,
            Pressed = true,
        });
        Assert(
            conditionalHint.SelfModulate != Colors.White
            && conditionalHint.FindChildren("*", "Label", recursive: true, owned: false)
                .OfType<Label>()
                .Single()
                .GetThemeColor("font_color") == new Color("d5ffff"),
            "Selecting a conditional choice erased its special presentation.");
        eventCard.ShowResult("The decree source remains visible.", tapToAdvance: false);
        AssertEqual(
            "DECREE SEALED · FOLLOW-UP",
            gameScreen.GetNode<Label>("%CardOrnamentLabel").Text,
            "sealed decree source label");
        tree.Root.RemoveChild(gameScreen);
        gameScreen.Free();

        SingleEvent normalDisplayEvent = new()
        {
            Id = "normal-display-event",
            Title = "Normal Display Event",
            Description = "A normal decree retains its selected source deck.",
        };
        normalDisplayEvent.Choices.Add(new EventChoice
        {
            PreviewText = "Proceed",
            ResultText = "The normal decree is sealed.",
        });
        DeckResource normalDisplayDeck = new()
        {
            Id = "military-coup",
            DisplayName = "Military Coup",
            Icon = GD.Load<Texture2D>("res://assets/icons/decks/war.svg"),
        };
        normalDisplayDeck.Events.Add(normalDisplayEvent);
        KingdomState normalDisplayState = new();
        normalDisplayState.AddDeck(normalDisplayDeck);
        GameScreen normalDisplayScreen = gameScreenScene.Instantiate<GameScreen>();
        normalDisplayScreen.Profile = profile;
        normalDisplayScreen.Session = new GameSession(normalDisplayState, randomSeed: 42);
        tree.Root.AddChild(normalDisplayScreen);
        AssertEqual(
            "ROYAL DECREE",
            normalDisplayScreen.GetNode<Label>("%CardOrnamentLabel").Text,
            "normal decree source label");
        TextureRect normalSourceIcon = normalDisplayScreen.GetNode<TextureRect>("%CardSourceDeckIcon");
        Assert(
            normalSourceIcon.Visible
            && normalSourceIcon.Texture == normalDisplayDeck.Icon
            && normalSourceIcon.TooltipText == normalDisplayDeck.DisplayName,
            "The normal decree did not display its selected deck icon.");
        normalDisplayScreen.GetNode<EventCard>("%EventCard").ShowResult(
            "The normal decree is sealed.",
            tapToAdvance: false);
        AssertEqual(
            "DECREE SEALED",
            normalDisplayScreen.GetNode<Label>("%CardOrnamentLabel").Text,
            "normal sealed decree source label");
        Assert(
            normalSourceIcon.Visible && normalSourceIcon.Texture == normalDisplayDeck.Icon,
            "The sealed decree did not retain its selected deck icon.");
        tree.Root.RemoveChild(normalDisplayScreen);
        normalDisplayScreen.Free();

        DynastyRunSummary summary = new(Guid.NewGuid().ToString("D"), new[] { 59, 24, 40 });
        RunFinalization finalization = new(
            DynastyEndKind.GameOver,
            "The dynasty ended in the progression test.",
            summary,
            PlayerProfile.Empty,
            profile,
            NewlyAwarded: true,
            AwardPersisted: true,
            SaveInvalidated: true,
            Warning: string.Empty);
        RunEndScreen runEndScreen = runEndScene!.Instantiate<RunEndScreen>();
        runEndScreen.Finalization = finalization;
        tree.Root.AddChild(runEndScreen);
        AssertEqual("DYNASTY ENDED", runEndScreen.GetNode<Label>("%RunEndHeading").Text, "run-end heading");
        AssertEqual("+1,845 XP", runEndScreen.GetNode<Label>("%AwardLabel").Text, "run-end award");
        Assert(
            runEndScreen.GetNode<RichTextLabel>("%RunSummaryLabel").Text.Contains(
                "DECREE VALUE   5 XP",
                StringComparison.Ordinal)
            && runEndScreen.GetNode<RichTextLabel>("%RunSummaryLabel").Text.Contains(
                "DYNASTY MULTIPLIER   ×3",
                StringComparison.Ordinal),
            "Run end omitted the five-XP decree value or ruler multiplier.");
        AssertEqual(
            DynastyHeraldry.Generate(summary.RunId),
            runEndScreen.GetNode<DynastyShield>("%DynastyShield").Design,
            "run-end shield design");
        runEndScreen._Process(2.0);
        AssertEqual("LV 7", runEndScreen.GetNode<Label>("%LevelLabel").Text, "run-end level");
        AssertEqual(402.0, runEndScreen.GetNode<ProgressBar>("%LevelProgressBar").Value, "run-end XP bar");
        tree.Root.RemoveChild(runEndScreen);
        runEndScreen.Free();

        RunFinalization failedFinalization = finalization with
        {
            UpdatedProfile = PlayerProfile.Empty,
            NewlyAwarded = false,
            AwardPersisted = false,
            SaveInvalidated = false,
            Warning = "The award could not be saved.",
        };
        RunEndScreen failedRunEndScreen = runEndScene.Instantiate<RunEndScreen>();
        failedRunEndScreen.Finalization = failedFinalization;
        tree.Root.AddChild(failedRunEndScreen);
        Assert(
            failedRunEndScreen.GetNode<Button>("%NewRunButton").Disabled,
            "New Run could overwrite a retained award-retry autosave.");
        tree.Root.RemoveChild(failedRunEndScreen);
        failedRunEndScreen.Free();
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

    private static ContentCatalog LoadProductionCatalog()
    {
        Assert(
            ContentCatalogLoader.TryLoad(
                ContentCatalogLoader.DefaultManifestPath,
                out ContentCatalog? catalog,
                out string error),
            error);
        Assert(catalog is not null, "The production content catalog was null.");
        return catalog!;
    }
}
