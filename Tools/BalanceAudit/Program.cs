using System.Numerics;
using System.Reflection;
using System.Collections.Concurrent;

if (args.Length != 5 || !int.TryParse(args[0], out int samples) || samples < 1 ||
    !int.TryParse(args[1], out int seed) || !int.TryParse(args[2], out int difficulty) || difficulty is < 1 or > 10 ||
    !Enum.TryParse(args[3], true, out DeckKind deckKind) || !Enum.IsDefined(deckKind))
{
    Console.Error.WriteLine("Usage: BalanceAudit <runs-per-profile> <seed> <difficulty 1-10> <deck> <output-directory>");
    return 2;
}

const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
var runId = typeof(ScoreChallenge).GetProperty("RunId")!;
var enableEvents = typeof(ScoreChallenge).GetMethod("EnableRarityEventsForNewRun", hidden)!;
var setDifficulty = typeof(ScoreChallenge).GetMethod("SetDifficultyForNewRun", hidden)!
    .CreateDelegate<Action<ScoreChallenge, int>>();
var resolveDiscard = typeof(ScoreChallenge).GetMethod("ResolveDiscard", hidden)!
    .CreateDelegate<Func<ScoreChallenge, IReadOnlyList<Card>, Func<int, int>, int>>();
var learnOpening = typeof(ScoreChallenge).GetMethod("LearnOpeningHand", hidden)!
    .CreateDelegate<Action<ScoreChallenge, string>>();
var spellState = typeof(ScoreChallenge).GetProperty("BattleSpells", hidden)!;
var consumables = typeof(ScoreChallenge).GetProperty("Consumables", hidden)!;
var artifacts = typeof(ScoreChallenge).GetProperty("Artifacts", hidden)!;
var recordBattleStart = typeof(ScoreChallenge).GetMethod("RecordBattleStart", hidden)!
    .CreateDelegate<Action<ScoreChallenge>>();
var recordDraw = typeof(ScoreChallenge).GetMethod("RecordDraw", hidden)!
    .CreateDelegate<Action<ScoreChallenge, Card>>();
var recordDiscard = typeof(ScoreChallenge).GetMethod("RecordDiscard", hidden)!
    .CreateDelegate<Action<ScoreChallenge, IEnumerable<Card>>>();
var recordAttack = typeof(ScoreChallenge).GetMethod("RecordAttack", hidden)!
    .CreateDelegate<Action<ScoreChallenge, IReadOnlyList<Card>, IReadOnlyList<Card>, ActivationPlan, PlayEffects,
        string, BigInteger, IReadOnlyList<ArtifactEffectStatistic>>>();
var recordGear = typeof(ScoreChallenge).GetMethod("RecordGearAttack", hidden)!
    .CreateDelegate<Action<ScoreChallenge, BattleContext, int, int>>();
var recordResult = typeof(ScoreChallenge).GetMethod("RecordBattleResult", hidden)!
    .CreateDelegate<Action<ScoreChallenge, bool, string>>();
var slots = new[] { EquipmentSlot.Head, EquipmentSlot.Eyewear, EquipmentSlot.Chest, EquipmentSlot.Legs,
    EquipmentSlot.RightFoot, EquipmentSlot.MainWeapon };
var gear = new EquipmentLoadout(slots.Select(slot => new EquippedItem(slot, new EquipmentItem(
    new Guid((int)slot + 1, 0, 0, new byte[8]), slot == EquipmentSlot.MainWeapon ? EquipmentKind.Weapon :
    (EquipmentKind)slot, EquipmentRarity.Rare, 15))));
var output = new ConcurrentBag<BattleResult>();
var books = new ConcurrentBag<(bool Advanced, StatisticsBook Book)>();
var combinations = new ConcurrentDictionary<int, int[][]>();
int completed = 0;
Parallel.For(0, samples, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(6, Environment.ProcessorCount) }, sample =>
{
    foreach (var advanced in new[] { false, true })
        Run(sample, advanced);
    int done = Interlocked.Increment(ref completed);
    if (done == samples || done % 20 == 0) Console.WriteLine($"Finished {done}/{samples} pairs");
});
AuditReport.Write(args[4], output, books, samples, seed, difficulty, deckKind);
return 0;

