using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] public Guid? CampaignSeed { get; private set; }
    [JsonInclude] public int GeneratorVersion { get; private set; }
    [JsonInclude] public bool IsEndless { get; private set; }
    [JsonIgnore] public CampaignMode Mode => IsEndless ? CampaignMode.Endless : CampaignSeed.HasValue ? CampaignMode.Procedural : CampaignMode.Classic;
    [JsonIgnore] public bool HasNextBattle => IsEndless || Number < Count;
    [JsonIgnore] public int RewardWorld => EndlessCampaign.RewardWorld(WorldNumber);
    public string WorldDisplay(int world) => IsEndless ? $"World {world}" : $"World {world}/{Campaign.WorldCount}";
    [JsonIgnore] public string BattleDisplay => IsEndless ? $"{Number}" : $"{Number}/{Count}";
    private readonly Dictionary<int, ProceduralCampaign.World> _generatedWorlds = new();

    internal void SetCampaignForNewRun(CampaignMode mode, Guid? seed = null) =>
        SetCampaignForNewRunVersion(mode, seed, ProceduralCampaign.Version);

    internal void SetCampaignForNewRunVersion(CampaignMode mode, Guid? seed, int version)
    {
        if (!ProceduralCampaign.IsSupportedVersion(version) || !Enum.IsDefined(mode) || Route.Count != 0 || Number != 1 || seed == Guid.Empty ||
            (mode == CampaignMode.Classic && seed.HasValue))
            throw new InvalidOperationException("Invalid campaign selection.");
        IsEndless = mode == CampaignMode.Endless;
        CampaignSeed = mode != CampaignMode.Classic ? seed ?? Guid.NewGuid() : null;
        GeneratorVersion = CampaignSeed.HasValue ? version : 0;
        EventVersion = version >= ProceduralCampaign.BiomeVersion ? CampaignEvents.Version : CampaignEvents.LegacyVersion;
        _generatedWorlds.Clear();
    }

    internal void EnableRarityEventsForNewRun()
    {
        if (Number == 1 && Route.Count == 0 && EventVersion == CampaignEvents.Version)
            EventVersion = CampaignEvents.RarityVersion;
    }

    internal bool HasValidCampaign(int saveVersion) => CampaignSeed.HasValue
        ? saveVersion >= (IsEndless ? 24 : 23) && CampaignSeed != Guid.Empty && ProceduralCampaign.IsSupportedVersion(GeneratorVersion) &&
            (GeneratorVersion == ProceduralCampaign.LegacyVersion || GeneratorVersion == ProceduralCampaign.RosterVersion && saveVersion >= 27 ||
                GeneratorVersion == ProceduralCampaign.BiomeVersion && saveVersion >= 28) &&
            LegacyEncounterCount == 0 && PreBalanceEncounterCount == 0
        : GeneratorVersion == 0 && !IsEndless;

    private ProceduralCampaign.World GeneratedWorld(int world)
    {
        if (!_generatedWorlds.TryGetValue(world, out var generated))
        {
            if (_generatedWorlds.Count >= 4) _generatedWorlds.Clear();
            generated = ProceduralCampaign.Generate(CampaignSeed.Value, world, IsEndless, GeneratorVersion);
            _generatedWorlds.Add(world, generated);
        }
        return generated;
    }

    public string WorldName(int world) => CampaignSeed.HasValue ? GeneratedWorld(world).Name : Campaign.WorldName(world);
    public IReadOnlyList<int> ConnectionsFrom(int world, int node) =>
        CampaignSeed.HasValue ? GeneratedWorld(world).Connections[node] : Campaign.ConnectionsFrom(node);

    private IReadOnlyList<int> AvailableNodes(int battle, int previousNode) =>
        Campaign.BattleInWorld(battle) == 1 ? Campaign.AvailableNodes(battle, previousNode) :
            ConnectionsFrom(Campaign.WorldNumber(battle), previousNode);

    private int PreviewNode(int battle)
    {
        if (!CampaignSeed.HasValue) return Campaign.DefaultNodeAt(battle);
        if (Campaign.BattleInWorld(battle) == 1) return AvailableNodes(battle, -1)[0];
        int previous = battle - 1 <= Route.Count ? Route[battle - 2] : PreviewNode(battle - 1);
        return AvailableNodes(battle, previous)[0];
    }
}
