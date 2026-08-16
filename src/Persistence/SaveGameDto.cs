using System.Text.Json.Serialization;

namespace MedievalCardGame.Persistence;

public sealed class SaveGameDto
{
    [JsonRequired]
    public int Version { get; set; }

    [JsonRequired]
    public int CurrentTurn { get; set; }

    [JsonRequired]
    public int Generation { get; set; }

    [JsonRequired]
    public string RunId { get; set; } = string.Empty;

    public DynastyShieldDto? Shield { get; set; }

    [JsonRequired]
    public List<int> CompletedReignLifespans { get; set; } = new();

    [JsonRequired]
    public ulong RandomSeed { get; set; }

    [JsonRequired]
    public ulong RandomState { get; set; }

    [JsonRequired]
    public Dictionary<string, int> Resources { get; set; } = new(StringComparer.Ordinal);

    [JsonRequired]
    public Dictionary<string, FactionSaveDto> Factions { get; set; } = new(StringComparer.Ordinal);

    [JsonRequired]
    public List<string> ActiveDeckIds { get; set; } = new();

    [JsonRequired]
    public List<string> QueuedEventIds { get; set; } = new();

    [JsonRequired]
    public Dictionary<string, int> LastAppearanceTurns { get; set; } = new(StringComparer.Ordinal);

    [JsonRequired]
    public Dictionary<string, int> AppearanceCounts { get; set; } = new(StringComparer.Ordinal);
}

public sealed class FactionSaveDto
{
    [JsonRequired]
    public int Power { get; set; }

    [JsonRequired]
    public int Loyalty { get; set; }
}

public sealed class DynastyShieldDto
{
    [JsonRequired]
    public int Shape { get; set; }

    [JsonRequired]
    public int Pattern { get; set; }

    [JsonRequired]
    public int FieldColor { get; set; }

    [JsonRequired]
    public int Charge { get; set; }

    [JsonRequired]
    public int ChargeColor { get; set; }
}