void Run(int sample, bool advanced)
{
    var routeRandom = new Random(unchecked(seed * 397 + sample));
    var routes = Enumerable.Range(0, Campaign.BattleCount).Select(_ => routeRandom.Next()).ToArray();
    var run = new ScoreChallenge();
    runId.SetValue(run, new Guid(sample + 1, 0x151, 0x152, BitConverter.GetBytes((long)seed)));
    setDifficulty(run, difficulty);
    run.InitializeDeck(deckKind, routeRandom.Next);
    enableEvents.Invoke(run, null);
    if (advanced)
    {
        run.SetPlayerProgress(new PlayerProgress(25));
        run.SetDeckProgress(new DeckProgress(deckKind, 20, Skills: new DeckSkillRanks(Power: 2, Fortune: 1)));
        run.SetPassiveSkills(new PassiveSkillRanks(Power: 2));
        run.SetEquipment(gear);
        run.SetCardProgress(CardIdentity.Standard.Where(card => card.Rank is Rank.Ten or Rank.Jack or Rank.Queen or Rank.King or Rank.Ace)
            .Select(card => new CardProgress(card, 5)));
    }
    run.BeginStatistics();
    books.Add((advanced, run.Statistics.Book));
    ChooseRoute(run, routes[0]);
    for (int battle = 1; battle <= Campaign.BattleCount; battle++)
    {
        var random = new Random(unchecked(seed * 1009 + 1021 * sample + 139 * battle));
        var cards = run.CreateDeck().Cards.ToArray();
        random.Shuffle(cards);
        var deck = new Deck(cards);
        var spells = (BattleSpellState)spellState.GetValue(run)!;
        spells.Plays = spells.Discards = spells.HandSize = spells.LastDiscard = 0;
        spells.ClearNextPlay();
        recordBattleStart(run);
        var hand = new List<Card>();
        Refill();
        var history = new List<Card>();
        int plays = run.PlayLimit, discards = run.Opponent.DiscardLimit(run.DiscardLimit);
        int played = 0, discarded = 0;
        string previous = null;
        BigInteger damage = 0;
        var state = ChallengeState.Playing;
        var pending = (List<Consumable>)consumables.GetValue(run)!;
        while (state == ChallengeState.Playing)
        {
            for (int index = pending.Count - 1; index >= 0; index--)
            {
                var item = pending[index];
                if (!SupportedSpell(item)) continue;
                if (item.IsEssenceSpell())
                {
                    var equipped = (List<Artifact>)artifacts.GetValue(run)!;
                    bool cast = false;
                    for (int target = 0; target < equipped.Count && !cast; target++)
                        cast = run.TryCastEssence(item, index, hand, new List<Card>(), null, equipped[target], false, target);
                    if (!cast)
                        foreach (var card in hand.ToArray())
                            if (run.TryCastEssence(item, index, hand, new List<Card>(), card, null, false)) break;
                }
                else if (item.Spell() == null)
                    run.TryUse(index, hand, new List<Card>(), deck);
                else
                    foreach (var card in hand.ToArray())
                        if (run.TryUse(index, hand, new List<Card> { card }, deck)) break;
            }
            Refill();
            var context = new BattleContext(damage, discards, played, previous, plays, discarded != 0);
            var best = BestHand(run, hand, plays, context);
            BigInteger remaining = run.Opponent.Health - damage;
            var discardCards = hand.Where(card => !best.Scoring.Contains(card)).Take(run.DiscardCardLimit).ToArray();
            if (discards > 0 && deck.Cards.Count > 0 && discardCards.Length >= 2 && best.Damage * plays < remaining)
            {
                recordDiscard(run, discardCards);
                discards -= resolveDiscard(run, discardCards, random.Next);
                discarded++;
                hand.RemoveAll(discardCards.Contains);
                Refill();
                continue;
            }

            var plan = new ActivationPlan(best.Scoring, best.Cards.Length, run, random.Next);
            var effects = new PlayEffects(best.Scoring, random.Next, run, plan);
            var artifactEffects = new List<ArtifactEffectStatistic>();
            var score = run.ScoreHand(best.Cards, out var scoring, hand, effects.Multiplier, plays, plan, context, effects, artifactEffects);
            var hitDamage = BigInteger.Max(0, run.ResolveHit(score, context, best.Cards.Length, scoring.Length).DamageAmount);
            damage += hitDamage;
            if (played == 0) learnOpening(run, score.Combination);
            previous = score.Combination;
            run.RecordScoringCards(scoring);
            run.RecordPlayedCards(best.Cards);
            recordAttack(run, best.Cards, scoring, plan, effects, score.Combination, hitDamage, artifactEffects);
            recordGear(run, context, best.Cards.Length, scoring.Length);
            run.ApplyPlayEffects(effects, best.Cards, history, deck, played == 0);
            spells.ClearNextPlay();
            played++;
            plays--;
            hand.RemoveAll(best.Cards.Contains);
            Refill();
            state = run.Evaluate(damage, plays, hand.Count, deck.Cards.Count);
        }
        bool won = state != ChallengeState.GameOver;
        int percentage = (int)BigInteger.Min(damage * 100 / run.Opponent.Health, int.MaxValue);
        string enemy = run.Opponent.Name;
        if (!won)
        {
            recordResult(run, false, null);
            output.Add(new(advanced, sample, battle, enemy, false, played, discarded, percentage, -1, 0, -1));
            return;
        }
        run.AwardVictory(plays, discards, hand, previous, discarded > 0);
        int before = run.Coins, purchases = 0;
        if (battle < Campaign.BattleCount)
        {
            ChooseRoute(run, routes[battle]);
            purchases = Buy(run);
            output.Add(new(advanced, sample, battle, enemy, true, played, discarded, percentage, before, purchases, run.Coins));
            run.Advance();
            if (run.Number != battle + 1) throw new Exception("Campaign did not advance.");
        }
        else output.Add(new(advanced, sample, battle, enemy, true, played, discarded, percentage, before, 0, before));

        void Refill()
        {
            var drawn = deck.Deal(Math.Max(0, run.HandLimit - hand.Count));
            foreach (var card in drawn) recordDraw(run, card);
            hand.AddRange(drawn);
        }
    }
}

