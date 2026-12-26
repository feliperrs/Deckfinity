using System.Text.Json.Serialization;
using System.Collections.Generic;
using System.Linq;

public enum ChallengeState
{
    Playing, ChallengeCleared, Shopping, Victory, GameOver, Map
}

public partial class ScoreChallenge
{
    [JsonInclude] public int Number { get; private set; } = 1;
    [JsonInclude] public int Difficulty { get; private set; } = 1;
    public int Count => Campaign.BattleCount;

    internal void SetDifficultyForNewRun(int difficulty)
    {
        if (!CampaignDifficulty.IsValid(difficulty) || Route.Count != 0 || Number != 1)
            throw new System.InvalidOperationException("Invalid campaign difficulty selection.");
        Difficulty = difficulty;
    }
    [JsonIgnore] public int WorldNumber => Campaign.WorldNumber(Number);
    [JsonIgnore] public int BattleInWorld => Campaign.BattleInWorld(Number);
    [JsonIgnore] public bool IsWorldBoss => BattleInWorld == Campaign.BattlesPerWorld;
    [JsonInclude] public List<int> Route { get; private set; } = new();
    [JsonInclude] public int LegacyEncounterCount { get; private set; }
    [JsonInclude] public int PreBalanceEncounterCount { get; private set; }
    [JsonIgnore] public Enemy Opponent => EncounterAt(Number).Opponent;
    [JsonIgnore] public Enemy NextOpponent => HasNextBattle && Route.Count > Number ? EncounterAt(Number + 1).Opponent : null;
    [JsonIgnore] public int ChoiceBattle => Reward == null
        ? (Number == 1 && Route.Count == 0 ? 1 : 0)
        : (HasNextBattle && Route.Count == Number ? Number + 1 : 0);

    public Campaign.Encounter EncounterAt(int battle)
    {
        int node = battle <= Route.Count ? Route[battle - 1] : PreviewNode(battle);
        return MapEncounterAt(Campaign.WorldNumber(battle), node);
    }

    public Campaign.Encounter MapEncounterAt(int world, int node)
    {
        int battle = (world - 1) * Campaign.BattlesPerWorld + Campaign.StageOf(node);
        var encounter = CampaignSeed.HasValue ? GeneratedWorld(world).Encounters[node] :
            battle <= PreBalanceEncounterCount && Route[battle - 1] == node
            ? battle <= LegacyEncounterCount
                ? Campaign.LegacyEncounterAt(world, node)
                : Campaign.PreBalanceEncounterAt(world, node)
            : Campaign.EncounterAt(world, node);
        if (IsEndless)
        {
            var health = EndlessCampaign.Health(encounter.Opponent.MaxHp, world, Difficulty);
            return encounter with { Opponent = encounter.Opponent with
                { MaxHp = (int)System.Numerics.BigInteger.Min(health, int.MaxValue), ExtendedHealth = health } };
        }
        return encounter with { Opponent = encounter.Opponent with
            { MaxHp = CampaignDifficulty.EnemyHp(encounter.Opponent.MaxHp, Difficulty) } };
    }

    internal void PreserveLegacyEncounters() => LegacyEncounterCount = Route?.Count ?? 0;
    internal void PreservePreBalanceEncounters() => PreBalanceEncounterCount = Route?.Count ?? 0;

    public ChallengeReward CalculateReward(int battle, int playsRemaining, int discardsRemaining, int golden = 0)
        => RewardCalculator.Calculate(IsEndless ? EndlessCampaign.RewardBattle(battle) : battle, playsRemaining, discardsRemaining, golden,
            preBalance: battle <= PreBalanceEncounterCount);

    public IReadOnlyList<int> AvailableEncounters() => ChoiceBattle == 0
        ? System.Array.Empty<int>()
        : AvailableNodes(ChoiceBattle, Route.Count == 0 ? -1 : Route[^1]);

