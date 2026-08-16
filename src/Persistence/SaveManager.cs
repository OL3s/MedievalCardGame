using System.Text.Json;
using Godot;
using MedievalCardGame.Content;
using MedievalCardGame.Data;
using MedievalCardGame.Diagnostics;
using MedievalCardGame.Domain;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Persistence;

public sealed class SaveManager
{
    public const int CurrentVersion = 6;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    private readonly string _savePath;

    public bool SaveExists => System.IO.File.Exists(_savePath);

    public SaveManager(string? savePath = null)
    {
        _savePath = savePath ?? ProjectSettings.GlobalizePath("user://autosave.json");
    }

    public bool HasValidSave(ContentCatalog catalog, out string error)
    {
        return TryReadAndValidate(catalog, out _, out error);
    }

    public bool TryGetContinueRunInfo(
        ContentCatalog catalog,
        out ContinueRunInfo? runInfo,
        out string error)
    {
        runInfo = null;
        if (!TryReadAndValidate(catalog, out ValidatedSave? save, out error) || save is null)
        {
            return false;
        }

        runInfo = new ContinueRunInfo(
            save.Dto.RunId,
            save.Dto.CurrentTurn,
            save.Dto.Generation,
            save.ShieldDesign);
        return true;
    }

    public bool TryLoad(ContentCatalog catalog, out GameSession? session, out string error)
    {
        session = null;
        if (!TryReadAndValidate(catalog, out ValidatedSave? save, out error) || save is null)
        {
            return false;
        }

        KingdomState state = KingdomState.Restore(
            save.Resources,
            save.Factions,
            save.ActiveDecks,
            save.QueuedEvents,
            save.Dto.CurrentTurn);
        session = GameSession.Restore(
            state,
            save.Dto.Generation,
            save.Dto.RandomSeed,
            save.Dto.RandomState,
            save.Dto.RunId,
            save.ShieldDesign,
            save.Dto.CompletedReignLifespans,
            save.Dto.LastAppearanceTurns,
            save.Dto.AppearanceCounts);
        GameLog.Info("SAVE", $"Loaded turn={state.CurrentTurn} reign={session.Generation}");
        return true;
    }

