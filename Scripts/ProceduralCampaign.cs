using System;
using System.Collections.Generic;
using System.Linq;

public enum CampaignMode { Classic, Procedural, Endless }

public static class ProceduralCampaign
{
    public const int Version = 1;

    public sealed record EnemyModel(string Name, int Portrait);
    public sealed record Biome(string Name, string Affinity, EnemyModel[] Normal, EnemyModel Elite, EnemyModel Boss);
    public sealed record World(string Name, Campaign.Encounter[] Encounters, int[][] Connections);

    // Each progression group supplies eight normal, four elite and four boss models.
    private static readonly Biome[][] Biomes =
    {
        new Biome[]
        {
            new("Fallen Kingdom", "Royal", new EnemyModel[] { new("Bandit", 1), new("Skeleton", 2) }, new("Crypt Guardian", 2), new("Skeleton King", 2)),
            new("Enchanted Forest", "Wild", new EnemyModel[] { new("Wolf", 0), new("Sprite", 1) }, new("Treant", 0), new("Dragon", 0)),
            new("Cursed Swamp", "Cursed", new EnemyModel[] { new("Slime", 0), new("Goblin", 1) }, new("Troll", 1), new("Hydra", 0)),
            new("Forgotten Ruins", "Ancient", new EnemyModel[] { new("Scarab", 0), new("Golem", 0) }, new("Rune Keeper", 2), new("Titan", 0))
        },
        new Biome[]
        {
            new("Arcane Citadel", "Arcane", new EnemyModel[] { new("Wraith", 2), new("Hex Witch", 1) }, new("Spell Knight", 2), new("Archmage", 1)),
            new("Frozen Fortress", "Frost", new EnemyModel[] { new("Elemental", 0), new("Marauder", 1) }, new("Giant", 1), new("Queen", 1)),
            new("Crystal Caverns", "Crystal", new EnemyModel[] { new("Sentinel", 2), new("Basilisk", 0) }, new("Prism Guardian", 0), new("Colossus", 0)),
            new("Ancient Desert", "Dune", new EnemyModel[] { new("Mummy", 2), new("Scorpion", 0) }, new("Djinn", 1), new("Pharaoh", 2))
        },
        new Biome[]
        {
            new("The Abyss", "Abyssal", new EnemyModel[] { new("Stalker", 2), new("Imp", 1) }, new("Soul Eater", 2), new("Void Sovereign", 2)),
            new("Infernal Domain", "Infernal", new EnemyModel[] { new("Hellhound", 0), new("Fiend", 1) }, new("Demon Knight", 2), new("Archdragon", 0)),
            new("Shadow Realm", "Shadow", new EnemyModel[] { new("Phantom", 2), new("Nightmare", 0) }, new("Shade Hunter", 1), new("Lich Overlord", 2)),
            new("Celestial Void", "Astral", new EnemyModel[] { new("Star Wisp", 0), new("Watcher", 1) }, new("Fallen Angel", 1), new("Seraph", 1))
        }
    };

    public static IEnumerable<(int Group, Biome Biome)> BiomeDefinitions => Biomes.SelectMany((group, index) => group.Select(biome => (index + 1, biome)));

    public static IEnumerable<string> BiomeNames => Biomes.SelectMany(group => group).Select(biome => biome.Name);
    public static IEnumerable<string> EnemyModelNames => Biomes.SelectMany(group => group)
        .SelectMany(biome => biome.Normal.Append(biome.Elite).Append(biome.Boss)).Select(model => model.Name);

    public static World Generate(Guid seed, int world, bool endless = false)
    {
        if (seed == Guid.Empty || world < 1 || (!endless && world > Campaign.WorldCount))
            throw new ArgumentException("Invalid procedural world.");
        var random = new Random(BitConverter.ToInt32(EquipmentCatalog.StableId($"{seed:N}:procedural-v{Version}:{world}").ToByteArray(), 0));
        Biome[] group;
        Biome biome;
        int passiveWorld;
        if (world <= Campaign.WorldCount)
        {
            group = Biomes[world - 1];
            biome = group[random.Next(group.Length)];
            passiveWorld = world;
        }
        else
        {
            int biomeIndex = random.Next(12);
            passiveWorld = biomeIndex / 4 + 1;
            group = Biomes[passiveWorld - 1];
            biome = group[biomeIndex % 4];
        }
        var encounters = GenerateEncounters(EndlessCampaign.RewardWorld(world), passiveWorld, group, biome, random);
        var connections = GenerateConnections(random);
        return new World(biome.Name, encounters, connections);
    }

    private static Campaign.Encounter[] GenerateEncounters(int world, int passiveWorld, Biome[] group, Biome biome, Random random)
    {
        var normal = Shuffled(biome.Normal, random)
            .Concat(Shuffled(group.Where(entry => entry != biome).SelectMany(entry => entry.Normal), random)).ToArray();
        var elite = new[] { biome.Elite }
            .Concat(Shuffled(group.Where(entry => entry != biome).Select(entry => entry.Elite), random)).ToArray();
        if (random.Next(2) == 0) (elite[0], elite[1]) = (elite[1], elite[0]);
        var bosses = group.Select(entry => entry.Boss).ToArray();
        var encounters = new Campaign.Encounter[Campaign.NodesPerWorld];
        for (int node = 0; node < encounters.Length; node++)
        {
            var baseline = Campaign.EncounterAt(world, node).Opponent;
            var model = node < 5 ? normal[node] : node < 7 ? elite[node - 5] : bosses[random.Next(bosses.Length)];
            int categoryStart = node < 5 ? 0 : node < 7 ? 5 : 7;
            int categoryCount = node < 5 ? 5 : node < 7 ? 2 : 1;
            // The existing stage-specific passives provide the difficulty budget for each category.
            // Bosses may also inherit elite passives from their progression group.
            Passive ability = Campaign.EncounterAt(passiveWorld, node == 7 ? 5 + random.Next(3) :
                categoryStart + random.Next(categoryCount)).Opponent.Ability;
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
