using System;
using System.Collections.Generic;
using System.Linq;

public enum CampaignMode { Classic, Procedural, Endless }

public static class ProceduralCampaign
{
    public const int LegacyVersion = 1;
    public const int RosterVersion = 2;
    public const int BiomeVersion = 3;
    public const int Version = BiomeVersion;

    public sealed record EnemyModel(string Name, int Portrait);
    public sealed record Biome(string Name, string Affinity, EnemyModel[] Normal, EnemyModel[] Elite, EnemyModel[] Boss);
    public sealed record World(string Name, Campaign.Encounter[] Encounters, int[][] Connections);

    // The first two normals and first elite/boss of each biome are the frozen version-1 roster.
    private static readonly Biome[][] Biomes =
    {
        new Biome[]
        {
            new("Fallen Kingdom", "Royal", new EnemyModel[] { new("Bandit", 1), new("Skeleton", 2), new("Archer", 1), new("Revenant", 2) }, new EnemyModel[] { new("Crypt Guardian", 2), new("Executioner", 1) }, new EnemyModel[] { new("Skeleton King", 2), new("Undead Emperor", 2) }),
            new("Enchanted Forest", "Wild", new EnemyModel[] { new("Wolf", 0), new("Sprite", 1), new("Dryad", 1), new("Venom Spider", 0) }, new EnemyModel[] { new("Treant", 0), new("Elder Treant", 0) }, new EnemyModel[] { new("Dragon", 0), new("Chimera", 0) }),
            new("Cursed Swamp", "Cursed", new EnemyModel[] { new("Slime", 0), new("Goblin", 1), new("Leech", 0), new("Lizardman", 1) }, new EnemyModel[] { new("Troll", 1), new("Plague Beast", 0) }, new EnemyModel[] { new("Hydra", 0), new("Swamp Tyrant", 1) }),
            new("Forgotten Ruins", "Ancient", new EnemyModel[] { new("Scarab", 0), new("Golem", 0), new("Gargoyle", 0), new("Living Armor", 2) }, new EnemyModel[] { new("Rune Keeper", 2), new("Obsidian Sentinel", 2) }, new EnemyModel[] { new("Titan", 0), new("Ancient Sphinx", 0) })
        },
        new Biome[]
        {
            new("Arcane Citadel", "Arcane", new EnemyModel[] { new("Wraith", 2), new("Hex Witch", 1), new("Apprentice", 1), new("Construct", 0) }, new EnemyModel[] { new("Spell Knight", 2), new("Battle Mage", 1) }, new EnemyModel[] { new("Archmage", 1), new("Arcane Emperor", 1) }),
            new("Frozen Fortress", "Frost", new EnemyModel[] { new("Elemental", 0), new("Marauder", 1), new("Frost Bear", 0), new("Ice Wraith", 2) }, new EnemyModel[] { new("Giant", 1), new("Yeti", 0) }, new EnemyModel[] { new("Queen", 1), new("Winter Dragon", 0) }),
            new("Crystal Caverns", "Crystal", new EnemyModel[] { new("Sentinel", 2), new("Basilisk", 0), new("Crystal Bat", 0), new("Shardling", 0) }, new EnemyModel[] { new("Prism Guardian", 0), new("Amethyst Guardian", 2) }, new EnemyModel[] { new("Colossus", 0), new("Emerald Titan", 0) }),
            new("Ancient Desert", "Dune", new EnemyModel[] { new("Mummy", 2), new("Scorpion", 0), new("Sand Worm", 0), new("Jackal", 0) }, new EnemyModel[] { new("Djinn", 1), new("Anubian Guardian", 2) }, new EnemyModel[] { new("Pharaoh", 2), new("Sun Pharaoh", 2) })
        },
        new Biome[]
        {
            new("The Abyss", "Abyssal", new EnemyModel[] { new("Stalker", 2), new("Imp", 1), new("Voidling", 0), new("Dread Hound", 0) }, new EnemyModel[] { new("Soul Eater", 2), new("Abyssal Reaper", 2) }, new EnemyModel[] { new("Void Sovereign", 2), new("Leviathan", 0) }),
            new("Infernal Domain", "Infernal", new EnemyModel[] { new("Hellhound", 0), new("Fiend", 1), new("Hellspawn", 1), new("Magma Elemental", 0) }, new EnemyModel[] { new("Demon Knight", 2), new("Infernal Champion", 1) }, new EnemyModel[] { new("Archdragon", 0), new("Demon Emperor", 1) }),
            new("Shadow Realm", "Shadow", new EnemyModel[] { new("Phantom", 2), new("Nightmare", 0), new("Specter", 2), new("Dark Assassin", 1) }, new EnemyModel[] { new("Shade Hunter", 1), new("Shadow Knight", 2) }, new EnemyModel[] { new("Lich Overlord", 2), new("Nightmare King", 2) }),
            new("Celestial Void", "Astral", new EnemyModel[] { new("Star Wisp", 0), new("Watcher", 1), new("Star Guardian", 2), new("Moon Spirit", 2) }, new EnemyModel[] { new("Fallen Angel", 1), new("Celestial Sentinel", 2) }, new EnemyModel[] { new("Seraph", 1), new("Cosmic Deity", 2) })
        }
    };

