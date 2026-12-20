using System;
using System.Collections.Generic;

public static class Campaign
{
    public const int BattlesPerWorld = 4;
    public const int PortraitCount = 3;
    public const int NodesPerWorld = 8;

    public record Encounter(Enemy Opponent, int Portrait);

    private static readonly int[] Stages = { 1, 1, 2, 2, 2, 3, 3, 4 };
    private static readonly int[] DefaultNodes = { 0, 3, 5, 7 };
    private static readonly int[] StartNodes = { 0, 1 };
    private static readonly int[][] Connections =
    {
        new[] { 2, 3 }, new[] { 3, 4 },
        new[] { 5 }, new[] { 5, 6 }, new[] { 6 },
        new[] { 7 }, new[] { 7 }, Array.Empty<int>()
    };

    private static readonly string[] WorldNames = { "The Fallen Kingdom", "The Arcane Citadel", "The Abyss" };

    // The three existing atlas portraits serve as provisional creature artwork.
    private static readonly Encounter[][] Worlds =
    {
        new Encounter[]
        {
            new(new("Slime", "Normal", 300, Passive.DamageResistance), 0),
            new(new("Bandit", "Normal", 300, Passive.FirstAttackResistance), 1),
            new(new("Dire Wolf", "Normal", 450, Passive.SmallPlayResistance), 0),
            new(new("Goblin", "Normal", 450, Passive.FewerDiscards), 1),
            new(new("Stone Golem", "Normal", 450, Passive.SingleScoringCardResistance), 0),
            new(new("Goblin Warlord", "Elite", 550, Passive.FewerPlays), 1),
            new(new("Crypt Guardian", "Elite", 600, Passive.RepeatDamageResistance), 2),
            new(new("Skeleton King", "Boss", 800, Passive.LowerMultiplier), 2)
        },
        new Encounter[]
        {
            new(new("Wraith", "Normal", 950, Passive.LowCombinationResistance), 2),
            new(new("Arcane Sentinel", "Normal", 950, Passive.EarlyMultiplierPenalty), 1),
            new(new("Cursed Knight", "Normal", 1250, Passive.FullHandResistance), 2),
            new(new("Hex Witch", "Normal", 1250, Passive.ReducedHandBonus), 1),
            new(new("Crystal Golem", "Normal", 1250, Passive.ReducedCardPoints), 0),
            new(new("Blood Knight", "Elite", 1550, Passive.HighHealthResistance), 2),
            new(new("Dark Sorcerer", "Elite", 1550, Passive.RepeatMultiplierPenalty), 1),
            new(new("Lich King", "Boss", 2000, Passive.MultiplierResistance), 2)
        },
        new Encounter[]
        {
            new(new("Void Stalker", "Normal", 2400, Passive.FlushResistance), 2),
            new(new("Abyssal Imp", "Normal", 2400, Passive.TwoFewerDiscards), 1),
            new(new("Nightmare", "Normal", 3000, Passive.BeforeDiscardResistance), 2),
            new(new("Soul Eater", "Normal", 3000, Passive.ShortHandResistance), 2),
            new(new("Hellhound", "Normal", 3000, Passive.LastPlayResistance), 0),
            new(new("Infernal Dragon", "Elite", 3600, Passive.GreaterDamageResistance), 0),
            new(new("Fallen Angel", "Elite", 3800, Passive.HighHealthMultiplierPenalty), 1),
            new(new("Void Sovereign", "Boss", 5000, Passive.VoidPhases), 2)
        }
    };

    // Preserve encounters already selected in saves written before the roster expansion.
    private static readonly Encounter[][] LegacyWorlds =
    {
        ExpandWorld(new Encounter[]
        {
            new(new("Slime", "Normal", 300, Passive.DamageResistance), 0),
            new(new("Goblin", "Normal", 500, Passive.FewerDiscards), 1),
            new(new("Goblin", "Elite", 650, Passive.FewerDiscards), 1),
            new(new("Skeleton King", "Boss", 800, Passive.LowerMultiplier), 2)
        }),
        ExpandWorld(new Encounter[]
        {
            new(new("Slime", "Normal", 1000, Passive.DamageResistance), 0),
            new(new("Goblin", "Normal", 1250, Passive.FewerDiscards), 1),
            new(new("Slime", "Elite", 1600, Passive.DamageResistance), 0),
            new(new("Skeleton King", "Boss", 2000, Passive.LowerMultiplier), 2)
        }),
        ExpandWorld(new Encounter[]
        {
            new(new("Goblin", "Normal", 2500, Passive.FewerDiscards), 1),
            new(new("Slime", "Normal", 3200, Passive.DamageResistance), 0),
            new(new("Goblin", "Elite", 4000, Passive.FewerDiscards), 1),
            new(new("Skeleton King", "Boss", 5000, Passive.LowerMultiplier), 2)
        })
    };

    private static Encounter Alternative(Encounter original) =>
        original.Opponent.Name == "Slime"
            ? new(new("Goblin", original.Opponent.Category, original.Opponent.MaxHp, Passive.FewerDiscards), 1)
            : new(new("Slime", original.Opponent.Category, original.Opponent.MaxHp, Passive.DamageResistance), 0);

    private static Encounter[] ExpandWorld(Encounter[] original) => new[]
    {
        original[0], Alternative(original[0]),
        Alternative(original[1]), original[1], Alternative(original[1]),
        original[2], Alternative(original[2]), original[3]
    };

    public static int WorldCount => Worlds.Length;
    public static int BattleCount => WorldCount * BattlesPerWorld;
    public static int WorldNumber(int battle) => (battle - 1) / BattlesPerWorld + 1;
    public static int BattleInWorld(int battle) => (battle - 1) % BattlesPerWorld + 1;

    public static int StageOf(int node) => Stages[node];
    public static string WorldName(int world) => WorldNames[world - 1];
    public static int DefaultNodeAt(int battle) => DefaultNodes[BattleInWorld(battle) - 1];
    public static Encounter EncounterAt(int world, int node) => Worlds[world - 1][node];
    internal static Encounter LegacyEncounterAt(int world, int node) => LegacyWorlds[world - 1][node];
    internal static Encounter PreBalanceEncounterAt(int world, int node)
    {
        var encounter = EncounterAt(world, node);
        int originalHp = LegacyEncounterAt(world, node).Opponent.MaxHp;
        return encounter with { Opponent = encounter.Opponent with { MaxHp = originalHp } };
    }
    public static IReadOnlyList<int> ConnectionsFrom(int node) => Connections[node];
    public static IReadOnlyList<int> AvailableNodes(int battle, int previousNode) =>
        BattleInWorld(battle) == 1 ? StartNodes : ConnectionsFrom(previousNode);

    public static Enemy OpponentAt(int battle) => EncounterAt(WorldNumber(battle), DefaultNodeAt(battle)).Opponent;
    public static int PortraitAt(int battle) => EncounterAt(WorldNumber(battle), DefaultNodeAt(battle)).Portrait;
}
