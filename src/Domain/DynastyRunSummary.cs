namespace MedievalCardGame.Domain;

public sealed class DynastyRunSummary
{
    public string RunId { get; }
    public DynastyEndKind EndKind { get; }
    public IReadOnlyList<int> RulerLifespans { get; }
    public int RulerCount => RulerLifespans.Count;
    public long TotalDecrees { get; }
    public long AwardedXp { get; }

    public DynastyRunSummary(
        string runId,
        IEnumerable<int> rulerLifespans,
        DynastyEndKind endKind = DynastyEndKind.GameOver)
    {
        if (!Guid.TryParse(runId, out _))
        {
            throw new ArgumentException("A dynasty run requires a valid run ID.", nameof(runId));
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
        RulerLifespans = lifespans;
        TotalDecrees = lifespans.Aggregate(0L, (total, lifespan) => checked(total + lifespan));
        AwardedXp = DynastyProgression.CalculateDynastyXp(TotalDecrees, RulerCount);
    }
}