void ChooseRoute(ScoreChallenge run, int choice)
{
    var options = run.AvailableEncounters();
    if (!run.TryChooseMapEncounter(options[choice % options.Count])) throw new Exception("Route rejected.");
    if (run.PendingEvent == null) return;
    var best = Enumerable.Range(0, 2).Select(run.EventChoice).Where(run.CanApplyEvent)
        .OrderByDescending(choice => choice.Kind is CampaignEventKind.AbyssalGamble or CampaignEventKind.FrozenCache or CampaignEventKind.ChaosWell
            ? -choice.Choice * 100 : choice.Outcome.Coins + choice.Outcome.Bonus.Plays * 5 +
            choice.Outcome.Bonus.Discards * 2 + choice.Outcome.Bonus.HandSize * 3 + choice.Outcome.Bonus.DamagePercent / 5)
        .First();
    if (!run.TryApplyEvent(best)) throw new Exception("Event rejected.");
}

int Buy(ScoreChallenge run)
{
    int purchases = 0;
    var shop = run.CurrentShop;
    if (!run.BlessingPurchased)
        run.Statistics.Count("Blessings", run.WorldBlessing.ToString(), "Shop offers seen");
    if (run.Coins >= run.WorldBlessing.Info().Price + 8 && run.TryBuyBlessing()) purchases++;
    foreach (var offer in shop.Offers) CountOffer(run, offer, "Shop offers seen");
    foreach (var offer in shop.Offers.ToArray().OrderByDescending(OfferScore))
    {
        if (run.Coins < 3) break;
        if (offer.Artifact is Artifact artifact && run.TryBuy(artifact) ||
            offer.Consumable is Consumable item && SupportedSpell(item) && run.TryBuy(item, false) ||
            offer.Magic is ForbiddenMagic magic && run.TryBuyMagic(magic) ||
            offer.Playing is PlayingCard card && card.Rank >= Rank.Jack && run.TryBuyCard(card))
            purchases++;
    }
    var packSlots = Enumerable.Range(0, shop.Packs.Length).OrderBy(index => shop.Packs[index].Price);
    foreach (int index in packSlots)
    {
        if (run.Coins < 4 || !run.TryOpenPack(index)) continue;
        purchases++;
        foreach (var offer in shop.Opening.Cards) CountOffer(run, offer, "Pack choices seen");
        while (shop.Opening is PackOpening opening)
        {
            bool picked = false;
            foreach (int pick in Enumerable.Range(0, opening.Cards.Length)
                .Where(i => opening.Cards[i].Consumable is not Consumable item || SupportedSpell(item))
                .OrderByDescending(i => OfferScore(opening.Cards[i])))
            {
                run.TogglePick(pick);
                if (!run.TryFinishPack(false)) continue;
                picked = true;
                break;
            }
            if (!picked && !run.TryFinishPack(true)) throw new Exception("Pack could not close.");
        }
        break;
    }
    return purchases;
}