    public bool SaveBetweenTurns(GameSession session, out string error)
    {
        error = string.Empty;
        if (!session.IsBetweenTurns || session.IsGameOver)
        {
            error = "The run can only be saved between active events.";
            return false;
        }

        SaveGameDto dto = new()
        {
            Version = CurrentVersion,
            CurrentTurn = session.State.CurrentTurn,
            Generation = session.Generation,
            RunId = session.RunId,
            Shield = ToDto(session.ShieldDesign),
            CompletedReignLifespans = session.GetCompletedReignLifespansSnapshot().ToList(),
            RandomSeed = session.RandomSeed,
            RandomState = session.RandomState,
            ActiveDeckIds = session.State.ActiveDecks.Select(deck => deck.Id).ToList(),
            QueuedEventIds = session.State.GetFollowUpSnapshot()
                .Select(eventResource => eventResource.Id)
                .ToList(),
            LastAppearanceTurns = new Dictionary<string, int>(
                session.GetLastAppearanceTurnsSnapshot(),
                StringComparer.Ordinal),
            AppearanceCounts = new Dictionary<string, int>(
                session.GetAppearanceCountsSnapshot(),
                StringComparer.Ordinal),
        };

        foreach (KingdomResourceId resourceId in Enum.GetValues<KingdomResourceId>())
        {
            dto.Resources[resourceId.ToString()] = session.State.GetResource(resourceId);
        }

        foreach (FactionId factionId in Enum.GetValues<FactionId>())
        {
            Vector2I faction = session.State.GetFaction(factionId);
            dto.Factions[factionId.ToString()] = new FactionSaveDto
            {
                Power = faction.X,
                Loyalty = faction.Y,
            };
        }

        string temporaryPath = $"{_savePath}.tmp";
        try
        {
            string? directory = System.IO.Path.GetDirectoryName(_savePath);
            if (!string.IsNullOrEmpty(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(dto, JsonOptions);
            System.IO.File.WriteAllText(temporaryPath, json);
            System.IO.File.Move(temporaryPath, _savePath, overwrite: true);
            GameLog.Info("SAVE", $"Saved turn={dto.CurrentTurn} reign={dto.Generation}");
            return true;
        }
        catch (Exception exception)
        {
            error = $"Could not write the autosave: {exception.Message}";
            GameLog.Error("SAVE", error);
            TryDeleteFile(temporaryPath);
            return false;
        }
    }

    public bool DeleteSave(out string error)
    {
        error = string.Empty;
        try
        {
            if (System.IO.File.Exists(_savePath))
            {
                System.IO.File.Delete(_savePath);
            }

            string temporaryPath = $"{_savePath}.tmp";
            if (System.IO.File.Exists(temporaryPath))
            {
                System.IO.File.Delete(temporaryPath);
            }

            GameLog.Info("SAVE", "Deleted autosave");
            return true;
        }
        catch (Exception exception)
        {
            error = $"Could not delete the autosave: {exception.Message}";
            GameLog.Error("SAVE", error);
            return false;
        }
    }

    public bool InvalidateTerminalSave(out string error)
    {
        error = string.Empty;
        string temporaryPath = $"{_savePath}.tmp";
        try
        {
            string? directory = System.IO.Path.GetDirectoryName(_savePath);
            if (!string.IsNullOrEmpty(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }

            // Replace valid state first so a delete-specific failure cannot revive a finished run.
            System.IO.File.WriteAllText(temporaryPath, "{\"TerminalRun\":true}");
            System.IO.File.Move(temporaryPath, _savePath, overwrite: true);

            try
            {
                System.IO.File.Delete(_savePath);
                GameLog.Info("SAVE", "Deleted terminal autosave");
            }
            catch (Exception exception)
            {
                GameLog.Warning(
                    "SAVE",
                    $"Terminal tombstone retained because deletion failed: {exception.Message}");
            }

            return true;
        }
        catch (Exception exception)
        {
            error = $"Could not invalidate the terminal autosave: {exception.Message}";
            GameLog.Error("SAVE", error);
            TryDeleteFile(temporaryPath);
            return false;
        }
    }

    private bool TryReadAndValidate(
        ContentCatalog catalog,
        out ValidatedSave? save,
        out string error)
    {
        save = null;
        error = string.Empty;
        if (!System.IO.File.Exists(_savePath))
        {
            error = "No saved run exists.";
            return false;
        }

        SaveGameDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<SaveGameDto>(
                System.IO.File.ReadAllText(_savePath),
                JsonOptions);
        }
        catch (Exception exception)
        {
            error = $"The saved run could not be read: {exception.Message}";
            return false;
        }

        if (dto is null || dto.Version is < 5 or > CurrentVersion)
        {
            error = "The saved run uses an unsupported version.";
            return false;
        }

        if (dto.CurrentTurn < 1 || dto.Generation < 1)
        {
            error = "The saved run has an invalid turn or reign.";
            return false;
        }

        if (!Guid.TryParse(dto.RunId, out _)
            || dto.CompletedReignLifespans is null
            || dto.CompletedReignLifespans.Count != dto.Generation - 1
            || dto.CompletedReignLifespans.Any(lifespan => lifespan <= 0))
        {
            error = "The saved run has invalid reign history.";
            return false;
        }

        DynastyShieldDesign shieldDesign = dto.Version == 5
            ? DynastyHeraldry.GenerateVersion1(dto.RunId)
            : FromDto(dto.Shield);
        if (!DynastyHeraldry.IsValidDesign(shieldDesign))
        {
            error = "The saved run has invalid dynasty heraldry.";
            return false;
        }

        long completedReignDecrees = dto.CompletedReignLifespans
            .Aggregate(0L, (total, lifespan) => total + lifespan);
        if (completedReignDecrees > dto.CurrentTurn - 1L)
        {
            error = "The saved run has reign history beyond its current turn.";
            return false;
        }

        Dictionary<KingdomResourceId, int> resources = new();
        if (dto.Resources is null
            || dto.Resources.Count != Enum.GetValues<KingdomResourceId>().Length)
        {
            error = "The saved run has incomplete resource data.";
            return false;
        }

        foreach (KingdomResourceId resourceId in Enum.GetValues<KingdomResourceId>())
        {
            string savedResourceId = resourceId.ToString();
            if (!dto.Resources.TryGetValue(savedResourceId, out int value))
            {
                error = $"The saved run is missing resource {resourceId}.";
                return false;
            }

            resources[resourceId] = value;
        }

        Dictionary<FactionId, Vector2I> factions = new();
        if (dto.Factions is null || dto.Factions.Count != Enum.GetValues<FactionId>().Length)
        {
            error = "The saved run has incomplete faction data.";
            return false;
        }

        foreach (FactionId factionId in Enum.GetValues<FactionId>())
        {
            if (!dto.Factions.TryGetValue(factionId.ToString(), out FactionSaveDto? faction)
                || faction is null)
            {
                error = $"The saved run is missing faction {factionId}.";
                return false;
            }

            factions[factionId] = new Vector2I(faction.Power, faction.Loyalty);
        }

        if (!TryResolveDecks(catalog, dto.ActiveDeckIds, out List<DeckResource> decks, out error)
            || !TryResolveEvents(catalog, dto.QueuedEventIds, out List<EventAbstract> events, out error)
            || !ValidateEventTracking(catalog, dto, out error))
        {
            return false;
        }

        save = new ValidatedSave(dto, shieldDesign, resources, factions, decks, events);
        return true;
    }

    private static bool TryResolveDecks(
        ContentCatalog catalog,
        List<string>? deckIds,
        out List<DeckResource> decks,
        out string error)
    {
        decks = new List<DeckResource>();
        error = string.Empty;
        if (deckIds is null || deckIds.Count == 0)
        {
            error = "The saved run has no active decks.";
            return false;
        }

        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (string deckId in deckIds)
        {
            if (string.IsNullOrWhiteSpace(deckId)
                || !seen.Add(deckId)
                || !catalog.TryGetDeck(deckId, out DeckResource? deck)
                || deck is null)
            {
                error = $"The saved run references an invalid deck: {deckId}";
                return false;
            }

            decks.Add(deck);
        }

        bool validBaseDecks = seen.Contains("default")
            && (seen.Contains("peace") ^ seen.Contains("war"))
            && (seen.Contains("single") ^ seen.Contains("married"));
        if (!validBaseDecks)
        {
            error = "The saved run has an invalid base-deck combination.";
            return false;
        }

        return true;
    }

    private static bool TryResolveEvents(
        ContentCatalog catalog,
        List<string>? eventIds,
        out List<EventAbstract> events,
        out string error)
    {
        events = new List<EventAbstract>();
        error = string.Empty;
        if (eventIds is null)
        {
            error = "The saved run has no follow-up queue data.";
            return false;
        }

        foreach (string eventId in eventIds)
        {
            if (string.IsNullOrWhiteSpace(eventId)
                || !catalog.TryGetEvent(eventId, out EventAbstract? eventResource)
                || eventResource is null)
            {
                error = $"The saved run references an invalid event: {eventId}";
                return false;
            }

            events.Add(eventResource);
        }

        return true;
    }

    private static bool ValidateEventTracking(
        ContentCatalog catalog,
        SaveGameDto dto,
        out string error)
    {
        error = string.Empty;
        if (dto.LastAppearanceTurns is null || dto.AppearanceCounts is null)
        {
            error = "The saved run has incomplete event tracking.";
            return false;
        }

        HashSet<string> lastAppearanceIds = new(dto.LastAppearanceTurns.Keys, StringComparer.Ordinal);
        HashSet<string> appearanceCountIds = new(dto.AppearanceCounts.Keys, StringComparer.Ordinal);
        if (!lastAppearanceIds.SetEquals(appearanceCountIds))
        {
            error = "The saved run has inconsistent event tracking keys.";
            return false;
        }

        foreach ((string eventId, int turn) in dto.LastAppearanceTurns)
        {
            if (string.IsNullOrWhiteSpace(eventId)
                || !catalog.Events.ContainsKey(eventId)
                || turn < 1
                || turn >= dto.CurrentTurn)
            {
                error = $"The saved run has invalid appearance timing for event: {eventId}";
                return false;
            }
        }

        long totalAppearances = 0;
        foreach ((string eventId, int count) in dto.AppearanceCounts)
        {
            if (string.IsNullOrWhiteSpace(eventId)
                || !catalog.Events.TryGetValue(eventId, out EventAbstract? eventResource)
                || count <= 0
                || count >= dto.CurrentTurn
                || (eventResource.MaximumAppearances >= 0
                    && count > eventResource.MaximumAppearances))
            {
                error = $"The saved run has an invalid appearance count for event: {eventId}";
                return false;
            }

            totalAppearances += count;
        }

        if (totalAppearances != dto.CurrentTurn - 1)
        {
            error = "The saved run has an impossible total event count.";
            return false;
        }

        return true;
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }
        }
        catch (Exception exception)
        {
            GameLog.Warning("SAVE", $"Could not delete {path}: {exception.Message}");
        }
    }