    public bool TryChooseEncounter(int node)
    {
        if (PendingEvent != null || !AvailableEncounters().Contains(node)) return false;
        Route.Add(node);
        CountStat("General", "Campaign", "Route choices");
        return true;
    }

    internal void MigrateLegacyCampaign(int version, ChallengeState state)
    {
        // Preserve the original opponent, health, and selected shop preview.
        if (version == 0 && Number == 3) Number = 4;
        int selected = Number + (state == ChallengeState.Shopping ? 1 : 0);
        Route = Enumerable.Range(1, selected).Select(Campaign.DefaultNodeAt).ToList();
    }

    internal bool HasValidRoute(ChallengeState state)
    {
        if (Route == null || (!IsEndless && Route.Count > Count) || LegacyEncounterCount < 0 ||
            LegacyEncounterCount > PreBalanceEncounterCount || PreBalanceEncounterCount > Route.Count)
            return false;
        for (int i = 0; i < Route.Count; i++)
            if (!AvailableNodes(i + 1, i == 0 ? -1 : Route[i - 1]).Contains(Route[i]))
                return false;

        if (state == ChallengeState.Map && Route.Count == 0)
            return Number == 1 && Reward == null && CurrentShop == null;
        if (state == ChallengeState.Playing)
            return Route.Count == Number && Reward == null && CurrentShop == null;
        return HasNextBattle && Reward != null && CurrentShop != null &&
            Route.Count == Number + (state == ChallengeState.Shopping ? 1 : 0);
    }
    [JsonInclude] public int Coins { get; private set; }
    private void AddCoins(long amount)
    {
        int before = Coins;
        Coins = ScoreMath.ClampCoins((long)Coins + amount);
        RecordCoinChange(before);
    }
    [JsonInclude] public int MaxPlays { get; private set; } = 4;
    [JsonInclude] public int MaxDiscards { get; private set; } = 4;
    [JsonInclude] public int HandSize { get; private set; } = 8;
    [JsonInclude] public Shop CurrentShop { get; private set; }
    [JsonInclude] public ChallengeReward Reward { get; private set; }
    [JsonInclude] internal List<Artifact> Artifacts { get; private set; } = new();
    [JsonInclude] internal int ExcessDiscards { get; set; }

    [JsonInclude] public int RerollPrice { get; private set; } = 5;

    public bool TryReroll()
    {
        if (CurrentShop == null || CurrentShop.Opening != null || Coins < EffectiveRerollPrice) return false;
        int cost = EffectiveRerollPrice;
        CurrentShop.Roll(this);
        AddCoins(-cost);
        CountStat("Economy", "Shop", "Rerolls");
        CurrentShop.HasRerolled = true;
        LastPurchaseFree = false;
        RerollPrice++;
        return true;
    }

    public bool CanBuy(Artifact item)
    {
        if (CurrentShop == null || CurrentShop.Opening != null || Artifacts.Contains(item)) return false;
        int index = CurrentShop.FindArtifact(item);
        return index >= 0 && Coins >= CardPrice(item.Info().Price) &&
            (Artifacts.Count < ArtifactSlots || CurrentShop.Offers[index].Finish == ArtifactEssence.Abyssal);
    }

    private void AcquireArtifact(ShopOffer offer)
    {
        var item = offer.Artifact.Value;
        Artifacts.Add(item);
        CountStat("Artifacts", item, "Shop or pack acquisitions");
        if (offer.Finish != ArtifactEssence.None) TrySetArtifactEssence(item, offer.Finish);
        int matching = CurrentShop.FindArtifact(item);
        if (matching >= 0) CurrentShop.MarkSold(matching);
    }

    public bool TryBuy(Artifact item)
    {
        if (!CanBuy(item)) return false;
        PayForPurchase(CardPrice(item.Info().Price));
        CountStat("Artifacts", item, "Purchased");
        AcquireArtifact(CurrentShop.Offers[CurrentShop.FindArtifact(item)]);
        return true;
    }

