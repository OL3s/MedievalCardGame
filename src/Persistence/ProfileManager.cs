using System.Text.Json;
using Godot;
using MedievalCardGame.Diagnostics;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Persistence;

public sealed class ProfileManager
{
    public const int CurrentVersion = 3;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    private readonly string _profilePath;

    public ProfileManager(string? profilePath = null)
    {
        _profilePath = profilePath ?? ProjectSettings.GlobalizePath("user://profile.json");
    }

    public bool TryLoad(out PlayerProfile profile, out string error)
    {
        profile = PlayerProfile.Empty;
        error = string.Empty;
        if (!System.IO.File.Exists(_profilePath))
        {
            return true;
        }

        PlayerProfileDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<PlayerProfileDto>(
                System.IO.File.ReadAllText(_profilePath),
                JsonOptions);
        }
        catch (Exception exception)
        {
            error = $"The player profile could not be read: {exception.Message}";
            return false;
        }

        if (IsObsoleteScoringProfile(dto))
        {
            if (!TryValidateObsoleteScoringProfile(dto!, out error))
            {
                return false;
            }

            GameLog.Warning(
                "PROFILE",
                "Ignored a development profile using the obsolete one-XP scoring version.");
            return true;
        }

        return TryValidate(dto, out profile, out error);
    }

    private static bool IsObsoleteScoringProfile(PlayerProfileDto? dto)
    {
        return dto is not null
            && dto.Version is >= 1 and <= CurrentVersion
            && dto.CompletedDynasties is { Count: > 0 } completedDynasties
            && completedDynasties.All(entry =>
                entry is not null
                && entry.ScoringVersion == 1);
    }

    private static bool TryValidateObsoleteScoringProfile(PlayerProfileDto dto, out string error)
    {
        List<long> currentAwards = new(dto.CompletedDynasties.Count);
        try
        {
            foreach (CompletedDynastyDto entry in dto.CompletedDynasties)
            {
                if (entry.RulerLifespans is null)
                {
                    error = "The player profile contains an invalid completed dynasty.";
                    return false;
                }

                long decrees = entry.RulerLifespans.Aggregate(
                    0L,
                    (total, lifespan) => checked(total + lifespan));
                if (entry.AwardedXp != checked(decrees * entry.RulerLifespans.Count))
                {
                    error = "The player profile contains an invalid dynasty award.";
                    return false;
                }

                currentAwards.Add(DynastyProgression.CalculateDynastyXp(
                    decrees,
                    entry.RulerLifespans.Count));
            }
        }
        catch (Exception exception) when (exception is ArgumentOutOfRangeException or OverflowException)
        {
            error = $"The player profile contains invalid progression data: {exception.Message}";
            return false;
        }

        for (int index = 0; index < dto.CompletedDynasties.Count; index++)
        {
            dto.CompletedDynasties[index].ScoringVersion = CompletedDynasty.CurrentScoringVersion;
            dto.CompletedDynasties[index].AwardedXp = currentAwards[index];
        }

        return TryValidate(dto, out _, out error);
    }

    public bool Award(
        DynastyRunSummary summary,
        out PlayerProfile profile,
        out bool newlyAwarded,
        out string error)
    {
        newlyAwarded = false;
        if (!TryLoad(out profile, out error))
        {
            return false;
        }

        if (profile.CompletedDynasties.Any(dynasty =>
                string.Equals(dynasty.RunId, summary.RunId, StringComparison.Ordinal)))
        {
            GameLog.Info("PROFILE", $"Skipped duplicate award run={summary.RunId}");
            return true;
        }

        CompletedDynasty completed = new(
            summary.RunId,
            DateTimeOffset.UtcNow,
            summary.RulerLifespans,
            endKind: summary.EndKind,
            shieldDesign: summary.ShieldDesign);
        List<CompletedDynasty> dynasties = profile.CompletedDynasties.ToList();
        dynasties.Add(completed);
        PlayerProfile updated;
        try
        {
            updated = new PlayerProfile(dynasties);
        }
        catch (OverflowException)
        {
            error = "The player profile has reached the supported lifetime XP limit.";
            return false;
        }

        PlayerProfileDto dto = new()
        {
            Version = CurrentVersion,
            CompletedDynasties = updated.CompletedDynasties.Select(ToDto).ToList(),
        };
        if (!TryWrite(dto, out error))
        {
            return false;
        }

        profile = updated;
        newlyAwarded = true;
        GameLog.Info(
            "PROFILE",
            $"Awarded run={summary.RunId} xp={summary.AwardedXp} lifetimeXp={profile.LifetimeXp}");
        return true;
    }

    private bool TryWrite(PlayerProfileDto dto, out string error)
    {
        error = string.Empty;
        string temporaryPath = $"{_profilePath}.tmp";
        try
        {
            string? directory = System.IO.Path.GetDirectoryName(_profilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(dto, JsonOptions);
            System.IO.File.WriteAllText(temporaryPath, json);
            System.IO.File.Move(temporaryPath, _profilePath, overwrite: true);
            return true;
        }
        catch (Exception exception)
        {
            error = $"Could not write the player profile: {exception.Message}";
            GameLog.Error("PROFILE", error);
            TryDeleteFile(temporaryPath);
            return false;
        }
    }

    private static bool TryValidate(
        PlayerProfileDto? dto,
        out PlayerProfile profile,
        out string error)
    {
        profile = PlayerProfile.Empty;
        error = string.Empty;
        if (dto is null
            || dto.Version is < 1 or > CurrentVersion
            || dto.CompletedDynasties is null)
        {
            error = "The player profile uses an unsupported version.";
            return false;
        }

        HashSet<string> runIds = new(StringComparer.Ordinal);
        List<CompletedDynasty> dynasties = new();
        foreach (CompletedDynastyDto entry in dto.CompletedDynasties)
        {
            if (entry is null)
            {
                error = "The player profile contains an invalid completed dynasty.";
                return false;
            }

            DynastyEndKind? persistedEndKind = dto.Version == 1
                ? DynastyEndKind.GameOver
                : entry.EndKind;
            if (!Guid.TryParse(entry.RunId, out _))
            {
                error = "The player profile contains an invalid completed dynasty.";
                return false;
            }

            DynastyShieldDesign shieldDesign = dto.Version < 3
                ? DynastyHeraldry.GenerateVersion1(entry.RunId)
                : FromDto(entry.Shield);
            if (!runIds.Add(entry.RunId)
                || entry.CompletedAtUtc == default
                || entry.ScoringVersion != CompletedDynasty.CurrentScoringVersion
                || entry.RulerLifespans is null
                || persistedEndKind is null
                || !Enum.IsDefined(persistedEndKind.Value)
                || !DynastyHeraldry.IsValidDesign(shieldDesign)
                || entry.RulerLifespans.Count == 0
                || entry.RulerLifespans
                    .Take(entry.RulerLifespans.Count - 1)
                    .Any(lifespan => lifespan <= 0)
                || (persistedEndKind == DynastyEndKind.GameOver
                    ? entry.RulerLifespans[^1] <= 0
                    : entry.RulerLifespans[^1] < 0))
            {
                error = "The player profile contains an invalid completed dynasty.";
                return false;
            }

            DynastyEndKind endKind = persistedEndKind.Value;

            CompletedDynasty dynasty;
            try
            {
                dynasty = new CompletedDynasty(
                    entry.RunId,
                    entry.CompletedAtUtc,
                    entry.RulerLifespans,
                    entry.ScoringVersion,
                    endKind,
                    shieldDesign);
            }
            catch (Exception exception) when (
                exception is ArgumentException or OverflowException)
            {
                error = $"The player profile contains invalid progression data: {exception.Message}";
                return false;
            }

            if (dynasty.AwardedXp != entry.AwardedXp)
            {
                error = "The player profile contains an invalid dynasty award.";
                return false;
            }

            dynasties.Add(dynasty);
        }

        try
        {
            profile = new PlayerProfile(dynasties);
            return true;
        }
        catch (OverflowException)
        {
            error = "The player profile exceeds the supported lifetime XP range.";
            return false;
        }
    }

    private static CompletedDynastyDto ToDto(CompletedDynasty dynasty)
    {
        return new CompletedDynastyDto
        {
            RunId = dynasty.RunId,
            CompletedAtUtc = dynasty.CompletedAtUtc,
            RulerLifespans = dynasty.RulerLifespans.ToList(),
            ScoringVersion = dynasty.ScoringVersion,
            AwardedXp = dynasty.AwardedXp,
            EndKind = dynasty.EndKind,
            Shield = ToDto(dynasty.ShieldDesign),
        };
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
            GameLog.Warning("PROFILE", $"Could not delete {path}: {exception.Message}");
        }
    }
}
