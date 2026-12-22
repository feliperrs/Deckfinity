using System.Reflection;
using System.Text.Json;
using System.Numerics;

// Run after building Deckfinity. The scenario seed fixes the hands and campaign contexts;
// the gameplay engine still rolls its own random outcomes for effects that require chance.
const int seed = 129480;
var random = new Random(seed);
var scenarios = new List<Scenario>();
foreach (var deck in DeckCatalog.Kinds)
    for (int difficulty = 1; difficulty <= 10; difficulty++)
        for (int sample = 0; sample < 2; sample++)
        {
            var cards = DeckCatalog.StartingCards(deck).ToArray();
            random.Shuffle(cards);
            int number = 1 + (scenarios.Count * 7 % 12);
            int coins = new[] { 0, 10, 25, 50 }[scenarios.Count % 4];
            if (sample == 1)
            {
                cards[0] = cards[0] with { Enhancements = new(Enhancement.Arcane), Rune = Rune.Echo, Essence = Essence.Radiant };
                cards[1] = cards[1] with { Enhancements = new(Enhancement.Empowered, ExtraSlots: 1) };
            }
            scenarios.Add(new(deck, difficulty, number, coins, cards, sample, scenarios.Count));
        }

// Deliberately exercise rare poker combinations as well as naturally dealt hands.
PlayingCard C(Rank rank,Suit suit) => new(rank,suit);
PlayingCard[][] examples =
[
    [C(Rank.Ace,Suit.Spades)],
    [C(Rank.Ace,Suit.Spades),C(Rank.Ace,Suit.Hearts)],
    [C(Rank.Ace,Suit.Spades),C(Rank.Ace,Suit.Hearts),C(Rank.King,Suit.Spades),C(Rank.King,Suit.Hearts)],
    [C(Rank.Ace,Suit.Spades),C(Rank.Ace,Suit.Hearts),C(Rank.Ace,Suit.Clubs)],
    [C(Rank.Two,Suit.Spades),C(Rank.Three,Suit.Hearts),C(Rank.Four,Suit.Clubs),C(Rank.Five,Suit.Diamonds),C(Rank.Six,Suit.Spades)],
    [C(Rank.Two,Suit.Spades),C(Rank.Four,Suit.Spades),C(Rank.Seven,Suit.Spades),C(Rank.Nine,Suit.Spades),C(Rank.Jack,Suit.Spades)],
    [C(Rank.Ace,Suit.Spades),C(Rank.Ace,Suit.Hearts),C(Rank.Ace,Suit.Clubs),C(Rank.King,Suit.Spades),C(Rank.King,Suit.Hearts)],
    [C(Rank.Ace,Suit.Spades),C(Rank.Ace,Suit.Hearts),C(Rank.Ace,Suit.Clubs),C(Rank.Ace,Suit.Diamonds)],
    [C(Rank.Two,Suit.Spades),C(Rank.Three,Suit.Spades),C(Rank.Four,Suit.Spades),C(Rank.Five,Suit.Spades),C(Rank.Six,Suit.Spades)],
    [C(Rank.Ten,Suit.Spades),C(Rank.Jack,Suit.Spades),C(Rank.Queen,Suit.Spades),C(Rank.King,Suit.Spades),C(Rank.Ace,Suit.Spades)]
];
foreach(var example in examples)
    for(int sample=0;sample<4;sample++)
    {
        var rest=PlayingCard.Standard.Except(example).ToArray();
        random.Shuffle(rest);
        scenarios.Add(new(DeckKind.Standard,1+sample*3,3+sample*3,10+10*sample,
            example.Concat(rest).ToArray(),sample%2,scenarios.Count,example.Length));
    }

var results = new List<Result>();
foreach (var artifact in Enum.GetValues<Artifact>())
    results.Add(Measure("Artifacts", artifact.ToString(), artifact.Info().Price, s => Compare(s, run =>
    {
        Artifacts(run).Add(artifact);
        if (artifact.EvolutionInfo() != null)
            Get<Dictionary<Artifact,int>>(run, "EvolutionCounts")[artifact] = Math.Max(1, s.Battle - 1);
        return ArtifactUtility(artifact, s, run);
    }, artifact)));