    public bool TrySell(Artifact item) => TrySellAt(Artifacts.IndexOf(item));

    internal bool TrySellAt(int index)
    {
        if (index < 0 || index >= Artifacts.Count) return false;
        var item = Artifacts[index];
        if (Reward == null && ResolveEffect(index) is Artifact risk && risk.HasBattlePenalty())
        {
            int required = EffectCount(risk) - SoldPenalties.Count(a => a == risk);
            for (int i = 0; i < required; i++) SoldPenalties.Add(risk);
        }
        CountStat("Artifacts", item, "Sold");
        RemoveArtifactAt(index);
        AddCoins(SalePrice(item.Info().Resale));
        return true;
    }

    private void RemoveArtifactAt(int index)
    {
        var item = Artifacts[index];
        Artifacts.RemoveAt(index);
        RemapSlots(i => i == index ? -1 : i > index ? i - 1 : i);
        if (Artifacts.Contains(item)) return;
        DiscardCharges.RemoveAll(charge => charge.Effect == item);
        if (item == Artifact.Chameleon) ChameleonRank = null;
        EvolutionCounts.Remove(item);
    }

    public void MoveArtifact(int from, int to)
    {
        if (from < 0 || from >= Artifacts.Count || to < 0 || to >= ArtifactSlots) return;
        var item = Artifacts[from];
        Artifacts.RemoveAt(from);
        to = System.Math.Min(to, Artifacts.Count);
        Artifacts.Insert(to, item);
        RemapSlots(i => i == from ? to : i > from && i <= to ? i - 1 : i >= to && i < from ? i + 1 : i);
    }

    public ScorePreview ScoreHand(IReadOnlyList<Card> cards, IReadOnlyList<Card> hand = null,
        int luckyMultiplier = 0, int? playsRemaining = null, BattleContext? battle = null)
        => ScoreHand(cards, out _, hand, luckyMultiplier, playsRemaining, battle: battle);

