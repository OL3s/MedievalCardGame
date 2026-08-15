using MedievalCardGame.Data.Effects;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Systems;

public sealed class EffectProjection
{
    private readonly KingdomState _state;
    private readonly Dictionary<KingdomResourceId, int> _resources = new();
    private readonly Dictionary<(FactionId FactionId, FactionProperty Property), int> _factions = new();

    public EffectProjection(KingdomState state)
    {
        _state = state;
    }

    public IReadOnlyDictionary<KingdomResourceId, int> Resources => _resources;
    public IReadOnlyDictionary<(FactionId FactionId, FactionProperty Property), int> Factions => _factions;

    public void Apply(IEnumerable<EffectAbstract> effects)
    {
        foreach (EffectAbstract effect in effects)
        {
            switch (effect)
            {
                case ResourceEffect resource:
                    ChangeResource(resource.ResourceId, ValueChanges.GetDelta(resource.Change));
                    break;

                case FactionEffect faction:
                    ChangeFactionValue(
                        faction.FactionId,
                        faction.Property,
                        ValueChanges.GetDelta(faction.Change));
                    break;

                case FactionPowerScaledResourceEffect scaled:
                    FactionPowerBand band = FactionBands.GetPowerBand(
                        GetFactionValue(scaled.ScalingFactionId, FactionProperty.Power));
                    ChangeResource(
                        scaled.ResourceId,
                        FactionPowerScaling.ResolveDelta(scaled.BaseChange, band));
                    break;
            }
        }
    }

    private int GetResource(KingdomResourceId resourceId)
    {
        return _resources.GetValueOrDefault(resourceId, _state.GetResource(resourceId));
    }

    private int GetFactionValue(FactionId factionId, FactionProperty property)
    {
        return _factions.GetValueOrDefault(
            (factionId, property),
            _state.GetFactionValue(factionId, property));
    }

    private void ChangeResource(KingdomResourceId resourceId, int delta)
    {
        _resources[resourceId] = KingdomState.BoundInteger((long)GetResource(resourceId) + delta);
    }

    private void ChangeFactionValue(FactionId factionId, FactionProperty property, int delta)
    {
        _factions[(factionId, property)] = KingdomState.BoundFactionValue(
            property,
            (long)GetFactionValue(factionId, property) + delta);
    }
}