Console.WriteLine($"Simulated {results.Count} Artifacts");
foreach (var item in Enum.GetValues<Consumable>())
    results.Add(Measure(item.IsSpell() ? "Spells" : "Constellations", item.ToString(), item.Info().Price, s =>
        MeasureConsumable(item, s)));
Console.WriteLine($"Simulated {results.Count} Artifact and consumable identities");
foreach (var blessing in Enum.GetValues<Blessing>())
    results.Add(Measure("Blessings", blessing.ToString(), blessing.Info().Price, s => Compare(s, run =>
    {
        Set(run, "WorldBlessing", blessing);
        Set(run, "BlessingPurchased", true);
        return BlessingUtility(blessing, s);
    })));
foreach (var magic in Enum.GetValues<ForbiddenMagic>())
    results.Add(Measure("ForbiddenMagic", magic.ToString(), MagicCatalog.Price, s => Compare(s, run =>
    {
        if (run.MagicBlock(magic) != null) throw new InvalidOperationException($"Unusable simulated magic: {magic}");
        Invoke(run, "ApplyMagic", magic);
        return magic == ForbiddenMagic.AstralSacrifice ? 15 : 0;
    }, requireArtifact: true)));

// Percentile bands are category-relative; each category can roll all ten rarities.
// This is the number of identities in a tier, independent of the configurable draw odds.
var bands = new Dictionary<string,int[]>
{
    ["Artifacts"] = [90,60,45,33,24,18,12,9,6,3],
    ["Spells"] = [24,16,12,8,6,5,3,3,2,1],
    ["Constellations"] = [8,5,4,3,2,2,2,2,1,1],
    ["Blessings"] = [11,7,5,4,3,3,2,2,2,1],
    ["ForbiddenMagic"] = [8,5,4,3,2,2,2,2,1,1]
};
var rarities = Enum.GetNames<EquipmentRarity>();
var entries = new List<object>();
foreach (var (category, counts) in bands)
{
    var ordered = results.Where(x => x.Category == category).OrderBy(x => x.Power).ThenBy(x => x.Key).ToArray();
    if (ordered.Length != counts.Sum()) throw new InvalidOperationException($"Unexpected number of {category}");
    int index = 0;
    for (int rarity = 0; rarity < counts.Length; rarity++)
        for (int rank = 0; rank < counts[rarity]; rank++)
        {
            var item = ordered[index++];
            entries.Add(new { item.Category, item.Key, Rarity = rarities[rarity], Weight = 100,
                item.Power, item.MeanDamageChange, item.PeakDamageChange, item.MeanUtility, item.Samples, item.AppliedSamples });
        }
}
var output = new
{
    Method = "Category-relative ranking from actual ScoreChallenge scoring, enemy resolution and state changes across 240 sampled deck/difficulty/battle scenarios and 40 deliberate poker-hand scenarios; mean, 90th percentile and maximum log damage change plus explicit utility estimates for non-score effects. No permanent prestige; random game outcomes are sampled. Score is a comparative index, not a win probability.",
    Seed = seed, ScenarioCount = scenarios.Count, TierWeights = new[]{4000,2500,1500,900,500,300,150,100,40,10}, Entries = entries
};
var json = JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true });
File.WriteAllText(args.Length == 0 ? "card-rarity.json" : args[0], json);
Console.WriteLine($"Ranked {entries.Count} cards across {scenarios.Count} scenarios ({entries.Count * scenarios.Count} comparative evaluations).");