    public ScorePreview ScoreHand(IReadOnlyList<Card> cards, out Card[] scoringCards,
        IReadOnlyList<Card> hand = null, int luckyMultiplier = 0, int? playsRemaining = null,
        ActivationPlan plan = null, BattleContext? battle = null, PlayEffects effects = null, List<ArtifactEffectStatistic> statisticEffects = null,
        ISet<int> activeArtifactSlots = null)
    {
        var rules = Rules;
        string combination = HandEvaluator.Evaluate(cards, rules, out var patterns, out scoringCards);
        if (hand != null)
        {
            // Selection order can differ from the visible hand, including tied ranks.
            var positions = hand.ToList();
            scoringCards = scoringCards.OrderBy(card => positions.IndexOf(card)).ToArray();
        }
        plan ??= new ActivationPlan(scoringCards, cards.Count, this);
        var score = ApplyHandUpgrades(ScoreCalculator.Calculate(combination, scoringCards, plan, this));
        if (cards.Count == 0) return score;
        score = score with { Multiplier = score.Multiplier + luckyMultiplier };
        foreach (var card in scoringCards)
            if (card.Essence == Essence.Iridescent)
                for (int i = 0; i < plan.Count(card); i++)
                    score = score with { Multiplier = score.Multiplier * 1.5m };
        int pactBudget = PactCost;
        var context = battle ?? new BattleContext(0, Opponent.DiscardLimit(DiscardLimit), 0, null,
            playsRemaining ?? PlayLimit);
        for (int i = 0; i < Artifacts.Count; i++)
        {
            if (ResolveEffect(i) is Artifact item && (item != Artifact.BloodPact || pactBudget >= 2))
            {
                var beforeEffect = score;
                if (item == Artifact.BloodPact) pactBudget -= 2;
                score = item == Artifact.ChaosOrb ? score with { Multiplier = score.Multiplier * (effects?.OrbRolls[i] ?? 1m) }
                    : item == Artifact.PhilosophersStone ? score with { Multiplier = score.Multiplier * StoneFactor(Coins) }
                    : item.RiskInfo() != null ? ApplyRisk(item, score, playsRemaining ?? PlayLimit)
                    : item.EvolutionInfo() != null ? EvolutionOf(item).Apply(score)
                    : item.SynergyInfo() != null ? ApplySynergy(item, score, i)
                    : item.ConditionalInfo() != null ? context.Apply(item, score, cards.Count, Opponent)
                    : item.DiscardInfo() != null ? ApplyDiscardBonus(i, item, score)
                    : item.CompositionInfo() != null ? CompositionBonus(item).Apply(score)
                    : item.MagicArtifactInfo() != null ? score with { Multiplier = score.Multiplier + MagicMult(item, combination) }
                    : item.Apply(score, scoringCards, patterns, rules, plan);
                if (score != beforeEffect) activeArtifactSlots?.Add(i);
                if (statisticEffects != null && score != beforeEffect)
                {
                    var points = StatisticsScale.Hundredths(score.CardPoints) + StatisticsScale.Hundredths(score.HandBonus) -
                        StatisticsScale.Hundredths(beforeEffect.CardPoints) - StatisticsScale.Hundredths(beforeEffect.HandBonus);
                    var mult = StatisticsScale.Hundredths(score.Multiplier) - StatisticsScale.Hundredths(beforeEffect.Multiplier);
                    statisticEffects.Add(new(item, points, mult, Artifacts[i]));
                }
            }
            var beforeEssence = score;
            score = EssenceAt(i).Apply(score);
            if (score != beforeEssence) activeArtifactSlots?.Add(i);
            if (activeArtifactSlots != null && ProgressOf(Artifacts[i]).MultiplierBonus > 0) activeArtifactSlots.Add(i);
        }
        if (activeArtifactSlots != null)
            foreach (var card in scoringCards)
                for (int activation = 1; activation < plan.Count(card); activation++)
                    if (plan.ArtifactSlotSource(card, activation) >= 0) activeArtifactSlots.Add(plan.ArtifactSlotSource(card, activation));
        decimal multiplier = score.Multiplier;
        foreach (var card in scoringCards)
            if (card.Enhancements.Copies(Enhancement.Crystal) > 0)
                for (int i = 0; i < plan.Count(card); i++) multiplier *= 2;
        foreach (var card in hand ?? cards)
        {
            // Even a non-scoring card leaves the hand when played.
            if (cards.Contains(card)) continue;
            for (int i = 0; i < card.Enhancements.Copies(Enhancement.Steel); i++)
                multiplier *= 1.5m;
        }
        var gear = GearStats + Equipment.AttackSpecializations(context, cards.Count, scoringCards.Length);
        decimal magicDamage = ScoreMath.Add(1m, MagicCombatBonus(MagicCardFamily.ForbiddenMagic));
        decimal eventAndMagicDamage = ScoreMath.Multiply(CurrentEventBonus.DamageFactor, magicDamage);
        return score with
        {
            PlayerFactor = ScoreMath.Add(1m, ActivePlayer.ScoreBonus),
            EndlessFactors = IsEndless ? new EndlessScoreFactors(200 + ActiveDeck.ScoreBonusHalfPercent,
                400 + ActivePlayer.ScoreBonusQuarterPercent,
                ScoreMath.Multiply(ScoreMath.Multiply(1m + DeckSkillTree.DamageBonus(ActiveDeck.Skills, context.HasDiscarded), ActiveSkills.DamageFactor),
                    ScoreMath.Multiply(ScoreMath.Multiply(1m + PassiveSkillTree.DamageBonus(PassiveSkills, context),
                    DeckCatalog.DamageFactor(ActiveDeck.Kind, context.HasDiscarded)), eventAndMagicDamage))) : null,
            DeckFactor = ScoreMath.Multiply(ScoreMath.Multiply(ScoreMath.Multiply(ScoreMath.Add(1m, ActiveDeck.ScoreBonus),
                1m + DeckSkillTree.DamageBonus(ActiveDeck.Skills, context.HasDiscarded)), ActiveSkills.DamageFactor),
                ScoreMath.Multiply(ScoreMath.Multiply(1m + PassiveSkillTree.DamageBonus(PassiveSkills, context), DeckCatalog.DamageFactor(ActiveDeck.Kind, context.HasDiscarded)), eventAndMagicDamage)),
            CardPoints = ScoreMath.Add(ScoreMath.Add(score.CardPoints, ScoreMath.Add(gear.CardPoints, MagicCombatBonus(MagicCardFamily.Spell))), DeckSkillTree.CardPoints(ActiveDeck.Skills, context.HasDiscarded) + ActiveSkills.Points + PassiveSkillTree.CardPoints(PassiveSkills, context)),
            HandBonus = ScoreMath.Add(ScoreMath.Add(score.HandBonus + BattleSpells.Points, ScoreMath.Add(gear.HandBonus, MagicCombatBonus(MagicCardFamily.Constellation))),
                ScoreMath.Add(context.HasDiscarded ? gear.DiscardBonus : 0, DeckSkillTree.HandBonus(ActiveDeck.Skills) + PassiveSkillTree.HandBonus(PassiveSkills, context) + DeckCatalog.HandBonus(ActiveDeck.Kind, combination, context.HasDiscarded))),
            Multiplier = ScoreMath.Add(ScoreMath.Add((multiplier + BattleSpells.Mult) * BattleSpells.Factor, gear.Multiplier),
                ScoreMath.Add(DeckSkillTree.Multiplier(ActiveDeck.Skills) + ActiveSkills.Mult + PassiveSkillTree.Multiplier(PassiveSkills, cards.Count) + DeckCatalog.Multiplier(ActiveDeck.Kind, scoringCards, plan), ScoreMath.Add(ArtifactLevelMultiplier, MagicCombatBonus(MagicCardFamily.Blessing))))
        };
    }

