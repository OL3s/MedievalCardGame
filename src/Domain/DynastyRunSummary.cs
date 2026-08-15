namespace MedievalCardGame.Domain;

public sealed class DynastyRunSummary
{
    public string RunId { get; }
    public IReadOnlyList<int> RulerLifespans { get; }
    public int RulerCount => RulerLifespans.Count;
    public long TotalDecrees { get; }
    public long AwardedXp { get; }

    public DynastyRunSummary(string runId, IEnumerable<int> rulerLifespans)
    {
        if (!Guid.TryParse(runId, out _))
        {
            throw new ArgumentException("A dynasty run requires a valid run ID.", nameof(runId));
        }

        int[] lifespans = rulerLifespans.ToArray();
        if (lifespans.Length == 0 || lifespans.Any(lifespan => lifespan <= 0))
        {
            throw new ArgumentException(
                "A completed dynasty requires at least one positive ruler lifespan.",
                nameof(rulerLifespans));
        }

        RunId = runId;
        RulerLifespans = lifespans;
        TotalDecrees = lifespans.Aggregate(0L, (total, lifespan) => checked(total + lifespan));
        AwardedXp = DynastyProgression.CalculateDynastyXp(TotalDecrees, RulerCount);
    }
}
