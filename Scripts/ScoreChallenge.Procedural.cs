using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] public Guid? CampaignSeed { get; private set; }
    [JsonInclude] public int GeneratorVersion { get; private set; }
    [JsonIgnore] public CampaignMode Mode => CampaignSeed.HasValue ? CampaignMode.Procedural : CampaignMode.Classic;
    private readonly Dictionary<int, ProceduralCampaign.World> _generatedWorlds = new();

    internal void SetCampaignForNewRun(CampaignMode mode, Guid? seed = null)
    {
        if (!Enum.IsDefined(mode) || Route.Count != 0 || Number != 1 || seed == Guid.Empty ||
            (mode == CampaignMode.Classic && seed.HasValue))
            throw new InvalidOperationException("Invalid campaign selection.");
        CampaignSeed = mode == CampaignMode.Procedural ? seed ?? Guid.NewGuid() : null;
        GeneratorVersion = CampaignSeed.HasValue ? ProceduralCampaign.Version : 0;
        _generatedWorlds.Clear();
    }

    internal bool HasValidCampaign(int saveVersion) => CampaignSeed.HasValue
        ? saveVersion >= 23 && CampaignSeed != Guid.Empty && GeneratorVersion == ProceduralCampaign.Version &&
            LegacyEncounterCount == 0 && PreBalanceEncounterCount == 0
        : GeneratorVersion == 0;

    private ProceduralCampaign.World GeneratedWorld(int world)
    {
        if (!_generatedWorlds.TryGetValue(world, out var generated))
        {
            generated = ProceduralCampaign.Generate(CampaignSeed.Value, world);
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