    public void AwardVictory(int playsRemaining, int discardsRemaining, IReadOnlyList<Card> held = null,
        string winningHand = null, bool usedDiscard = false)
    {
        if (Reward != null || Route.Count != Number)
            return;

        RecordBattleResult(true, winningHand);
        VictoryArtifacts = Artifacts.ToHashSet();

        int golden = held?.Sum(card => card.Enhancements.Copies(Enhancement.Golden)) ?? 0;
        Reward = ApplyWisdom(CalculateReward(Number, playsRemaining, discardsRemaining, golden),
            held, winningHand) with
        {
            Gift = GrantVictoryCard(),
            ArtifactBonus = VictoryCoins(playsRemaining, discardsRemaining),
            BlessingBonus = VictoryBlessingCoins(usedDiscard),
            EquipmentBonus = ScoreMath.ClampCoins((long)GearStats.VictoryCoins + Equipment.VictorySpecializations(Opponent.Category)),
            DeckBonus = DeckSkillTree.VictoryCoins(ActiveDeck.Skills, Opponent.Category) + DeckCatalog.VictoryCoins(ActiveDeck.Kind),
            ActiveSkillBonus = ActiveSkills.FlatVictoryCoins,
            PassiveSkillBonus = PassiveSkillTree.VictoryCoins(PassiveSkills, Opponent.Category)
        };
        for (int i = EffectCount(Artifact.Greed); i > 0; i--)
            Reward = Reward with { GreedBonus = ScoreMath.ClampCoins((long)Reward.GreedBonus + Reward.Total) };
        Reward = Reward with { DeckBonus = ScoreMath.ClampCoins((long)Reward.DeckBonus + DeckSkillTree.VictoryCoinBonus(ActiveDeck.Skills, Reward.Total)) };
        Reward = Reward with { ActiveSkillBonus = ScoreMath.ClampCoins((long)Reward.ActiveSkillBonus + ActiveSkills.VictoryPercentage(Reward.Total)) };
        Reward = Reward with { PassiveSkillBonus = ScoreMath.ClampCoins((long)Reward.PassiveSkillBonus + PassiveSkillTree.VictoryCoinBonus(PassiveSkills, Reward.Total)) };
        Reward = Reward with { EventBonus = CurrentEventBonus.BonusCoins(Reward.Total) };
        if (Reward.EventBonus > 0 && EventHistory.Find(entry => entry.Battle == Number) is CampaignEventResolution source)
            AddStat("Events", source.Kind, "Victory coins granted", Reward.EventBonus);
        Reward = Reward with { DifficultyBonus = CampaignDifficulty.CoinBonus(Reward.Total, Difficulty) };
        if (IsEndless) Reward = Reward with { EndlessBonus = EndlessCampaign.CoinBonus(Reward.Total, WorldNumber) };
        AddCoins(Reward.Total);
        RecordGearVictory();
        if (Reward.BlessingBonus > 0) AddStat("Blessings", WorldBlessing, "Coins", Reward.BlessingBonus);
        if (Reward.GoldenBonus > 0)
        {
            Statistics?.Use("Enhancements", Enhancement.Golden.ToString(), Number);
            AddStat("Enhancements", Enhancement.Golden, "Coins", Reward.GoldenBonus);
            AddStat("Enhancements", Enhancement.Golden, "Activations", golden);
        }
        if (Reward.WisdomGranted > 0)
        {
            Statistics?.Use("Runes", Rune.Wisdom.ToString(), Number);
            AddStat("Runes", Rune.Wisdom, "Rewards granted", Reward.WisdomGranted);
        }
        SoldPenalties.Clear();
        DiscardActions = 0;
        DiscardCharges.Clear();
        ExcessDiscards = 0;
        ConvertedPlays = 0;
        Grow(Artifact.Bloodlust);
        PurifyDeck();
        if (!usedDiscard) Grow(Artifact.Survivor);
        if (GrantLegacy() is Artifact legacy) Reward = Reward with { Legacy = legacy };
        if (HasNextBattle)
        {
            CurrentShop = new Shop();
            RerollPrice = StartingRerollPrice;
            CurrentShop.Roll(this);
            if (PackSlots > Shop.PackCount) CurrentShop.AddPack();
        }
    }

