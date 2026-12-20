using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Serialization;

public enum RunResult { Active, Victory, Defeat, Abandoned }

public sealed record StatisticValue([property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger Value);
public sealed class StatisticRow
{
    [JsonInclude] public string Category { get; private set; }
    [JsonInclude] public string Identity { get; private set; }
    [JsonInclude] public Dictionary<string, StatisticValue> Values { get; private set; } = new();
    [JsonInclude] public int LastBattle { get; private set; }
    public StatisticRow() { }
    public StatisticRow(string category, string identity) { Category = category; Identity = identity; }
    public BigInteger Get(string metric) => Values.TryGetValue(metric, out var value) ? value.Value : 0;
    public void Add(string metric, BigInteger count) { if (count > 0) Values[metric] = new(Get(metric) + count); }
    public void Maximum(string metric, BigInteger count) { if (count > Get(metric)) Values[metric] = new(count); }
    public void VisitBattle(int battle)
    {
        if (battle <= LastBattle) return;
        LastBattle = battle;
        Add("Battles used", 1);
    }
    public bool IsValid() => !string.IsNullOrWhiteSpace(Category) && !string.IsNullOrWhiteSpace(Identity) &&
        LastBattle >= 0 && Values != null && Values.All(pair => !string.IsNullOrWhiteSpace(pair.Key) && pair.Value != null && pair.Value.Value.Sign >= 0);
}

public sealed class StatisticsBook
{
    [JsonInclude] public Dictionary<string, StatisticRow> Rows { get; private set; } = new();
    public static string Key(string category, string identity) => $"{category}|{identity}";
    public StatisticRow At(string category, string identity)
    {
        string key = Key(category, identity);
        if (!Rows.TryGetValue(key, out var row)) Rows.Add(key, row = new(category, identity));
        return row;
    }
    public void Add(string category, string identity, string metric, BigInteger count = default)
        => At(category, identity).Add(metric, count);
    public void Count(string category, string identity, string metric) => Add(category, identity, metric, 1);
    public void Merge(StatisticsBook other, bool countRun = false)
    {
        foreach (var source in other.Rows.Values)
        {
            var row = At(source.Category, source.Identity);
            foreach (var value in source.Values)
                if (value.Key.StartsWith("Best ", StringComparison.Ordinal)) row.Maximum(value.Key, value.Value.Value);
                else row.Add(value.Key, value.Value.Value);
            if (countRun)
            {
                row.Add("Runs recorded", 1);
                if (source.Get("Played") > 0 || source.Get("Used") > 0 || source.Get("Activations") > 0)
                    row.Add("Runs used", 1);
            }
        }
    }
    public bool IsValid() => Rows != null && Rows.All(pair => pair.Value != null && pair.Value.IsValid() &&
        pair.Key == Key(pair.Value.Category, pair.Value.Identity));
}

public sealed class RunStatistics
{
    [JsonInclude] public Guid RunId { get; private set; }
    [JsonInclude] public CampaignMode Mode { get; private set; }
    [JsonInclude] public DeckKind Deck { get; private set; }
    [JsonInclude] public int Difficulty { get; private set; }
    [JsonInclude] public Guid? Seed { get; private set; }
    [JsonInclude] public int GeneratorVersion { get; private set; }
    [JsonIgnore] public int SeedVersion => !Seed.HasValue ? 0 : GeneratorVersion == 0 ? ProceduralCampaign.LegacyVersion : GeneratorVersion;
    [JsonInclude] public DateTimeOffset Started { get; private set; }
    [JsonInclude] public DateTimeOffset Updated { get; private set; }
    [JsonInclude] public RunResult Result { get; private set; }
    [JsonInclude] public bool Partial { get; private set; }
    [JsonInclude] public long Revision { get; private set; }
    [JsonInclude] public long Seconds { get; private set; }
    [JsonInclude] public int WorldReached { get; private set; } = 1;
    [JsonInclude] public int LastStartedBattle { get; private set; }
    [JsonInclude] public int LastResolvedBattle { get; private set; }
    [JsonInclude] public int LastXpBattle { get; private set; }
    [JsonInclude] public StatisticsBook Book { get; private set; } = new();
    [JsonInclude] public Dictionary<string, int> InventoryCounts { get; private set; } = new();
    [JsonInclude] public bool InventoryTracked { get; private set; }
    [JsonInclude] public Dictionary<int, BestiaryEncounter> BestiaryEncounters { get; private set; } = new();
    [JsonInclude] public HashSet<Guid> TrackedFacts { get; private set; } = new();
    [JsonIgnore] public StatisticRow General => Book.At("General", "Campaign");
    public RunStatistics() { }
    public RunStatistics(ScoreChallenge challenge, bool partial)
    {
        RunId = challenge.RunId; Mode = challenge.Mode; Deck = challenge.ActiveDeck.Kind;
        Difficulty = challenge.Difficulty; Seed = challenge.CampaignSeed; GeneratorVersion = challenge.GeneratorVersion; Partial = partial;
        Started = Updated = DateTimeOffset.UtcNow;
        WorldReached = challenge.WorldNumber;
        Count("Decks", Deck.ToString(), "Used");
    }
    public void TrackInventory(Dictionary<string, int> current)
    {
        foreach (var pair in current)
        {
            int previous = InventoryCounts.GetValueOrDefault(pair.Key);
            int increase = pair.Value - previous;
            if (increase <= 0) continue;
            string[] parts = pair.Key.Split('|', 2);
            Add(parts[0], parts[1], InventoryTracked ? "Acquired / applied" : "Starting copies", increase);
        }
        if (!InventoryTracked || !InventoryCounts.OrderBy(p => p.Key).SequenceEqual(current.OrderBy(p => p.Key)))
        {
            InventoryCounts = current;
            InventoryTracked = true;
            Touch();
        }
    }
    public void Touch() { Revision++; Updated = DateTimeOffset.UtcNow; }
    public void Add(string category, string identity, string metric, BigInteger count)
    {
        if (count <= 0 || Result != RunResult.Active && metric != "XP granted" && metric != "XP applied" && metric != "Battle drops") return;
        Book.Add(category, identity, metric, count); Touch();
    }
    public void Count(string category, string identity, string metric) => Add(category, identity, metric, 1);
    public void Use(string category, string identity, int battle)
    {
        if (Result != RunResult.Active) return;
        var row = Book.At(category, identity); row.Add("Used", 1); row.VisitBattle(battle); Touch();
    }
    public void Maximum(string category, string identity, string metric, BigInteger value)
    {
        if (value <= 0) return;
        Book.At(category, identity).Maximum(metric, value); Touch();
    }
    public void AddSeconds(long seconds)
    {
        if (seconds <= 0 || Result != RunResult.Active) return;
        Seconds += seconds; Touch();
    }
    public bool StartBattle(int battle, int world)
    {
        if (battle <= LastStartedBattle || Result != RunResult.Active) return false;
        LastStartedBattle = battle; WorldReached = Math.Max(WorldReached, world);
        Count("General", "Campaign", "Battles encountered"); return true;
    }
    public bool ResolveBattle(int battle, bool won, bool final)
    {
        if (battle <= LastResolvedBattle || Result != RunResult.Active) return false;
        LastResolvedBattle = battle;
        Count("General", "Campaign", won ? "Battles won" : "Battles lost");
        return true;
    }
    public bool ClaimFact(Guid id)
    {
        if (id == Guid.Empty || !TrackedFacts.Add(id)) return false;
        Touch(); return true;
    }
    public bool ObserveEnemy(BestiaryEncounter encounter)
    {
        if (encounter == null || encounter.Battle > LastStartedBattle ||
            (encounter.Outcome != BestiaryOutcome.Pending && encounter.Battle > LastResolvedBattle) || !encounter.IsValid(Mode)) return false;
        if (BestiaryEncounters.TryGetValue(encounter.Battle, out var current) &&
            (!current.CanUpdateTo(encounter) || current == encounter)) return false;
        BestiaryEncounters[encounter.Battle] = encounter;
        Touch(); return true;
    }
    public void RecordEnemyHit(int battle, BigInteger damage)
    {
        if (BestiaryEncounters.TryGetValue(battle, out var encounter) && damage > encounter.BestHit)
            ObserveEnemy(encounter with { BestHit = damage });
    }
    public void ResolveEnemy(int battle, bool won)
    {
        if (BestiaryEncounters.TryGetValue(battle, out var encounter) && encounter.Outcome == BestiaryOutcome.Pending)
            ObserveEnemy(encounter with { Outcome = won ? BestiaryOutcome.Defeated : BestiaryOutcome.Lost });
    }
    public bool BeginExperience(int battle)
    {
        if (battle <= LastXpBattle) return false;
        LastXpBattle = battle; Touch(); return true;
    }
    public void Finish(RunResult result)
    {
        if (Result != RunResult.Active || result == RunResult.Active) return;
        Result = result; Touch();
    }
    public bool IsValid() => RunId != Guid.Empty && Enum.IsDefined(Mode) && Enum.IsDefined(Deck) &&
        CampaignDifficulty.IsValid(Difficulty) && Enum.IsDefined(Result) && (Mode == CampaignMode.Classic ? !Seed.HasValue && GeneratorVersion == 0 : Seed.HasValue && Seed != Guid.Empty && ProceduralCampaign.IsSupportedVersion(SeedVersion)) &&
        Revision >= 0 && Seconds >= 0 && WorldReached >= 1 && LastStartedBattle >= 0 && LastResolvedBattle >= 0 && LastXpBattle >= 0 &&
        Book != null && Book.IsValid() && InventoryCounts != null && InventoryCounts.All(pair => pair.Key.Contains('|') && pair.Value >= 0) &&
        TrackedFacts != null && !TrackedFacts.Contains(Guid.Empty) && BestiaryEncounters != null &&
        BestiaryEncounters.All(pair => pair.Value != null && pair.Key == pair.Value.Battle && pair.Key <= LastStartedBattle &&
            (pair.Value.Outcome == BestiaryOutcome.Pending || pair.Key <= LastResolvedBattle) && pair.Value.IsValid(Mode));
}

public sealed class StatisticsProfile
{
    [JsonInclude] public Dictionary<Guid, RunStatistics> Runs { get; private set; } = new();
    [JsonInclude] public StatisticsBook Career { get; private set; } = new();
    public bool IsValid() => Runs != null && Career != null && Career.IsValid() &&
        Runs.All(entry => entry.Value != null && entry.Key == entry.Value.RunId && entry.Value.IsValid());

    // A run checkpoint is a cumulative snapshot, never a delta. Replaying an older save cannot add it twice.
    public bool Update(RunStatistics run)
    {
        if (run == null || !run.IsValid()) return false;
        if (Runs.TryGetValue(run.RunId, out var current))
        {
            if (current.Revision >= run.Revision || current.Result != RunResult.Active && current.Result != run.Result ||
                current.Mode != run.Mode || current.Deck != run.Deck || current.Difficulty != run.Difficulty ||
                current.Seed != run.Seed || current.SeedVersion != run.SeedVersion || current.Started != run.Started || current.Seconds > run.Seconds ||
                current.LastStartedBattle > run.LastStartedBattle || current.LastResolvedBattle > run.LastResolvedBattle ||
                current.LastXpBattle > run.LastXpBattle || !current.TrackedFacts.IsSubsetOf(run.TrackedFacts) ||
                current.BestiaryEncounters.Any(pair => !run.BestiaryEncounters.TryGetValue(pair.Key, out var next) || !pair.Value.CanUpdateTo(next)) ||
                current.Book.Rows.Any(pair => !run.Book.Rows.TryGetValue(pair.Key, out var row) ||
                    pair.Value.Values.Any(value => row.Get(value.Key) < value.Value.Value)))
                return false;
        }
        Runs[run.RunId] = System.Text.Json.JsonSerializer.Deserialize<RunStatistics>(System.Text.Json.JsonSerializer.Serialize(run));
        return true;
    }
    public bool Abandon(Guid runId)
    {
        if (!Runs.TryGetValue(runId, out var run) || run.Result != RunResult.Active) return false;
        run.Finish(RunResult.Abandoned); return true;
    }
}

public static class StatisticsIdentity
{
    public static string Card(CardIdentity card) => $"{card.Rank} of {card.Suit}";
    public static string Card(Card card) => Card(CardIdentity.Of(card));
    public static string Equipment(EquipmentItem item) => $"{item.Kind} / {item.Rarity}";
    public static string EquipmentInstance(EquipmentKind kind, EquipmentRarity rarity, Guid id) => $"{kind} / {rarity} · {id:N}";
    public static string StoneInstance(StoneKind kind, Guid id) => $"{kind} · {id:N}";
    public static string Display(string category, string identity)
    {
        if (category == "Artifacts" && Enum.TryParse<Artifact>(identity, out var artifact)) return artifact.Info().Name;
        if ((category == "Spells" || category == "Constellations") && Enum.TryParse<Consumable>(identity, out var consumable)) return consumable.DisplayName();
        if (category == "Blessings" && Enum.TryParse<Blessing>(identity, out var blessing)) return blessing.Info().Name;
        if (category == "Forbidden Magic" && Enum.TryParse<ForbiddenMagic>(identity, out var magic)) return magic.DisplayName();
        if (category == "Active skills" && Enum.TryParse<ActiveSkill>(identity, out var skill)) return ActiveSkillTree.Info(skill).Name;
        return identity;
    }
    public static string ConsumableCategory(Consumable item) => item.IsSpell() ? "Spells" : "Constellations";
}
public static class StatisticsScale
{
    public static System.Numerics.BigInteger Hundredths(decimal value) => Scaled(value, 100);
    public static System.Numerics.BigInteger Scaled(decimal value, int scale)
    {
        int[] bits = decimal.GetBits(value);
        System.Numerics.BigInteger magnitude = (uint)bits[0] + ((System.Numerics.BigInteger)(uint)bits[1] << 32) +
            ((System.Numerics.BigInteger)(uint)bits[2] << 64);
        return (bits[3] < 0 ? -magnitude : magnitude) * scale / System.Numerics.BigInteger.Pow(10, (bits[3] >> 16) & 0xff);
    }
}
