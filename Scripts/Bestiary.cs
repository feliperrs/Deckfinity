using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Serialization;

public enum BestiaryDiscovery { Undiscovered, Encountered, Defeated }
public enum BestiaryOutcome { Pending, Defeated, Lost }

public sealed record BestiaryEnemy(string Id, string Name, string Category, int Portrait, int Group, bool Classic,
    int MinimumHp, int MaximumHp, string[] Biomes, Passive[] Passives)
{
    public bool Supports(CampaignMode mode) => Classic == (mode == CampaignMode.Classic);
}

public sealed record BestiaryBiome(string Name, int Group, string Affinity, string[] EnemyIds)
{
    public CampaignEventKind[] Events => CampaignEvents.WorldPool(Group, CampaignEvents.Version);
}

public static class BestiaryCatalog
{
    public static readonly IReadOnlyList<BestiaryEnemy> Enemies = BuildEnemies();
    public static readonly IReadOnlyList<BestiaryBiome> Biomes = BuildBiomes();

    private static readonly Dictionary<string, BestiaryEnemy> ById = Enemies.ToDictionary(enemy => enemy.Id);

    private static BestiaryEnemy[] BuildEnemies()
    {
        var entries = new List<BestiaryEnemy>();
        for (int group = 1; group <= Campaign.WorldCount; group++)
        {
            string biome = ProceduralCampaign.BiomeDefinitions.First(entry => entry.Group == group).Biome.Name;
            for (int node = 0; node < Campaign.NodesPerWorld; node++)
            {
                var encounter = Campaign.EncounterAt(group, node);
                var enemy = encounter.Opponent;
                entries.Add(new($"classic:{enemy.Name}", enemy.Name, enemy.Category, encounter.Portrait, group, true,
                    enemy.MaxHp, enemy.MaxHp, new[] { biome }, new[] { enemy.Ability }));
            }
            var definitions = ProceduralCampaign.BiomeDefinitions.Where(entry => entry.Group == group).Select(entry => entry.Biome).ToArray();
            foreach (var normal in definitions.SelectMany(definition => definition.Normal).DistinctBy(model => model.Name))
                AddModel(normal, "Normal", 0, 5);
            foreach (var elite in definitions.SelectMany(definition => definition.Elite).DistinctBy(model => model.Name))
                AddModel(elite, "Elite", 5, 2);
            foreach (var boss in definitions.SelectMany(definition => definition.Boss).DistinctBy(model => model.Name))
                AddModel(boss, "Boss", 7, 1);

            void AddModel(ProceduralCampaign.EnemyModel model, string category, int start, int count)
            {
                var templates = Enumerable.Range(start, count).Select(node => Campaign.EncounterAt(group, node).Opponent).ToArray();
                int minimum = templates.Min(enemy => enemy.MaxHp);
                int maximum = templates.Max(enemy => enemy.MaxHp);
                if (category != "Boss")
                {
                    minimum = (int)Math.Round(minimum * 0.9m, MidpointRounding.AwayFromZero);
                    maximum = (int)Math.Round(maximum * 1.1m, MidpointRounding.AwayFromZero);
                }
                Passive[] passives = ProceduralCampaign.PassivesFor(group, category).Distinct().ToArray();
                entries.Add(new($"model:{model.Name}", model.Name, category, model.Portrait, group, false,
                    minimum, maximum, definitions.Select(biome => biome.Name).ToArray(), passives));
            }
        }
        return entries.ToArray();
    }

    private static BestiaryBiome[] BuildBiomes() => ProceduralCampaign.BiomeDefinitions.Select(entry =>
        new BestiaryBiome(entry.Biome.Name, entry.Group, entry.Biome.Affinity,
            Enemies.Where(enemy => enemy.Biomes.Contains(entry.Biome.Name)).Select(enemy => enemy.Id).ToArray())).ToArray();

    public static BestiaryEnemy Find(string id) => id == null ? null : ById.GetValueOrDefault(id);

    public static BestiaryEnemy Resolve(CampaignMode mode, Enemy enemy)
    {
        string id = mode == CampaignMode.Classic ? $"classic:{enemy.Name}" : $"model:{enemy.ModelName}";
        return Find(id);
    }