    // The new biomes reuse the established group roster. Their local selections and affinities
    // change the opening encounters without adding duplicate enemy-model identities.
    private static readonly Biome[][] ExpandedBiomes =
    {
        Extend(Biomes[0], ("Mystic Meadow", "Meadow", 1, 0), ("Sunken Village", "Sunken", 2, 0),
            ("Moonlit Woods", "Moonlit", 1, 2), ("Old Mine", "Mineral", 3, 0)),
        Extend(Biomes[1], ("Thunder Peaks", "Thunder", 1, 2), ("Haunted Library", "Haunted", 0, 1),
            ("Ember Wasteland", "Ember", 3, 2), ("Sunken Temple", "Tidal", 3, 0)),
        Extend(Biomes[2], ("Crimson Realm", "Crimson", 1, 0), ("Astral Ruins", "Stellar", 3, 2),
            ("Eternal Night", "Nocturnal", 2, 0), ("Chaos Nexus", "Chaotic", 0, 3))
    };

    private static Biome[] Extend(Biome[] group, params (string Name, string Affinity, int First, int Second)[] definitions) =>
        group.Concat(definitions.Select(definition =>
        {
            var first = group[definition.First];
            var second = group[definition.Second];
            return new Biome(definition.Name, definition.Affinity,
                first.Normal.Take(2).Concat(second.Normal.Skip(2)).ToArray(),
                new[] { first.Elite[0], second.Elite[1] }, new[] { first.Boss[0], second.Boss[1] });
        })).ToArray();

    public static IEnumerable<(int Group, Biome Biome)> BiomeDefinitions => ExpandedBiomes.SelectMany((group, index) => group.Select(biome => (index + 1, biome)));

    public static IEnumerable<string> BiomeNames => ExpandedBiomes.SelectMany(group => group).Select(biome => biome.Name);
    public static IEnumerable<string> EnemyModelNames => Biomes.SelectMany(group => group)
        .SelectMany(biome => biome.Normal.Concat(biome.Elite).Concat(biome.Boss)).Select(model => model.Name);

    public static World Generate(Guid seed, int world, bool endless = false, int version = Version)
    {
        if (!IsSupportedVersion(version) || seed == Guid.Empty || world < 1 || (!endless && world > Campaign.WorldCount))
            throw new ArgumentException("Invalid procedural world.");
        var random = new Random(BitConverter.ToInt32(EquipmentCatalog.StableId($"{seed:N}:procedural-v{version}:{world}").ToByteArray(), 0));
        var catalog = version >= BiomeVersion ? ExpandedBiomes : Biomes;
        Biome[] group;
        Biome biome;
        int passiveWorld;
        if (world <= Campaign.WorldCount)
        {
            group = catalog[world - 1];
            biome = group[random.Next(group.Length)];
            passiveWorld = world;
        }
        else
        {
            int perGroup = catalog[0].Length;
            int biomeIndex = random.Next(catalog.Length * perGroup);
            passiveWorld = biomeIndex / perGroup + 1;
            group = catalog[passiveWorld - 1];
            biome = group[biomeIndex % perGroup];
        }
        var encounters = GenerateEncounters(EndlessCampaign.RewardWorld(world), passiveWorld, group, biome, random, version);
        var connections = GenerateConnections(random);
        return new World(biome.Name, encounters, connections);
    }

    public static bool IsSupportedVersion(int version) => version is LegacyVersion or RosterVersion or Version;

    public static string FormatSeed(Guid seed, int version) => $"v{version}:{seed:N}";

    public static bool TryParseSeed(string text, out Guid seed, out int version)
    {
        seed = Guid.Empty;
        version = LegacyVersion;
        string[] parts = (text ?? "").Trim().Split(':');
        if (parts.Length == 2)
        {
            if (!parts[0].StartsWith("v", StringComparison.OrdinalIgnoreCase) ||
                !int.TryParse(parts[0][1..], out version) || !IsSupportedVersion(version)) return false;
        }
        else if (parts.Length != 1) return false;
        return Guid.TryParse(parts[^1], out seed) && seed != Guid.Empty;
    }