Result Measure(string category, string key, int price, Func<Scenario,Sample> measure)
{
    var samples = scenarios.Select(measure).ToArray();
    double mean = samples.Average(x => x.DamageChange);
    double p90 = samples.Select(x => x.DamageChange).Order().ElementAt((int)(samples.Length * .9));
    double peak = samples.Max(x=>x.DamageChange);
    double utility = samples.Average(x => x.Utility);
    double power = .55 * mean + .25 * p90 + .20 * peak + utility - (category=="Constellations"?0:price*.5);
    return new(category,key,Round(power),Round(mean),Round(peak),Round(utility),samples.Length,samples.Count(x=>x.Applied));
}

static double Round(double value) => Math.Round(value, 3);
static PropertyInfo Property(string name) => typeof(ScoreChallenge).GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingMemberException(name);
static T Get<T>(ScoreChallenge run,string name) => (T)Property(name).GetValue(run)!;
static void Set(ScoreChallenge run,string name,object value) => Property(name).SetValue(run,value);
static object Invoke(ScoreChallenge run,string name,params object[] arguments) => typeof(ScoreChallenge).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(run,arguments);
static List<Artifact> Artifacts(ScoreChallenge run) => Get<List<Artifact>>(run,"Artifacts");
static List<Consumable> Bag(ScoreChallenge run) => Get<List<Consumable>>(run,"Consumables");
static List<PlayingCard> RunCards(ScoreChallenge run) => Get<List<PlayingCard>>(run,"RunCards");

static ScoreChallenge Run(Scenario s, Artifact? excluded = null, bool requireArtifact = false)
{
    var model = new ScoreChallenge();
    model.InitializeDeck(s.Deck, _ => 0);
    RunCards(model).Clear(); RunCards(model).AddRange(s.Cards);
    Bag(model).Clear();
    if (s.Sample == 1 && !requireArtifact) Bag(model).Add(Consumable.Overload);
    Invoke(model,"SetDifficultyForNewRun",s.Difficulty);
    Set(model,"Number",s.Battle);
    for (int battle = 1; battle <= s.Battle; battle++) model.Route.Add(Campaign.DefaultNodeAt(battle));
    Set(model,"Coins",s.Coins);
    if (s.Sample == 1 || requireArtifact)
        foreach (var artifact in new[]{Artifact.Ember,Artifact.Prism}.Where(x => x != excluded)) Artifacts(model).Add(artifact);
    return model;
}

static BattleContext Context(ScoreChallenge run,Scenario s, int? left = null) => new(
    s.Index % 3 == 0 ? 0 : s.Index % 3 == 1 ? run.Opponent.Health / 2 : run.Opponent.Health * 4 / 5,
    s.Index % 5, s.Index % 4, s.Index % 2 == 0 ? "Pair" : "Flush", left ?? 1+s.Index%4, s.Sample==1);

static double Score(ScoreChallenge run, List<Card> hand, Scenario s, int? plays = null)
{
    if (hand.Count == 0) return 0;
    var context = Context(run,s,plays);
    // Sample distinct contiguous/cyclic selections, plus sorted ranks and suits. Compare both
    // models on the same candidate set; a player can select the best of those legal hands.
    var choices = new List<Card[]>();
    int size = Math.Min(5,hand.Count);
    if(s.ForcedCount>0) choices.Add(hand.Take(Math.Min(s.ForcedCount,hand.Count)).ToArray());
    else
    {
    for (int count = 1; count <= size; count++)
    {
        int offset = (s.Index + count) % hand.Count;
        choices.Add(Enumerable.Range(0,count).Select(i=>hand[(offset+i)%hand.Count]).ToArray());
    }
    choices.Add(hand.OrderByDescending(c=>c.Rank).Take(size).ToArray());
    choices.Add(hand.OrderBy(c=>c.Suit).ThenBy(c=>c.Rank).Take(size).ToArray());
    }
    double best=0;
    foreach(var selected in choices)
    {
        var preview=run.ScoreHand(selected,out var scoring,hand,playsRemaining:context.PlaysRemaining,battle:context);
        best=Math.Max(best,(double)run.ResolveHit(preview,context,selected.Length,scoring.Length).DamageAmount);
    }
    return best;
}