    public static string CanonicalBiome(string name, CampaignMode mode, int world)
    {
        if (mode == CampaignMode.Classic)
            return Biomes.FirstOrDefault(biome => biome.Group == world)?.Name ?? name;
        return name;
    }

    public static string VariantName(BestiaryEnemy enemy, BestiaryBiome biome) =>
        enemy.Classic || enemy.Name.StartsWith(biome.Affinity + " ", StringComparison.Ordinal)
            ? enemy.Name : $"{biome.Affinity} {enemy.Name}";

    public static string PassiveName(Passive passive) =>
        System.Text.RegularExpressions.Regex.Replace(passive.ToString(), "(?<!^)[A-Z]", " $0");

    public static string PassiveDescription(Passive passive) =>
        new Enemy("", "Normal", 1, passive).Description;
}

// A battle ID is the actual run battle number. The record is committed at battle entry,
// updated by real attacks and resolved once. HP and damage are lossless even in Endless.
public sealed record BestiaryEncounter(int Battle, int World, string CatalogId, string Biome, string Name,
    string Category, Passive Passive, int Portrait,
    [property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger Health,
    [property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger BestHit = default,
    BestiaryOutcome Outcome = BestiaryOutcome.Pending)
{
    public bool IsValid(CampaignMode mode)
    {
        var entry = BestiaryCatalog.Find(CatalogId);
        var biome = BestiaryCatalog.Biomes.FirstOrDefault(value => value.Name == Biome);
        if (Battle <= 0 || World != Campaign.WorldNumber(Battle) || entry == null || !entry.Supports(mode) ||
            biome == null || (!Enum.IsDefined(Passive)) || Portrait < 0 || Portrait >= Campaign.PortraitCount ||
            Health <= 0 || BestHit < 0 || !Enum.IsDefined(Outcome) ||
            (mode != CampaignMode.Endless && World > Campaign.WorldCount)) return false;
        if (entry.Classic)
        {
            if (Biome != BestiaryCatalog.CanonicalBiome(Campaign.WorldName(World), mode, World) || Name != entry.Name)
                return false;
            // Older Classic saves can contain the original alternative encounters.
            // The actual stage and either historical or current template must still agree.
            return Enumerable.Range(0, Campaign.NodesPerWorld).Where(node => Campaign.StageOf(node) == Campaign.BattleInWorld(Battle))
                .SelectMany(node => new[] { Campaign.EncounterAt(World, node), Campaign.LegacyEncounterAt(World, node) })
                .Any(template => template.Opponent.Name == Name && template.Opponent.Category == Category &&
                    template.Opponent.Ability == Passive && template.Portrait == Portrait);
        }
        return (World > Campaign.WorldCount || biome.Group == World) && entry.Biomes.Contains(Biome) &&
            Name == BestiaryCatalog.VariantName(entry, biome) && Category == entry.Category &&
            Portrait == entry.Portrait && entry.Passives.Contains(Passive) &&
            (Campaign.BattleInWorld(Battle) == 4 ? Category == "Boss" :
                Campaign.BattleInWorld(Battle) == 3 ? Category == "Elite" : Category == "Normal");
    }

    public bool CanUpdateTo(BestiaryEncounter next) =>
        next != null && this with { BestHit = next.BestHit, Outcome = next.Outcome } == next &&
        next.BestHit >= BestHit && (Outcome == BestiaryOutcome.Pending || Outcome == next.Outcome && next.BestHit == BestHit);
}

public sealed class BestiaryVariant
{
    public string Name { get; }
    public string Biome { get; }
    public string Category { get; }
    public Passive Passive { get; }
    public int Portrait { get; }
    public BigInteger Encounters { get; private set; }
    public BigInteger Wins { get; private set; }
    public BigInteger Losses { get; private set; }
    public BigInteger HighestHp { get; private set; }
    public BigInteger BestHit { get; private set; }
    public int HighestDifficultyWon { get; private set; }
    public HashSet<CampaignMode> Modes { get; } = new();
    public BestiaryVariant(BestiaryEncounter encounter)
    {
        Name = encounter.Name; Biome = encounter.Biome; Category = encounter.Category;
        Passive = encounter.Passive; Portrait = encounter.Portrait;
    }
    public void Add(BestiaryEncounter encounter, RunStatistics run)
    {
        Encounters++;
        if (encounter.Outcome == BestiaryOutcome.Defeated)
        {
            Wins++;
            HighestDifficultyWon = Math.Max(HighestDifficultyWon, run.Difficulty);
        }
        if (encounter.Outcome == BestiaryOutcome.Lost) Losses++;
        HighestHp = BigInteger.Max(HighestHp, encounter.Health);
        BestHit = BigInteger.Max(BestHit, encounter.BestHit);
        Modes.Add(run.Mode);
    }
}

public sealed class BestiaryProgress
{
    public BestiaryEnemy Enemy { get; }
    public BigInteger Encounters { get; private set; }
    public BigInteger Wins { get; private set; }
    public BigInteger Losses { get; private set; }
    public BigInteger DetailedEncounters { get; private set; }
    public BigInteger HighestHp { get; private set; }
    public BigInteger BestHit { get; private set; }
    public int HighestDifficultyWon { get; private set; }
    public HashSet<DeckKind> Decks { get; } = new();
    public HashSet<CampaignMode> Modes { get; } = new();
    public HashSet<string> HistoricalNames { get; } = new();
    public Dictionary<(string Name, string Biome, string Category, Passive Passive), BestiaryVariant> Variants { get; } = new();
    public BestiaryDiscovery Discovery => Wins > 0 ? BestiaryDiscovery.Defeated :
        Encounters > 0 || Losses > 0 ? BestiaryDiscovery.Encountered : BestiaryDiscovery.Undiscovered;
    public BestiaryProgress(BestiaryEnemy enemy) => Enemy = enemy;

    public void Add(RunStatistics run, IReadOnlyList<BestiaryEncounter> sightings)
    {
        string rowKey = StatisticsBook.Key("Enemy models", Enemy.Name);
        if (!run.Book.Rows.TryGetValue(rowKey, out var row) && Enemy.Classic)
            run.Book.Rows.TryGetValue(StatisticsBook.Key("Enemies", Enemy.Name), out row);
        BigInteger encountered = BigInteger.Max(row?.Get("Used") ?? 0, sightings.Count);
        BigInteger won = BigInteger.Max(row?.Get("Defeated") ?? 0, sightings.Count(s => s.Outcome == BestiaryOutcome.Defeated));
        BigInteger lost = BigInteger.Max(row?.Get("Defeats received") ?? 0, sightings.Count(s => s.Outcome == BestiaryOutcome.Lost));
        encountered = BigInteger.Max(encountered, won + lost);
        if (encountered == 0) return;
        Encounters += encountered;
        Wins += won; Losses += lost;
        DetailedEncounters += sightings.Count;
        if (won > 0) HighestDifficultyWon = Math.Max(HighestDifficultyWon, run.Difficulty);
        Decks.Add(run.Deck); Modes.Add(run.Mode);
        foreach (var sight in sightings)
        {
            HighestHp = BigInteger.Max(HighestHp, sight.Health);
            BestHit = BigInteger.Max(BestHit, sight.BestHit);
            var key = (sight.Name, sight.Biome, sight.Category, sight.Passive);
            if (!Variants.TryGetValue(key, out var variant)) Variants.Add(key, variant = new BestiaryVariant(sight));
            variant.Add(sight, run);
        }
        if (Enemy.Classic) HistoricalNames.Add(Enemy.Name);
        else
            foreach (var biome in BestiaryCatalog.Biomes.Where(b => Enemy.Biomes.Contains(b.Name)))
            {
                string name = BestiaryCatalog.VariantName(Enemy, biome);
                if (run.Book.Rows.TryGetValue(StatisticsBook.Key("Enemies", name), out var old) && old.Get("Used") > 0)
                    HistoricalNames.Add(name);
            }
    }
}

public sealed class BestiaryBiomeProgress
{
    public BestiaryBiome Biome { get; }
    public BigInteger Visits { get; private set; }
    public BigInteger Completed { get; private set; }
    public int BestEndlessWorld { get; private set; }
    public int BestEndlessCleared { get; private set; }
    public HashSet<string> FoundModels { get; } = new();
    public BestiaryBiomeProgress(BestiaryBiome biome) => Biome = biome;

    public void Add(RunStatistics run)
    {
        string historicalName = run.Mode == CampaignMode.Classic ? Campaign.WorldName(Biome.Group) : Biome.Name;
        StatisticRow row = null;
        if (run.Mode != CampaignMode.Classic || Biome.Name == BestiaryCatalog.CanonicalBiome(historicalName, run.Mode, Biome.Group))
            run.Book.Rows.TryGetValue(StatisticsBook.Key("Biomes", historicalName), out row);
        var sightings = run.BestiaryEncounters.Values.Where(s => s.Biome == Biome.Name).ToArray();
        int visits = sightings.Select(s => s.World).Distinct().Count();
        int cleared = sightings.Count(s => s.Category == "Boss" && s.Outcome == BestiaryOutcome.Defeated);
        BigInteger completed = BigInteger.Max(row?.Get("Completed") ?? 0, cleared);
        BigInteger entered = BigInteger.Max(row?.Get("Worlds entered") ?? 0, visits);
        if (row?.Get("Used") > 0) entered = BigInteger.Max(1, entered);
        Visits += BigInteger.Max(entered, completed);
        Completed += completed;
        foreach (var sight in sightings) FoundModels.Add(sight.CatalogId);
        foreach (string id in Biome.EnemyIds)
        {
            var enemy = BestiaryCatalog.Find(id);
            if (!enemy.Supports(run.Mode)) continue;
            string variant = BestiaryCatalog.VariantName(enemy, Biome);
            if (run.Book.Rows.TryGetValue(StatisticsBook.Key("Enemies", variant), out var history) && history.Get("Used") > 0)
                FoundModels.Add(id);
        }
        if (run.Mode == CampaignMode.Endless)
        {
            BestEndlessWorld = Math.Max(BestEndlessWorld, sightings.Select(s => s.World).DefaultIfEmpty(0).Max());
            BestEndlessCleared = Math.Max(BestEndlessCleared,
                sightings.Where(s => s.Category == "Boss" && s.Outcome == BestiaryOutcome.Defeated).Select(s => s.World).DefaultIfEmpty(0).Max());
        }
    }
}

public sealed class BestiaryIndex
{
    public IReadOnlyDictionary<string, BestiaryProgress> Enemies { get; }
    public IReadOnlyDictionary<string, BestiaryBiomeProgress> Biomes { get; }
    public Dictionary<Passive, BigInteger> PassiveEncounters { get; } = new();
    public Dictionary<Passive, BigInteger> PassiveVictories { get; } = new();

    public BestiaryIndex(IEnumerable<RunStatistics> runs)
    {
        Enemies = BestiaryCatalog.Enemies.ToDictionary(enemy => enemy.Id, enemy => new BestiaryProgress(enemy));
        Biomes = BestiaryCatalog.Biomes.ToDictionary(biome => biome.Name, biome => new BestiaryBiomeProgress(biome));
        foreach (var run in runs)
        {
            var sightings = run.BestiaryEncounters.Values.ToLookup(s => s.CatalogId);
            foreach (var progress in Enemies.Values.Where(progress => progress.Enemy.Supports(run.Mode)))
                progress.Add(run, sightings[progress.Enemy.Id].ToArray());
            foreach (var biome in Biomes.Values) biome.Add(run);
            foreach (var passive in Enum.GetValues<Passive>())
            {
                run.Book.Rows.TryGetValue(StatisticsBook.Key("Enemy passives", passive.ToString()), out var row);
                var observed = run.BestiaryEncounters.Values.Where(s => s.Passive == passive).ToArray();
                PassiveEncounters[passive] = PassiveEncounters.GetValueOrDefault(passive) + BigInteger.Max(row?.Get("Used") ?? 0, observed.Length);
                PassiveVictories[passive] = PassiveVictories.GetValueOrDefault(passive) + BigInteger.Max(row?.Get("Defeated") ?? 0, observed.Count(s => s.Outcome == BestiaryOutcome.Defeated));
            }
        }
    }
}
