namespace MgzNet;

/// <summary>Definitive Edition lobby player entry (mirrors parse_de player dicts).</summary>
public sealed record DePlayer
{
    public required int Number { get; init; }
    public required int ColorId { get; init; }
    public required int TeamId { get; init; }
    public required byte[] AiName { get; init; }
    public required byte[] Name { get; init; }
    public required byte[] CensoredName { get; init; }
    public required uint Type { get; init; }
    public required uint ProfileId { get; init; }
    public required uint CivilizationId { get; init; }
    public IReadOnlyList<uint>? CustomCivSelection { get; init; }
    public required bool PreferRandom { get; init; }

    public string NameText => System.Text.Encoding.UTF8.GetString(Name);
}

/// <summary>Definitive Edition header section (mirrors parse_de output).</summary>
public sealed record DeInfo
{
    public required IReadOnlyList<DePlayer> Players { get; init; }
    public required Guid Guid { get; init; }
    public required string Lobby { get; init; }
    public required string Mod { get; init; }
    public required uint DifficultyId { get; init; }
    public required uint VictoryTypeId { get; init; }
    public required uint StartingResourcesId { get; init; }
    public required uint StartingAgeId { get; init; }
    public required uint EndingAgeId { get; init; }
    public required float Speed { get; init; }
    public required uint PopulationLimit { get; init; }
    public required uint TreatyLength { get; init; }
    public required bool TeamTogether { get; init; }
    public required bool AllTechnologies { get; init; }
    public required bool LockTeams { get; init; }
    public required bool LockSpeed { get; init; }
    public required bool Multiplayer { get; init; }
    public required bool Cheats { get; init; }
    public required bool RecordGame { get; init; }
    public required bool AnimalsEnabled { get; init; }
    public required bool PredatorsEnabled { get; init; }
    public required bool TurboEnabled { get; init; }
    public required bool SharedExploration { get; init; }
    public required bool TeamPositions { get; init; }
    public uint? Build { get; init; }
    public uint? Timestamp { get; init; }
    public required uint SpecDelay { get; init; }
    public required bool Rated { get; init; }
    public required bool AllowSpecs { get; init; }
    public required bool HiddenCivs { get; init; }
    public required uint VisibilityId { get; init; }
    public string? RmsModId { get; init; }
    public required uint RmsMapId { get; init; }
    public string? RmsFilename { get; init; }
    public required IReadOnlyList<uint> DlcIds { get; init; }
}
