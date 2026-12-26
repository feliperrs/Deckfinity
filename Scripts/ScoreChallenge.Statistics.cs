using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] public RunStatistics Statistics { get; private set; }

    public void BeginStatistics(bool partial = false)
    {
        if (Statistics != null) return;
        Statistics = new RunStatistics(this, partial);
        TrackStatisticsInventory();
        if (!partial) return;
        int knownVictories = Reward == null ? Number - 1 : Number;
        for (int battle = 1; battle <= knownVictories; battle++)
        {
            int world = Campaign.WorldNumber(battle);
            var enemy = EncounterAt(battle).Opponent;
            Statistics.StartBattle(battle, world);
            Statistics.ResolveBattle(battle, true, false);
            RecordBestiaryEncounter(battle, BestiaryOutcome.Defeated);
            Statistics.Use("Enemies", enemy.Name, battle);
            Statistics.Use("Enemy models", enemy.ModelName ?? enemy.Name, battle);
            Statistics.Use("Enemy categories", enemy.Category, battle);
            CountStat("Enemies", enemy.Name, "Defeated");
            CountStat("Enemy models", enemy.ModelName ?? enemy.Name, "Defeated");
            CountStat("Enemy categories", enemy.Category, "Defeated");
            if (Campaign.BattleInWorld(battle) == Campaign.BattlesPerWorld)
                CountStat("Biomes", WorldName(world), "Completed");
        }
    }

    private void RecordBestiaryEncounter(int battle, BestiaryOutcome outcome = BestiaryOutcome.Pending)
    {
        if (Statistics == null || Statistics.BestiaryEncounters.ContainsKey(battle)) return;
        int world = Campaign.WorldNumber(battle);
        var encounter = EncounterAt(battle);
        var enemy = encounter.Opponent;
        var entry = BestiaryCatalog.Resolve(Mode, enemy);
        if (entry == null) return;
        string biome = BestiaryCatalog.CanonicalBiome(WorldName(world), Mode, world);
        Statistics.ObserveEnemy(new BestiaryEncounter(battle, world, entry.Id, biome, enemy.Name,
            enemy.Category, enemy.Ability, encounter.Portrait, enemy.Health, Outcome: outcome));
    }

    internal void RecoverBestiaryHistory()
    {
        if (Statistics == null) return;
        int completed = Reward == null ? Number - 1 : Number;
        for (int battle = 1; battle <= Math.Min(completed, Statistics.LastStartedBattle); battle++)
            RecordBestiaryEncounter(battle, BestiaryOutcome.Defeated);
    }

    internal void CountStat(string category, object identity, string metric) =>
        Statistics?.Count(category, identity.ToString(), metric);
    internal void AddStat(string category, object identity, string metric, BigInteger count) =>
        Statistics?.Add(category, identity.ToString(), metric, count);

    internal void CountConsumable(Consumable item, string metric) =>
        CountStat(StatisticsIdentity.ConsumableCategory(item), item, metric);

    internal void RecordBattleStart()
    {
        bool started = Statistics?.StartBattle(Number, WorldNumber) == true;
        RecordBestiaryEncounter(Number);
        if (!started) return;
        if (BlessingPurchased) RecordMagicActivation(MagicCardIdentity.Of(WorldBlessing));
        Statistics.Use("Enemies", Opponent.Name, Number);
        Statistics.Use("Enemy models", Opponent.ModelName ?? Opponent.Name, Number);
        Statistics.Use("Enemy categories", Opponent.Category, Number);
        Statistics.Use("Enemy passives", Opponent.Ability.ToString(), Number);
        Statistics.Use("Biomes", WorldName(WorldNumber), Number);
        if (BattleInWorld == 1) CountStat("Biomes", WorldName(WorldNumber), "Worlds entered");
        Statistics.Use("Decks", ActiveDeck.Kind.ToString(), Number);
        foreach (var slot in Equipment.Entries)
        {
            Statistics.Use("Equipment", StatisticsIdentity.Equipment(slot.Item), Number);
            Statistics.Use("Equipment instances", StatisticsIdentity.EquipmentInstance(slot.Item.Kind, slot.Item.Rarity, slot.Item.Id), Number);
            foreach (var socket in slot.Stones ?? Array.Empty<SocketedStone>())
            {
                Statistics.Use("Stones", socket.Stone.Kind.ToString(), Number);
                Statistics.Use("Stone instances", StatisticsIdentity.StoneInstance(socket.Stone.Kind, socket.Stone.Id), Number);
            }
            foreach (var branch in Enum.GetValues<EquipmentSkillBranch>())
                for (int rank = 1; rank <= slot.Item.Skills.Rank(branch); rank++)
                    Statistics.Use("Equipment skills", $"{slot.Item.Kind} / {branch} {rank}", Number);
        }
        foreach (var branch in Enum.GetValues<DeckSkillBranch>())
            for (int rank = 1; rank <= ActiveDeck.Skills.Rank(branch); rank++)
                Statistics.Use("Deck skills", $"{ActiveDeck.Kind} / {branch} {rank}", Number);
        foreach (var branch in Enum.GetValues<PassiveSkillBranch>())
            for (int rank = 1; rank <= PassiveSkills.Rank(branch); rank++)
                Statistics.Use("Passive skills", $"{branch} {rank}", Number);
        RecordBattleLoadout();
        foreach (var artifact in ActiveEffects())
        {
            if (artifact.SupportEffect() is not { } support) continue;
            AddStat("Artifacts", artifact, "Plays granted", support.Plays);
            AddStat("Artifacts", artifact, "Discards granted", support.Discards);
            AddStat("Artifacts", artifact, "Hand size granted", support.Cards);
        }
    }

    private void RecordBattleLoadout()
    {
        if (Statistics == null) return;
        void UseOnce(string category, string identity)
        {
            if (Statistics.Book.At(category, identity).LastBattle != Number) Statistics.Use(category, identity, Number);
        }
        foreach (var artifact in Artifacts.Distinct()) UseOnce("Artifacts", artifact.ToString());
        for (int index = 0; index < Artifacts.Count; index++)
            if (EssenceAt(index) != ArtifactEssence.None) UseOnce("Artifact essences", EssenceAt(index).ToString());
        if (BlessingPurchased) UseOnce("Blessings", WorldBlessing.ToString());
    }

    internal void TrackStatisticsInventory()
    {
        if (Statistics == null) return;
        var counts = new Dictionary<string, int>();
        void Add(string category, object identity)
        {
            string key = StatisticsBook.Key(category, identity.ToString());
            counts[key] = counts.GetValueOrDefault(key) + 1;
        }
        foreach (var card in RunCards)
        {
            Add("Cards", StatisticsIdentity.Card(new CardIdentity(card.Rank, card.Suit)));
            for (int i = 0; i < card.Enhancements.Count; i++) Add("Enhancements", card.Enhancements[i]);
            if (card.Rune != Rune.None) Add("Runes", card.Rune);
            if (card.Essence != Essence.None) Add("Essences", card.Essence);
        }
        for (int i = 0; i < Artifacts.Count; i++)
        {
            Add("Artifacts", Artifacts[i]);
            if (EssenceAt(i) != ArtifactEssence.None) Add("Artifact essences", EssenceAt(i));
        }
        foreach (var item in Consumables) Add(StatisticsIdentity.ConsumableCategory(item), item);
        Statistics.TrackInventory(counts);
    }

    internal void RecordDraw(Card card) => CountStat("Cards", StatisticsIdentity.Card(card), "Drawn");
    internal void RecordDiscard(IEnumerable<Card> cards)
    {
        if (Statistics == null) return;
        CountStat("General", "Campaign", "Discard actions");
        foreach (var card in cards)
        {
            CountStat("Cards", StatisticsIdentity.Card(card), "Discarded");
            CountStat("General", "Campaign", "Cards discarded");
        }
    }

    internal void RecordAttack(IReadOnlyList<Card> played, IReadOnlyList<Card> scoring, ActivationPlan plan,
        PlayEffects effects, string combination, BigInteger damage, IReadOnlyList<ArtifactEffectStatistic> artifactEffects)
    {
        if (Statistics == null) return;
        RecordBattleLoadout();
        CountStat("General", "Campaign", "Hands played");
        Statistics.Add("General", "Campaign", "Damage", damage);
        Statistics.Maximum("General", "Campaign", "Best damage", damage);
        Statistics.RecordEnemyHit(Number, damage);
        Statistics.Use("Poker hands", combination, Number);
        Statistics.Add("Poker hands", combination, "Damage", damage);
        Statistics.Maximum("Poker hands", combination, "Best damage", damage);
        foreach (var identity in played.Select(StatisticsIdentity.Card).Distinct())
            AddStat("Cards", identity, "Damage in associated hands", damage);
        foreach (var artifact in Artifacts.Distinct())
            AddStat("Artifacts", artifact, "Damage in associated hands", damage);
        foreach (var card in played)
        {
            string identity = StatisticsIdentity.Card(card);
            Statistics.Use("Cards", identity, Number);
            CountStat("Cards", identity, "Played");
            CountStat("Cards", identity, $"Hand: {combination}");
            if (!scoring.Contains(card)) continue;
            int activations = plan.Count(card);
            CountStat("Cards", identity, "Scored");
            AddStat("Cards", identity, "Activations", activations);
            AddStat("Cards", identity, "Retriggers", Math.Max(0, activations - 1));
            for (int activation = 1; activation < activations; activation++)
            {
                if (plan.ArtifactSource(card, activation) is Artifact source)
                    CountStat("Artifacts", source, "Retriggers granted");
                else if (plan.Source(card, activation) == "Echo")
                    CountStat("Runes", Rune.Echo, "Retriggers granted");
                else if (plan.Source(card, activation) == "Repeat Card")
                    CountStat("Active skills", ActiveSkill.RepeatCard, "Retriggers granted");
            }
            AddStat("Cards", identity, "Points", new BigInteger(ScoringPointsOf(card)) * activations);
            AddStat("Cards", identity, "Coins", effects[card].Coins);
            AddStat("Enhancements", Enhancement.Lucky, "Coins", effects[card].LuckyCoins);
            AddStat("Enhancements", Enhancement.Lucky, "Multiplier", effects[card].LuckyMultiplier);
            AddStat("Blessings", Blessing.GoldenTouch, "Coins", effects[card].GoldenTouchCoins);
            AddStat("Blessings", Blessing.GoldenTouch, "Activations", effects[card].GoldenTouchCoins);
            if (effects[card].Breaks) CountStat("Enhancements", Enhancement.Crystal, "Cards broken");
            if (effects.IsConsumed(card)) CountStat("Artifacts", Artifact.SoulEater, "Cards consumed");
            for (int i = 0; i < card.Enhancements.Count; i++)
            {
                var enhancement = card.Enhancements[i];
                Statistics.Use("Enhancements", enhancement.ToString(), Number);
                AddStat("Enhancements", enhancement, "Scoring activations", activations);
                if (enhancement == Enhancement.Empowered) AddStat("Enhancements", enhancement, "Points", 30 * activations);
                if (enhancement == Enhancement.Arcane) AddStat("Enhancements", enhancement, "Multiplier", 4 * activations);
            }
            if (card.Rune != Rune.None)
            {
                Statistics.Use("Runes", card.Rune.ToString(), Number);
                AddStat("Runes", card.Rune, "Scoring activations", activations);
                if (card.Rune == Rune.Wealth) AddStat("Runes", card.Rune, "Coins", RuneCatalog.WealthCoins * activations);
            }
            if (card.Essence != Essence.None)
            {
                Statistics.Use("Essences", card.Essence.ToString(), Number);
                AddStat("Essences", card.Essence, "Scoring activations", activations);
                if (card.Essence == Essence.Radiant) AddStat("Essences", card.Essence, "Points", 50 * activations);
            }
        }
        foreach (var artifact in Artifacts.Distinct())
        {
            CountStat("Artifacts", artifact, $"Hand: {combination}");
            CountStat("Artifacts", artifact, "Hands equipped");
        }
        AddStat("Blessings", Blessing.LuckyCoin, "Coins", effects.LuckyCoinBonus);
        AddStat("Blessings", Blessing.LuckyCoin, "Activations", effects.LuckyCoinBonus);
        foreach (var skill in ActiveSkills.Pending.Where(ActiveSkillTree.IsAttackSkill))
            CountStat("Active skills", skill, "Attack effects consumed");
        foreach (var effect in artifactEffects)
        {
            CountStat("Artifacts", effect.Artifact, "Score activations");
            if (effect.Owner != effect.Artifact) CountStat("Artifacts", effect.Owner, "Copied score activations");
            AddStat("Artifacts", effect.Artifact, "Point hundredths added", BigInteger.Max(0, effect.PointHundredths));
            AddStat("Artifacts", effect.Artifact, "Point hundredths removed", BigInteger.Max(0, -effect.PointHundredths));
            AddStat("Artifacts", effect.Artifact, "Multiplier hundredths added", BigInteger.Max(0, effect.MultiplierHundredths));
            AddStat("Artifacts", effect.Artifact, "Multiplier hundredths removed", BigInteger.Max(0, -effect.MultiplierHundredths));
        }
    }

    internal void RecordGearAttack(BattleContext battle, int played, int scoring)
    {
        if (Statistics == null) return;
        void Effects(string category, string identity, EquipmentStats stats)
        {
            AddStat(category, identity, "Card points hundredths", StatisticsScale.Hundredths(stats.CardPoints));
            AddStat(category, identity, "Hand bonus hundredths", StatisticsScale.Hundredths(
                ScoreMath.Add(stats.HandBonus, battle.HasDiscarded ? stats.DiscardBonus : 0)));
            AddStat(category, identity, "Multiplier hundredths", StatisticsScale.Hundredths(stats.Multiplier));
            AddStat(category, identity, "Damage bonus basis points", StatisticsScale.Scaled(stats.DamageBonus, 10000));
            AddStat(category, identity, "Resistance basis points", StatisticsScale.Scaled(stats.ShieldResistance, 10000));
        }
        foreach (var slot in Equipment.Entries)
        {
            var item = slot.Item;
            var specialization = EquipmentSkillTree.AttackSpecialization(item, slot.Slot, battle, played, scoring);
            var stats = EquipmentCatalog.Stats(item, slot.Slot) + specialization;
            Effects("Equipment", StatisticsIdentity.Equipment(item), stats);
            Effects("Equipment instances", StatisticsIdentity.EquipmentInstance(item.Kind, item.Rarity, item.Id), stats);
            foreach (var socket in slot.Stones ?? Array.Empty<SocketedStone>())
            {
                var stone = socket.Stone;
                var stoneStats = StoneCatalog.Stats(stone, item.Kind == EquipmentKind.Weapon && slot.Slot == EquipmentSlot.OffHand,
                    EquipmentSkillTree.StoneFactor(item));
                Effects("Stones", stone.Kind.ToString(), stoneStats);
                Effects("Stone instances", StatisticsIdentity.StoneInstance(stone.Kind, stone.Id), stoneStats);
            }
        }
    }

    internal void RecordGearVictory()
    {
        if (Statistics == null) return;
        foreach (var slot in Equipment.Entries)
        {
            var item = slot.Item;
            int coins = ScoreMath.ClampCoins((long)EquipmentCatalog.Stats(item, slot.Slot).VictoryCoins +
                EquipmentSkillTree.VictorySpecialization(item, Opponent.Category));
            AddStat("Equipment", StatisticsIdentity.Equipment(item), "Victory coins", coins);
            AddStat("Equipment instances", StatisticsIdentity.EquipmentInstance(item.Kind, item.Rarity, item.Id), "Victory coins", coins);
            foreach (var socket in slot.Stones ?? Array.Empty<SocketedStone>())
            {
                var stone = socket.Stone;
                int value = StoneCatalog.Stats(stone, item.Kind == EquipmentKind.Weapon && slot.Slot == EquipmentSlot.OffHand,
                    EquipmentSkillTree.StoneFactor(item)).VictoryCoins;
                AddStat("Stones", stone.Kind, "Victory coins", value);
                AddStat("Stone instances", StatisticsIdentity.StoneInstance(stone.Kind, stone.Id), "Victory coins", value);
            }
        }
    }

    internal void RecordBattleResult(bool won, string winningHand = null)
    {
        if (Statistics?.ResolveBattle(Number, won, won && !HasNextBattle) != true) return;
        Statistics.ResolveEnemy(Number, won);
        CountStat("Enemies", Opponent.Name, won ? "Defeated" : "Defeats received");
        CountStat("Enemy models", Opponent.ModelName ?? Opponent.Name, won ? "Defeated" : "Defeats received");
        CountStat("Enemy categories", Opponent.Category, won ? "Defeated" : "Defeats received");
        CountStat("Enemy passives", Opponent.Ability, won ? "Defeated" : "Defeats received");
        foreach (var row in Statistics.Book.Rows.Values.Where(row => row.LastBattle == Number).ToArray())
            Statistics.Add(row.Category, row.Identity, won ? "Battles won" : "Battles lost", 1);
        if (winningHand != null && won) CountStat("Poker hands", winningHand, "Winning hands");
        if (won && IsWorldBoss) CountStat("Biomes", WorldName(WorldNumber), "Completed");

    }

    internal void RecordCoinChange(int oldCoins)
    {
        int delta = Coins - oldCoins;
        if (delta != 0) AddStat("Economy", "Campaign coins", delta > 0 ? "Received" : "Spent", Math.Abs((long)delta));
    }
}

public sealed record ArtifactEffectStatistic(Artifact Artifact, BigInteger PointHundredths, BigInteger MultiplierHundredths, Artifact Owner);