    private static DynastyShieldDto ToDto(DynastyShieldDesign design) => new()
    {
        Shape = (int)design.Shape,
        Pattern = (int)design.Pattern,
        FieldColor = (int)design.FieldColor,
        Charge = (int)design.Charge,
        ChargeColor = (int)design.ChargeColor,
    };

    private static DynastyShieldDesign FromDto(DynastyShieldDto? dto) => dto is null
        ? new DynastyShieldDesign(
            (ShieldShape)(-1),
            (ShieldPattern)(-1),
            (HeraldicColor)(-1),
            (HeraldicCharge)(-1),
            (HeraldicColor)(-1))
        : new DynastyShieldDesign(
            (ShieldShape)dto.Shape,
            (ShieldPattern)dto.Pattern,
            (HeraldicColor)dto.FieldColor,
            (HeraldicCharge)dto.Charge,
            (HeraldicColor)dto.ChargeColor);

    private sealed record ValidatedSave(
        SaveGameDto Dto,
        DynastyShieldDesign ShieldDesign,
        IReadOnlyDictionary<KingdomResourceId, int> Resources,
        IReadOnlyDictionary<FactionId, Vector2I> Factions,
        IReadOnlyList<DeckResource> ActiveDecks,
        IReadOnlyList<EventAbstract> QueuedEvents);
}

public sealed record ContinueRunInfo(
    string RunId,
    int CurrentTurn,
    int Generation,
    DynastyShieldDesign ShieldDesign);