    public void Advance()
    {
        if (HasNextBattle && Reward != null && Route.Count == Number + 1 && CurrentShop?.Opening == null)
        {
            Number++;
            ClearScoredCards();
            VictoryArtifacts.Clear();
            SetActiveSkills(ActiveSkills.Slots);
            LastPurchaseFree = false;
            PhoenixHeartUsed = false;
            LastEssenceCast = null;
            Reward = null;
            CurrentShop = null;
        }
    }

    [JsonInclude] public bool PhoenixHeartUsed { get; private set; }

    public ChallengeState Evaluate(System.Numerics.BigInteger damage, int playsRemaining, int handSize, int deckSize)
    {
        var victory = !HasNextBattle ? ChallengeState.Victory : ChallengeState.ChallengeCleared;
        if (damage >= Opponent.Health || PhoenixHeartUsed) return victory;
        if (playsRemaining > 0 && (handSize > 0 || deckSize > 0)) return ChallengeState.Playing;

        // Consume the original once, without sale proceeds or a second activation from copies.
        int heart = Artifacts.IndexOf(Artifact.PhoenixHeart);
        if (heart < 0 || 2 * damage < Opponent.Health) return ChallengeState.GameOver;
        CountStat("Artifacts", Artifact.PhoenixHeart, "Activations");
        RemoveArtifactAt(heart);
        PhoenixHeartUsed = true;
        return victory;
    }
}