static double Resource(ScoreChallenge run, Scenario s)
{
    double cards = RunCards(run).Sum(c=>3*c.Enhancements.Count + 2*c.Enhancements.ExtraSlots + (c.Rune!=Rune.None?3:0) + (c.Essence!=Essence.None?5:0));
    var spells=Get<BattleSpellState>(run,"BattleSpells");
    return 22*(run.PlayLimit+spells.Plays) + 7*(run.DiscardLimit+spells.Discards) + 10*(run.HandLimit+spells.HandSize)
        + 30*run.ArtifactSlots + 13*run.ConsumableSlots + 21*Artifacts(run).Count + 12*Bag(run).Count
        + 3.2*run.Coins + cards - (RunCards(run).Count-s.Cards.Length)*.75
        + 3*(int)Invoke(run,"VictoryCoins",2,2)! + 3*(int)Invoke(run,"VictoryBlessingCoins",s.Sample==1)!
        - 4*run.CardPrice(8) - 2*run.PackPrice(6) - 2*run.EffectiveRerollPrice;
}

static Sample Compare(Scenario s,Func<ScoreChallenge,double> change,Artifact? excluded=null,bool requireArtifact=false)
{
    var run=Run(s,excluded,requireArtifact);
    var hand=s.Cards.Take(8).Select(c=>c.CreateCopy()).ToList();
    double baseline=Score(run,hand,s), resources=Resource(run,s);
    double estimated=change(run);
    // When an effect changes the physical deck, use the modified versions of the same sampled
    // rank/suit identities where possible; retain the original draw context for direct effects.
    if (requireArtifact) hand=RunCards(run).Take(8).Select(c=>c.CreateCopy()).ToList();
    return new(100*Math.Log((1+Score(run,hand,s))/(1+baseline)),Resource(run,s)-resources+estimated);
}

static Sample MeasureConsumable(Consumable item,Scenario s)
{
    var run=Run(s,requireArtifact:item==Consumable.Abyss);
    var hand=s.Cards.Take(8).Select(c=>c.CreateCopy()).ToList();
    var pile=new Deck(s.Cards.Skip(8).Select(c=>c.CreateCopy()));
    Bag(run).Clear(); Bag(run).Add(item);
    double baseline=Score(run,hand,s), before=Resource(run,s)-12;
    double extra=0; bool used=false; int? plays=null;
    if (item.IsBattleSpell())
    {
        var state=Get<BattleSpellState>(run,"BattleSpells");
        switch(item)
        {
            case Consumable.SecondWind: state.Plays++; break;
            case Consumable.FreshStart: state.Discards+=2; break;
            case Consumable.Expansion: state.HandSize+=2; break;
            case Consumable.Overload: state.Points+=100; break;
            case Consumable.Amplify: state.Mult+=10; break;
            case Consumable.Surge: state.Factor*=2; break;
            case Consumable.LastStand: state.Factor*=3; plays=1; extra=-10; break;
            case Consumable.Rewind: extra=9; break;
            case Consumable.Foresight: extra=7; break;
            case Consumable.Reshuffle: extra=5; break;
        }
        Bag(run).Clear(); used=true;
    }
    else if (item.IsEssenceSpell())
    {
        if (item==Consumable.Abyss) used=run.TryCastEssence(item,0,hand,new(),null,Artifacts(run)[0],true,0);
        else used=run.TryCastEssence(item,0,hand,new(),hand[0],null,true);
    }
    else if (item.RequiresChoice())
    {
        ShopOffer choice=item==Consumable.Genesis?new(Playing:new PlayingCard(Rank.Ace,Suit.Spades)):
            ((ShopOffer[])Invoke(run,"SpellOptions",item)!)[0];
        used=(bool)Invoke(run,"TryChooseSpell",item,0,choice,pile)!;
        if(item==Consumable.Genesis)extra+=12;
    }
    else
    {
        if (item==Consumable.Echoes) Set(run,"LastSpell",Consumable.Amplify);
        var spell=item.Spell();
        if (spell==null) used=run.TryUse(0,hand,new(),pile);
        else
        {
            // Scan available targets in priority order, including source/target permutations.
            for(int count=Math.Min(spell.Value.Limit,hand.Count);count>=1&&!used;count--)
                for(int offset=0;offset<hand.Count&&!used;offset++)
                {
                    var selected=Enumerable.Range(0,count).Select(i=>hand[(offset+i)%hand.Count]).ToList();
                    if(!run.CanUse(0,selected))continue;
                    int? replacement=spell.Value.NeedsReplacement(selected[0])?0:null;
                    if(spell.Value.IsModifier && !spell.Value.ValidChoice(selected,0,replacement))continue;
                    used=run.TryUse(0,hand,selected,pile,replacement);
                    if(used&&spell.Value.Destroys) extra+=3*count;
                }
        }
    }
    if(!used) return new(0,0,false);
    double score=Score(run,hand,s,plays);
    return new(100*Math.Log((1+score)/(1+baseline)),Resource(run,s)-before+extra);
}

