namespace MedievalCardGame.Domain;

public static class DynastyProgression
{
    public const long XpPerDecree = 5;

    private const decimal FirstLevelCost = 100m;
    private const decimal LevelCostGrowth = 1.35m;

    public static long CalculateDynastyXp(long resolvedDecrees, int rulerCount)
    {
        if (resolvedDecrees < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(resolvedDecrees));
        }

        if (rulerCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(rulerCount));
        }

        return checked(resolvedDecrees * XpPerDecree * rulerCount);
    }

    public static LevelProgress GetLevelProgress(long lifetimeXp)
    {
        if (lifetimeXp < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lifetimeXp));
        }

        int level = 1;
        long threshold = 0;
        decimal exactCost = FirstLevelCost;

        while (true)
        {
            long levelCost = RoundLevelCost(exactCost);
            if (levelCost > lifetimeXp - threshold)
            {
                long currentLevelXp = lifetimeXp - threshold;
                return new LevelProgress(
                    level,
                    currentLevelXp,
                    levelCost,
                    (double)currentLevelXp / levelCost,
                    threshold,
                    SaturatingAdd(threshold, levelCost));
            }

            threshold += levelCost;
            level++;
            exactCost = exactCost > decimal.MaxValue / LevelCostGrowth
                ? decimal.MaxValue
                : exactCost * LevelCostGrowth;
        }
    }

    private static long RoundLevelCost(decimal exactCost)
    {
        if (exactCost >= long.MaxValue)
        {
            return long.MaxValue;
        }

        return decimal.ToInt64(decimal.Round(exactCost, 0, MidpointRounding.AwayFromZero));
    }

    private static long SaturatingAdd(long left, long right)
    {
        return left > long.MaxValue - right ? long.MaxValue : left + right;
    }
}

public readonly record struct LevelProgress(
    int Level,
    long CurrentLevelXp,
    long RequiredLevelXp,
    double Fraction,
    long CurrentThreshold,
    long NextThreshold);