    public static Passive[] PassivesFor(int group, string category, int version = Version)
    {
        int start = category switch { "Normal" => 0, "Elite" => 5, "Boss" => 5, _ => throw new ArgumentException("Invalid enemy category.") };
        int count = category switch { "Normal" => 5, "Elite" => 2, _ => 3 };
        var legacy = Enumerable.Range(start, count).Select(node => Campaign.EncounterAt(group, node).Opponent.Ability);
        if (version == LegacyVersion) return legacy.ToArray();
        Passive[] expansion = (group, category) switch
        {
            (1, "Normal") => new[] { Passive.PairWard, Passive.TwoPairWard, Passive.PrecisionWard },
            (2, "Normal") => new[] { Passive.TripleWard, Passive.StraightWard, Passive.CrowdedDefense },
            (3, "Normal") => new[] { Passive.LateDefense, Passive.DiscardPressure },
            (1, "Elite") => new[] { Passive.AlternatingShield, Passive.FullHouseWard, Passive.LastStandGuard },
            (2, "Elite") => new[] { Passive.DiscardRetaliation, Passive.MultiplierLock, Passive.OpeningWall },
            (3, "Elite") => new[] { Passive.DiminishingReturns, Passive.RoyalDefense },
            (1, "Boss") => new[] { Passive.TwinGuard, Passive.ChronoLock, Passive.EnduranceTyrant },
            (2, "Boss") => new[] { Passive.BloodFury, Passive.ArcaneInversion, Passive.AdaptiveArmor },
            (3, "Boss") => new[] { Passive.TriplePhase, Passive.FortifiedCrown },
            _ => throw new ArgumentException("Invalid progression group.")
        };
        return legacy.Concat(expansion).ToArray();
    }

    private static Campaign.Encounter[] GenerateEncounters(int world, int passiveWorld, Biome[] group, Biome biome, Random random, int version)
    {
        EnemyModel[] normal;
        EnemyModel[] elite;
        EnemyModel[] bosses;
        if (version == LegacyVersion)
        {
            // Keep the original ordering and random calls for previously shared seeds and saves.
            normal = Shuffled(biome.Normal.Take(2), random)
                .Concat(Shuffled(group.Where(entry => entry != biome).SelectMany(entry => entry.Normal.Take(2)), random)).ToArray();
            elite = new[] { biome.Elite[0] }
                .Concat(Shuffled(group.Where(entry => entry != biome).Select(entry => entry.Elite[0]), random)).ToArray();
            if (random.Next(2) == 0) (elite[0], elite[1]) = (elite[1], elite[0]);
            bosses = group.Select(entry => entry.Boss[0]).ToArray();
        }
        else
        {
            var local = Shuffled(biome.Normal, random).Take(2).ToArray();
            normal = local.Concat(Shuffled(group.SelectMany(entry => entry.Normal).Distinct().Except(local), random)).ToArray();
            var localElite = biome.Elite[random.Next(biome.Elite.Length)];
            var otherElite = Shuffled(group.SelectMany(entry => entry.Elite).Distinct().Where(model => model != localElite), random)[0];
            elite = new[] { localElite, otherElite };
            if (random.Next(2) == 0) (elite[0], elite[1]) = (elite[1], elite[0]);
            bosses = group.SelectMany(entry => entry.Boss).Distinct().ToArray();
        }
        var encounters = new Campaign.Encounter[Campaign.NodesPerWorld];
        for (int node = 0; node < encounters.Length; node++)
        {
            var baseline = Campaign.EncounterAt(world, node).Opponent;
            var model = node < 5 ? normal[node] : node < 7 ? elite[node - 5] : bosses[random.Next(bosses.Length)];
            var passives = PassivesFor(passiveWorld, baseline.Category, version);
            Passive ability = passives[random.Next(passives.Length)];
            int hp = node == 7 ? baseline.MaxHp :
                (int)Math.Round(baseline.MaxHp * (100 + random.Next(-10, 11)) / 100m, MidpointRounding.AwayFromZero);
            string name = model.Name.StartsWith(biome.Affinity + " ", StringComparison.Ordinal) ? model.Name : $"{biome.Affinity} {model.Name}";
            encounters[node] = new(new Enemy(name, baseline.Category, hp, ability) { ModelName = model.Name }, model.Portrait);
        }
        return encounters;
    }

    private static int[][] GenerateConnections(Random random)
    {
        var middle = Shuffled(new[] { 2, 3, 4 }, random);
        var late = Shuffled(new[] { 5, 6 }, random);
        // Both start nodes branch, every middle node is reachable, and both elites lead to the boss.
        var edges = new int[][]
        {
            new[] { middle[0], middle[1] }, new[] { middle[1], middle[2] },
            null, null, null, new[] { 7 }, new[] { 7 }, Array.Empty<int>()
        };
        edges[middle[0]] = random.Next(2) == 0 ? new[] { late[0] } : late.ToArray();
        edges[middle[1]] = late.ToArray();
        edges[middle[2]] = random.Next(2) == 0 ? new[] { late[1] } : late.ToArray();
        return edges;
    }

    private static T[] Shuffled<T>(IEnumerable<T> source, Random random)
    {
        var values = source.ToArray();
        for (int i = values.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (values[i], values[j]) = (values[j], values[i]);
        }
        return values;
    }
}
