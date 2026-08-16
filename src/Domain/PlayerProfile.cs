namespace MedievalCardGame.Domain;

public enum DynastyEndKind
{
    GameOver,
    Abandoned,
}

public sealed class PlayerProfile
{
    public static PlayerProfile Empty { get; } = new(Array.Empty<CompletedDynasty>());

    public IReadOnlyList<CompletedDynasty> CompletedDynasties { get; }
    public long LifetimeXp { get; }
    public LevelProgress LevelProgress => DynastyProgression.GetLevelProgress(LifetimeXp);

    public PlayerProfile(IEnumerable<CompletedDynasty> completedDynasties)
    {
        CompletedDynasty[] dynasties = completedDynasties.ToArray();
        CompletedDynasties = dynasties;
        LifetimeXp = dynasties.Aggregate(
            0L,
            (total, dynasty) => checked(total + dynasty.AwardedXp));
    }
}

public sealed class CompletedDynasty
{
    public const int CurrentScoringVersion = 2;

    public string RunId { get; }
    public DynastyEndKind EndKind { get; }
    public DynastyShieldDesign ShieldDesign { get; }
    public DateTimeOffset CompletedAtUtc { get; }
    public IReadOnlyList<int> RulerLifespans { get; }
    public int ScoringVersion { get; }
    public int RulerCount => RulerLifespans.Count;
    public long TotalDecrees { get; }
    public long AwardedXp { get; }

    public CompletedDynasty(
        string runId,
        DateTimeOffset completedAtUtc,
        IEnumerable<int> rulerLifespans,
        int scoringVersion = CurrentScoringVersion,
        DynastyEndKind endKind = DynastyEndKind.GameOver,
        DynastyShieldDesign? shieldDesign = null)
    {
        if (!Guid.TryParse(runId, out _))
        {
            throw new ArgumentException("A completed dynasty requires a valid run ID.", nameof(runId));
        }

        if (scoringVersion != CurrentScoringVersion)
        {
            throw new ArgumentOutOfRangeException(nameof(scoringVersion));
        }

        int[] lifespans = rulerLifespans.ToArray();
        if (!Enum.IsDefined(endKind)
            || lifespans.Length == 0
            || lifespans.Take(lifespans.Length - 1).Any(lifespan => lifespan <= 0)
            || (endKind == DynastyEndKind.GameOver ? lifespans[^1] <= 0 : lifespans[^1] < 0))
        {
            throw new ArgumentException(
                "A finished dynasty requires positive completed reigns and a non-negative final reign.",
                nameof(rulerLifespans));
        }

        RunId = runId;
        EndKind = endKind;
        ShieldDesign = shieldDesign ?? DynastyHeraldry.Generate(runId);
        if (!DynastyHeraldry.IsValidDesign(ShieldDesign))
        {
            throw new ArgumentException("A finished dynasty requires valid heraldry.", nameof(shieldDesign));
        }
        CompletedAtUtc = completedAtUtc.ToUniversalTime();
        RulerLifespans = lifespans;
        ScoringVersion = scoringVersion;
        TotalDecrees = lifespans.Aggregate(0L, (total, lifespan) => checked(total + lifespan));
        AwardedXp = DynastyProgression.CalculateDynastyXp(TotalDecrees, RulerCount);
    }
}
