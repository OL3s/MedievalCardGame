namespace MedievalCardGame.Domain;

public static class ValueComparison
{
    public static bool Evaluate(long current, ComparisonOperator comparison, long target)
    {
        return comparison switch
        {
            ComparisonOperator.LessThan => current < target,
            ComparisonOperator.LessThanOrEqual => current <= target,
            ComparisonOperator.Equal => current == target,
            ComparisonOperator.NotEqual => current != target,
            ComparisonOperator.GreaterThanOrEqual => current >= target,
            ComparisonOperator.GreaterThan => current > target,
            _ => false,
        };
    }
}
