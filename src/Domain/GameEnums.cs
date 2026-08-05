namespace MedievalCardGame.Domain;

public enum KingdomResourceId
{
    Food,
    Treasury,
    Stability,
    Prestige,
}

public enum FactionId
{
    Military,
    Nobility,
    Church,
    Peasantry,
    Merchants,
    Family,
}

public enum FactionProperty
{
    Power,
    Loyalty,
}

public enum FactionMetric
{
    Power,
    Loyalty,
    Influence,
}

public enum ComparisonOperator
{
    LessThan,
    LessThanOrEqual,
    Equal,
    NotEqual,
    GreaterThanOrEqual,
    GreaterThan,
}

public enum ValueOperation
{
    Add,
    Set,
}

public enum DeckOperation
{
    Add,
    Remove,
    Replace,
}
