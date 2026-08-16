using System.Text.Json.Serialization;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Persistence;

public sealed class PlayerProfileDto
{
    [JsonRequired]
    public int Version { get; set; }

    [JsonRequired]
    public List<CompletedDynastyDto> CompletedDynasties { get; set; } = new();
}

public sealed class CompletedDynastyDto
{
    [JsonRequired]
    public string RunId { get; set; } = string.Empty;

    [JsonRequired]
    public DateTimeOffset CompletedAtUtc { get; set; }

    [JsonRequired]
    public List<int> RulerLifespans { get; set; } = new();

    [JsonRequired]
    public int ScoringVersion { get; set; }

    [JsonRequired]
    public long AwardedXp { get; set; }

    public DynastyEndKind? EndKind { get; set; }

    public DynastyShieldDto? Shield { get; set; }
}
