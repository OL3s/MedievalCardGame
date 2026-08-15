namespace MedievalCardGame.Domain;

public enum KingdomResourceId
{
    Food,
    Gold,
}

public enum ResourceBand
{
    Depleted,
    Scarce,
    Steady,
    Abundant,
    Overflowing,
}

public enum FactionId
{
    Military,
    Nobility,
    Church,
    Peasantry,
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
    PowerBand,
    LoyaltyBand,
}

public enum FactionPowerBand
{
    Frail,
    Weak,
    Established,
    Strong,
    Dominant,
}

public enum FactionLoyaltyBand
{
    Hostile,
    Opposed,
    Uncertain,
    Supportive,
    Devoted,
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

public enum ValueChange
{
    Unspecified,
    MinorLoss,
    ModerateLoss,
    MajorLoss,
    MinorGain,
    ModerateGain,
    MajorGain,
}

public enum DeckOperation
{
    Add,
    Remove,
    Replace,
}

public enum GameOverCause
{
    Unspecified,
    NoHeir,
}
