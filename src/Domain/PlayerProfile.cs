namespace MedievalCardGame.Domain;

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
    public const int CurrentScoringVersion = 1;

    public string RunId { get; }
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
        int scoringVersion = CurrentScoringVersion)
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
        if (lifespans.Length == 0 || lifespans.Any(lifespan => lifespan <= 0))
        {
            throw new ArgumentException(
                "A completed dynasty requires positive ruler lifespans.",
                nameof(rulerLifespans));
        }

        RunId = runId;
        CompletedAtUtc = completedAtUtc.ToUniversalTime();
        RulerLifespans = lifespans;
        ScoringVersion = scoringVersion;
        TotalDecrees = lifespans.Aggregate(0L, (total, lifespan) => checked(total + lifespan));
        AwardedXp = DynastyProgression.CalculateDynastyXp(TotalDecrees, RulerCount);
    }
}