static bool SupportedSpell(Consumable item) => !item.IsBattleSpell() && !item.RequiresChoice();

static void CountOffer(ScoreChallenge run, ShopOffer offer, string metric)
{
    if (offer.Artifact is Artifact artifact) run.Statistics.Count("Artifacts", artifact.ToString(), metric);
    if (offer.Consumable is Consumable item)
        run.Statistics.Count(StatisticsIdentity.ConsumableCategory(item), item.ToString(), metric);
    if (offer.Magic is ForbiddenMagic magic) run.Statistics.Count("Forbidden Magic", magic.ToString(), metric);
    if (offer.Playing is PlayingCard card)
        run.Statistics.Count("Cards", StatisticsIdentity.Card(new CardIdentity(card.Rank, card.Suit)), metric);
}

static int OfferScore(ShopOffer offer)
{
    if (offer.Artifact is Artifact artifact)
    {
        string effect = artifact.Info().Effect.ToLowerInvariant();
        return 20 + (effect.Contains("mult") ? 5 : 0) + (effect.Contains("retrigger") ? 5 : 0) +
            (effect.Contains("hand bonus") ? 3 : 0) + (effect.Contains("coin") ? 2 : 0);
    }
    if (offer.Consumable is Consumable card && !card.IsSpell()) return 10;
    return 0;
}

HandChoice BestHand(ScoreChallenge run, List<Card> hand, int plays, BattleContext context)
{
    HandChoice best = new(Array.Empty<Card>(), Array.Empty<Card>(), -1);
    foreach (var indices in combinations.GetOrAdd(hand.Count, BuildCombinations))
    {
        int count = indices.Length;
        var cards = new Card[count];
        for (int index = 0; index < count; index++)
            cards[index] = hand[indices[index]];
        var preview = run.ScoreHand(cards, out var scoring, hand, playsRemaining: plays, battle: context);
        var damage = run.ResolveHit(preview, context, count, scoring.Length).DamageAmount;
        if (damage > best.Damage || damage == best.Damage && count > best.Cards.Length)
            best = new(cards, scoring, damage);
    }
    return best;
}

static int[][] BuildCombinations(int handSize)
{
    var combinations = new List<int[]>();
    var current = new int[5];
    Select(0, 0);
    return combinations.ToArray();

    void Select(int first, int count)
    {
        if (count == current.Length) return;
        for (int index = first; index < handSize; index++)
        {
            current[count] = index;
            combinations.Add(current[..(count + 1)]);
            Select(index + 1, count + 1);
        }
    }
}
record HandChoice(Card[] Cards, Card[] Scoring, BigInteger Damage);
record BattleResult(bool Advanced, int Sample, int Battle, string Enemy, bool Won, int Plays, int Discards,
    int DamagePct, int Coins, int Purchases, int AfterSpend);