static double ArtifactUtility(Artifact item,Scenario s,ScoreChallenge run)
{
    var economy=item.EconomyEffect();
    return item switch
    {
        Artifact.PhoenixHeart => 100,
        Artifact.HourglassOfEternity => 58,
        Artifact.InfinityCore => 38,
        Artifact.ChaosOrb => 105,
        Artifact.Greed => 36,
        Artifact.BloodPact => -3.2*run.PactCost,
        Artifact.DarkProtection => 16,
        Artifact.DivineConnection => 35,
        Artifact.Chameleon => 17,
        Artifact.Rebirth => 16,
        Artifact.SecondChance => 8,
        Artifact.Blacksmith or Artifact.Arcanist or Artifact.MidasTouch or Artifact.FortuneWeaver or Artifact.Runemaster or Artifact.MysticForge or Artifact.Ascendant or Artifact.Evolution or Artifact.Replicator or Artifact.Purifier => 18,
        _ when economy?.Family==EconomyFamily.Prospector => economy.Amount * .7,
        _ when economy?.Family==EconomyFamily.Scavenger => economy.Amount * .6,
        _ when item.MagicArtifactInfo()!=null => 12,
        _ when item.DiscardInfo()!=null => 8,
        _ when item.RuleInfo()!=null => 6,
        _ => 0
    };
}

static double BlessingUtility(Blessing item,Scenario s) => item switch
{
    Blessing.MerchantsFavor or Blessing.DeepPockets or Blessing.AstralMarket or Blessing.ArcaneMarket => 17,
    Blessing.DarkPact => 22, Blessing.OpenMarket => 8,
    Blessing.LuckyCoin => 6, Blessing.Salvager=>4, Blessing.FreeTrade=>12,
    Blessing.ArcaneEcho=>14, Blessing.StarResonance=>24, Blessing.DarkProtection=>19,
    Blessing.Spellbook or Blessing.CelestialGift=>24, Blessing.DivineSelection=>18,
    Blessing.DoubleFortune=>12, Blessing.RunicMastery or Blessing.EnchantedInk=>10,
    Blessing.WiderGrasp=>9, Blessing.EternalFortune=>13, Blessing.DivineIntervention=>30,
    Blessing.SacredSeal=>14, Blessing.AncientKnowledge=>34, Blessing.GoldenTouch=>6,
    Blessing.EssenceMagnet=>20, Blessing.DivineLegacy=>32,
    _=>0
};

internal record Scenario(DeckKind Deck,int Difficulty,int Battle,int Coins,PlayingCard[] Cards,int Sample,int Index,int ForcedCount=0);
internal record Sample(double DamageChange,double Utility,bool Applied=true);
internal record Result(string Category,string Key,double Power,double MeanDamageChange,double PeakDamageChange,double MeanUtility,int Samples,int AppliedSamples);
