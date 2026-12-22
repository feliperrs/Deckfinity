using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json.Serialization;

public enum CampaignEventKind
{
    LostChest, AncientFountain, WanderingMerchant, ForgottenShrine,
    ArcaneLibrary, RunicForge, MysticChest, MirrorChamber,
    InfernalPact, AbyssalGamble, AstralSanctuary, RoyalVault,
    AbandonedCamp, TravelingSmith, MoonlitFountain, RunicSpring, PokerSage, HiddenPurse, HarvestShrine, WanderingAlchemist,
    ThunderAltar, AncientTreasury, CrystalWorkshop, SpiritLibrary, MirrorTrader, FrozenCache, AstralObservatory, EmberForge,
    CelestialSanctuary, DemonContract, VoidTreasury, SoulMerchant, ChaosWell, EternalForge, BloodMoonShrine, AstralInfusion
}

public sealed record CampaignEventInfo(string Name, string Description, string FirstChoice, string SecondChoice);
public readonly record struct EventBattleBonus(int Plays = 0, int Discards = 0, int HandSize = 0, int DamagePercent = 0, int ExperiencePercent = 0, int CoinPercent = 0)
{
    public int BonusExperience(int experience) => ScoreMath.ClampCoins(((long)experience * (100 + ExperiencePercent) + 50) / 100);
    public int BonusCoins(int coins) => ScoreMath.ClampCoins(((long)coins * CoinPercent + 50) / 100);
    public decimal DamageFactor => 1m + DamagePercent / 100m;
}

public sealed record CampaignEventOutcome(int Coins = 0, Consumable? Consumable = null, EquipmentItem Equipment = null,
    EquipmentStone Stone = null, EventBattleBonus Bonus = default, EventCardUpgrade Upgrade = null)
{
    public string Description()
    {
        var parts = new System.Collections.Generic.List<string>();
        if (Coins != 0) parts.Add($"{Coins:+#;-#} coins");
        if (Consumable is Consumable card) parts.Add(card.DisplayName());
        if (Equipment != null) parts.Add(EquipmentCatalog.Name(Equipment));
        if (Stone != null) parts.Add($"{Stone.Kind} stone");
        if (Bonus.Plays > 0) parts.Add($"+{Bonus.Plays} play next battle");
        if (Bonus.Discards > 0) parts.Add($"+{Bonus.Discards} discard next battle");
        if (Bonus.HandSize > 0) parts.Add($"+{Bonus.HandSize} hand size next battle");
        if (Bonus.DamagePercent > 0) parts.Add($"+{Bonus.DamagePercent}% damage next battle");
        if (Bonus.ExperiencePercent > 0) parts.Add($"+{Bonus.ExperiencePercent}% XP next victory");
        if (Bonus.CoinPercent > 0) parts.Add($"+{Bonus.CoinPercent}% coins next victory");
        if (Upgrade != null) parts.Add($"Random {Upgrade.Kind} on an eligible card");
        return parts.Count == 0 ? "No reward" : string.Join(" · ", parts);
    }
}

public enum EventUpgradeKind { Rune, Enhancement, Essence }

// Rewards remain seed-deterministic and independent of the permanent claim identity.
// A separate resolved card change records the actual physical deck copy selected.
public sealed record EventCardUpgrade(EventUpgradeKind Kind, int TargetRoll, int EffectRoll, int FallbackCoins = 0)
{
    public bool TryChange(PlayingCard before, out PlayingCard after)
    {
        after = before;
        if (TargetRoll < 0 || EffectRoll < 0 || !before.IsValid()) return false;
        switch (Kind)
        {
            case EventUpgradeKind.Rune when before.Rune == Rune.None:
                after = before with { Rune = (Rune)(1 + EffectRoll % (Enum.GetValues<Rune>().Length - 1)) };
                return true;
            case EventUpgradeKind.Essence when before.Essence == Essence.None:
                after = before with { Essence = (Essence)(1 + EffectRoll % (Enum.GetValues<Essence>().Length - 1)) };
                return true;
            case EventUpgradeKind.Enhancement when !before.Enhancements.Full:
                var options = Enum.GetValues<Enhancement>().Where(effect => effect != Enhancement.None && before.Enhancements.CanReceive(effect)).ToArray();
                if (options.Length == 0) return false;
                after = before with { Enhancements = before.Enhancements.Apply(options[EffectRoll % options.Length], null) };
                return true;
            default: return false;
        }
    }

    public EventCardChange Select(IReadOnlyList<PlayingCard> cards)
    {
        var eligible = new List<EventCardChange>();
        for (int index = 0; index < cards.Count; index++)
            if (TryChange(cards[index], out var after)) eligible.Add(new(index, cards[index], after));
        return eligible.Count == 0 ? null : eligible[TargetRoll % eligible.Count];
    }
}

public sealed record EventCardChange(int Index, PlayingCard Before, PlayingCard After, bool UsedFallback = false)
{
    public bool IsValid(EventCardUpgrade upgrade) => upgrade != null && (UsedFallback
        ? Index == -1 && Before == default && After == default && upgrade.FallbackCoins > 0
        : Index >= 0 && upgrade.TryChange(Before, out var expected) && expected == After);
    public string Description(EventCardUpgrade upgrade) => UsedFallback ? $"No eligible card · +{upgrade.FallbackCoins} coins" : $"{Before.ShortName()} received " + (upgrade.Kind switch
    {
        EventUpgradeKind.Rune => After.Rune.ToString(),
        EventUpgradeKind.Essence => After.Essence.ToString(),
        _ => After.Enhancements[After.Enhancements.Count - 1].ToString()
    });
}

public sealed record PendingCampaignEvent(int Battle, int Node, CampaignEventKind Kind);

public sealed record CampaignEventResolution(Guid RunId, int Battle, int Node, CampaignEventKind Kind, int Choice, CampaignEventOutcome Outcome, Guid? Seed = null, bool Endless = false, int Version = CampaignEvents.LegacyVersion)
{
    [JsonIgnore] public Guid Id => CampaignEvents.ReceiptId(RunId, Battle, Node);
    public bool IsValid() => RunId != Guid.Empty && Battle >= 1 && (Endless ? Seed.HasValue : Battle <= Campaign.BattleCount) && Node is >= 0 and < Campaign.NodesPerWorld &&
        Choice is 0 or 1 && CampaignEvents.IsSupportedVersion(Version) && Seed != Guid.Empty && CampaignEvents.EventAt(Seed ?? RunId, Campaign.WorldNumber(Battle), Node, Endless, Version) == Kind &&
        Campaign.StageOf(Node) == Campaign.BattleInWorld(Battle) && Outcome == CampaignEvents.Resolve(RunId, Battle, Node, Kind, Choice, Seed, Endless, Version).Outcome;
}

public static class CampaignEvents
{
    public const int LegacyVersion = 1;
    public const int Version = 2;
    public const int RarityVersion = 3;
    private const int LegacyEventCount = 12;
    public static bool IsSupportedVersion(int version) => version is LegacyVersion or Version or RarityVersion;
    private static readonly CampaignEventInfo[] Infos =
    {
        new("Lost Chest", "An abandoned chest holds a choice of useful treasure.", "Take 4 coins", "Take a random equipment item"),
        new("Ancient Fountain", "The fountain offers renewal or a small treasure.", "+1 discard next battle", "Take 3 coins"),
        new("Wandering Merchant", "A traveler offers a mysterious Spell.", "Buy random Spell · 3 coins", "Continue"),
        new("Forgotten Shrine", "An old shrine offers its power to a traveler.", "+1 play next battle", "Take 2 coins"),
        new("Arcane Library", "An ancient library conceals a Constellation.", "Take random Constellation", "Take 4 coins"),
        new("Runic Forge", "A smith offers a stone from the forge.", "Buy random stone · 4 coins", "Continue"),
        new("Mystic Chest", "A sealed chest offers a safe reward or a gamble.", "Take guaranteed 3 coins", "50% chance of 8 coins"),
        new("Mirror Chamber", "Choose a reflection to strengthen your next battle.", "+1 hand size next battle", "+1 discard next battle"),
        new("Infernal Pact", "A Fiend offers temporary power in exchange for gold.", "Pay 6 coins · +25% damage", "Refuse"),
        new("Abyssal Gamble", "A strange wager offers a safe prize or a dangerous one.", "Take guaranteed 8 coins", "50%: +16 coins or -4 coins"),
        new("Astral Sanctuary", "The sanctuary offers knowledge or endurance.", "+25% XP next victory", "+1 play next battle"),
        new("Royal Vault", "A royal vault contains exceptional equipment or gold.", "Take Rare+ equipment", "Take 8 coins"),
        new("Abandoned Camp", "A sheltered camp offers time to prepare your next encounter.", "+1 play next battle", "+1 discard next battle"),
        new("Traveling Smith", "A traveling smith trades simple gear for coins.", "Buy Common/Uncommon gear · 3 coins", "Take 2 coins"),
        new("Moonlit Fountain", "Moonlit waters sharpen your focus.", "+1 hand size next battle", "Take 3 coins"),
        new("Runic Spring", "A spring can inscribe one card that has no Rune.", "Add a random Rune", "Take 2 coins"),
        new("Poker Sage", "A sage offers a basic Constellation.", "Buy Tier I Constellation · 3 coins", "Take 2 coins"),
        new("Hidden Purse", "Choose a guaranteed purse or a hidden prize.", "Take guaranteed 2 coins", "50% chance of 6 coins"),
        new("Harvest Shrine", "Harvest knowledge or strength for the next encounter.", "+15% XP next victory", "+15% damage next battle"),
        new("Wandering Alchemist", "An alchemist offers a mysterious Spell or gold.", "Take a random Spell", "Take 3 coins"),
        new("Thunder Altar", "Thunder charges the next encounter with power or extra actions.", "+25% damage next battle", "+2 discards next battle"),
        new("Ancient Treasury", "An ancient treasury offers coins or fine gear for a price.", "Take 5 coins", "Buy Rare+ equipment · 3 coins"),
        new("Crystal Workshop", "A workshop can enhance one card with an open slot or provide a stone.", "Random Enhancement (4 coins if no open slot)", "Take a random stone"),
        new("Spirit Library", "Spirits guard an advanced Constellation.", "Take Tier II Constellation", "Take 5 coins"),
        new("Mirror Trader", "A trader offers a Spell and additional preparation.", "Buy Spell and +1 discard · 4 coins", "Take 2 coins"),
        new("Frozen Cache", "A frozen cache contains a safe purse or a risky prize.", "Take guaranteed 4 coins", "50%: +10 coins or -2 coins"),
        new("Astral Observatory", "An observatory offers insight or endurance.", "+30% XP next victory", "+1 play and +1 hand size"),
        new("Ember Forge", "Embers strengthen your next battle.", "+20% damage and +1 discard", "Take 4 coins"),
        new("Celestial Sanctuary", "Celestial energy grants knowledge or more chances to attack.", "+40% XP next victory", "+2 plays next battle"),
        new("Demon Contract", "A contract exchanges gold for temporary power.", "Pay 8 coins · +40% damage", "Refuse"),
        new("Void Treasury", "A mysterious treasury offers gold or powerful equipment.", "Take 10 coins", "Take Rare+ equipment"),
        new("Soul Merchant", "A soul merchant offers a powerful Constellation.", "Buy Tier III Constellation · 6 coins", "Take 4 coins"),
        new("Chaos Well", "A chaotic well offers gold or a high-risk wager.", "Take guaranteed 7 coins", "50%: +20 coins or -5 coins"),
        new("Eternal Forge", "An eternal forge offers a stone and insight or epic gear.", "Take stone and +10% XP next victory", "Buy Epic+ gear · 4 coins"),
        new("Blood Moon Shrine", "Choose wealth or strength for the next encounter.", "+30% coins next victory", "+25% damage next battle"),
        new("Astral Infusion", "Astral energy can add an Essence to one unmarked card.", "Apply a random Essence", "Take 10 coins")
    };

    public static CampaignEventInfo Info(CampaignEventKind kind) => Infos[(int)kind];
    public static Guid ReceiptId(Guid runId, int battle, int node) => EquipmentCatalog.StableId($"{runId:N}:{battle}:{node}:map-event");
    private static Random RandomFor(string key) => new(BitConverter.ToInt32(EquipmentCatalog.StableId(key).ToByteArray(), 0));

    public static CampaignEventKind[] WorldPool(int world, int version = LegacyVersion)
    {
        if (world < 1 || !IsSupportedVersion(version)) return Array.Empty<CampaignEventKind>();
        if (world > Campaign.WorldCount)
            return Enumerable.Range(0, version == LegacyVersion ? LegacyEventCount : Infos.Length).Select(i => (CampaignEventKind)i).ToArray();
        var original = Enumerable.Range((world - 1) * 4, 4);
        return (version == LegacyVersion ? original : original.Concat(Enumerable.Range(LegacyEventCount + (world - 1) * 8, 8)))
            .Select(i => (CampaignEventKind)i).ToArray();
    }

    public static CampaignEventKind? EventAt(Guid runId, int world, int node, bool endless = false, int version = LegacyVersion)
    {
        if (world < 1 || (!endless && world > Campaign.WorldCount) || node < 0 || node >= Campaign.NodesPerWorld ||
            !IsSupportedVersion(version)) return null;
        int stage = Campaign.StageOf(node);
        if (stage is not (2 or 3)) return null;
        string key = version == LegacyVersion ? $"{runId:N}:{world}:map-events" : $"{runId:N}:{world}:map-events-v{Version}";
        var random = RandomFor(key);
        int stageTwoNode = 2 + random.Next(3), stageThreeNode = 5 + random.Next(2);
        var pool = WorldPool(world, version);
        int first = random.Next(pool.Length), second = (first + 1 + random.Next(pool.Length - 1)) % pool.Length;
        if (node != (stage == 2 ? stageTwoNode : stageThreeNode)) return null;
        return pool[stage == 2 ? first : second];
    }

    public static CampaignEventResolution Resolve(Guid runId, int battle, int node, CampaignEventKind kind, int choice, Guid? seed = null, bool endless = false, int version = LegacyVersion)
    {
        if (choice is < 0 or > 1 || !Enum.IsDefined(kind) || !IsSupportedVersion(version) || version == LegacyVersion && (int)kind >= LegacyEventCount) throw new ArgumentException("Invalid event choice.");
        Guid id = ReceiptId(runId, battle, node);
        Guid outcomeId = seed.HasValue ? ReceiptId(seed.Value, battle, node) : id;
        var random = RandomFor($"{outcomeId:N}:choice:{choice}");
        EquipmentItem Equipment(EquipmentRarity minimum, EquipmentRarity? maximum = null) => EquipmentCatalog.EventReward(
            EquipmentCatalog.StableId($"{outcomeId:N}:equipment"), EndlessCampaign.RewardWorld(Campaign.WorldNumber(battle)), minimum, maximum)
            with { Id = EquipmentCatalog.StableId($"{id:N}:equipment") };
        Consumable Card(bool spell)
        {
            var candidates = spell ? Enum.GetValues<Consumable>().Where(item => item.IsSpell()) : ConsumableCatalog.Constellations();
            candidates = candidates.Where(CardRarityCatalog.IsEventIdentity);
            var pool = candidates.Where(item => !spell || !item.FixedEssence().HasValue || random.Next(2) == 0).ToArray();
            return version >= RarityVersion ? CardRarityCatalog.PickEvent(pool, random) : pool[random.Next(pool.Length)];
        }
        Consumable Constellation(int tier)
        {
            var candidates = ConsumableCatalog.Constellations().Where(item => item.Tier() == tier);
            candidates = candidates.Where(CardRarityCatalog.IsEventIdentity);
            var pool = candidates.ToArray();
            return version >= RarityVersion ? CardRarityCatalog.PickEvent(pool, random) : pool[random.Next(pool.Length)];
        }
        EquipmentStone Stone() => new(EquipmentCatalog.StableId($"{id:N}:stone"), (StoneKind)random.Next(Enum.GetValues<StoneKind>().Length));
        EventCardUpgrade Upgrade(EventUpgradeKind type, int fallbackCoins = 0) => new(type, random.Next(), random.Next(), fallbackCoins);
        var outcome = (kind, choice) switch
        {
            (CampaignEventKind.LostChest, 0) => new CampaignEventOutcome(Coins: 4),
            (CampaignEventKind.LostChest, 1) => new(Equipment: Equipment(EquipmentRarity.Common)),
            (CampaignEventKind.AncientFountain, 0) => new(Bonus: new(Discards: 1)),
            (CampaignEventKind.AncientFountain, 1) => new(Coins: 3),
            (CampaignEventKind.WanderingMerchant, 0) => new(Coins: -3, Consumable: Card(true)),
            (CampaignEventKind.ForgottenShrine, 0) => new(Bonus: new(Plays: 1)),
            (CampaignEventKind.ForgottenShrine, 1) => new(Coins: 2),
            (CampaignEventKind.ArcaneLibrary, 0) => new(Consumable: Card(false)),
            (CampaignEventKind.ArcaneLibrary, 1) => new(Coins: 4),
            (CampaignEventKind.RunicForge, 0) => new(Coins: -4, Stone: new EquipmentStone(EquipmentCatalog.StableId($"{id:N}:stone"), (StoneKind)random.Next(Enum.GetValues<StoneKind>().Length))),
            (CampaignEventKind.MysticChest, 0) => new(Coins: 3),
            (CampaignEventKind.MysticChest, 1) => new(Coins: random.Next(2) == 0 ? 8 : 0),
            (CampaignEventKind.MirrorChamber, 0) => new(Bonus: new(HandSize: 1)),
            (CampaignEventKind.MirrorChamber, 1) => new(Bonus: new(Discards: 1)),
            (CampaignEventKind.InfernalPact, 0) => new(Coins: -6, Bonus: new(DamagePercent: 25)),
            (CampaignEventKind.AbyssalGamble, 0) => new(Coins: 8),
            (CampaignEventKind.AbyssalGamble, 1) => new(Coins: random.Next(2) == 0 ? 16 : -4),
            (CampaignEventKind.AstralSanctuary, 0) => new(Bonus: new(ExperiencePercent: 25)),
            (CampaignEventKind.AstralSanctuary, 1) => new(Bonus: new(Plays: 1)),
            (CampaignEventKind.RoyalVault, 0) => new(Equipment: Equipment(EquipmentRarity.Rare)),
            (CampaignEventKind.RoyalVault, 1) => new(Coins: 8),
            (CampaignEventKind.AbandonedCamp, 0) => new(Bonus: new(Plays: 1)),
            (CampaignEventKind.AbandonedCamp, 1) => new(Bonus: new(Discards: 1)),
            (CampaignEventKind.TravelingSmith, 0) => new(Coins: -3, Equipment: Equipment(EquipmentRarity.Common, EquipmentRarity.Uncommon)),
            (CampaignEventKind.TravelingSmith, 1) => new(Coins: 2),
            (CampaignEventKind.MoonlitFountain, 0) => new(Bonus: new(HandSize: 1)),
            (CampaignEventKind.MoonlitFountain, 1) => new(Coins: 3),
            (CampaignEventKind.RunicSpring, 0) => new(Upgrade: Upgrade(EventUpgradeKind.Rune)),
            (CampaignEventKind.RunicSpring, 1) => new(Coins: 2),
            (CampaignEventKind.PokerSage, 0) => new(Coins: -3, Consumable: Constellation(1)),
            (CampaignEventKind.PokerSage, 1) => new(Coins: 2),
            (CampaignEventKind.HiddenPurse, 0) => new(Coins: 2),
            (CampaignEventKind.HiddenPurse, 1) => new(Coins: random.Next(2) == 0 ? 6 : 0),
            (CampaignEventKind.HarvestShrine, 0) => new(Bonus: new(ExperiencePercent: 15)),
            (CampaignEventKind.HarvestShrine, 1) => new(Bonus: new(DamagePercent: 15)),
            (CampaignEventKind.WanderingAlchemist, 0) => new(Consumable: Card(true)),
            (CampaignEventKind.WanderingAlchemist, 1) => new(Coins: 3),
            (CampaignEventKind.ThunderAltar, 0) => new(Bonus: new(DamagePercent: 25)),
            (CampaignEventKind.ThunderAltar, 1) => new(Bonus: new(Discards: 2)),
            (CampaignEventKind.AncientTreasury, 0) => new(Coins: 5),
            (CampaignEventKind.AncientTreasury, 1) => new(Coins: -3, Equipment: Equipment(EquipmentRarity.Rare)),
            (CampaignEventKind.CrystalWorkshop, 0) => new(Upgrade: Upgrade(EventUpgradeKind.Enhancement, 4)),
            (CampaignEventKind.CrystalWorkshop, 1) => new(Stone: Stone()),
            (CampaignEventKind.SpiritLibrary, 0) => new(Consumable: Constellation(2)),
            (CampaignEventKind.SpiritLibrary, 1) => new(Coins: 5),
            (CampaignEventKind.MirrorTrader, 0) => new(Coins: -4, Consumable: Card(true), Bonus: new(Discards: 1)),
            (CampaignEventKind.MirrorTrader, 1) => new(Coins: 2),
            (CampaignEventKind.FrozenCache, 0) => new(Coins: 4),
            (CampaignEventKind.FrozenCache, 1) => new(Coins: random.Next(2) == 0 ? 10 : -2),
            (CampaignEventKind.AstralObservatory, 0) => new(Bonus: new(ExperiencePercent: 30)),
            (CampaignEventKind.AstralObservatory, 1) => new(Bonus: new(Plays: 1, HandSize: 1)),
            (CampaignEventKind.EmberForge, 0) => new(Bonus: new(DamagePercent: 20, Discards: 1)),
            (CampaignEventKind.EmberForge, 1) => new(Coins: 4),
            (CampaignEventKind.CelestialSanctuary, 0) => new(Bonus: new(ExperiencePercent: 40)),
            (CampaignEventKind.CelestialSanctuary, 1) => new(Bonus: new(Plays: 2)),
            (CampaignEventKind.DemonContract, 0) => new(Coins: -8, Bonus: new(DamagePercent: 40)),
            (CampaignEventKind.DemonContract, 1) => new(),
            (CampaignEventKind.VoidTreasury, 0) => new(Coins: 10),
            (CampaignEventKind.VoidTreasury, 1) => new(Equipment: Equipment(EquipmentRarity.Rare)),
            (CampaignEventKind.SoulMerchant, 0) => new(Coins: -6, Consumable: Constellation(3)),
            (CampaignEventKind.SoulMerchant, 1) => new(Coins: 4),
            (CampaignEventKind.ChaosWell, 0) => new(Coins: 7),
            (CampaignEventKind.ChaosWell, 1) => new(Coins: random.Next(2) == 0 ? 20 : -5),
            (CampaignEventKind.EternalForge, 0) => new(Stone: Stone(), Bonus: new(ExperiencePercent: 10)),
            (CampaignEventKind.EternalForge, 1) => new(Coins: -4, Equipment: Equipment(EquipmentRarity.Epic)),
            (CampaignEventKind.BloodMoonShrine, 0) => new(Bonus: new(CoinPercent: 30)),
            (CampaignEventKind.BloodMoonShrine, 1) => new(Bonus: new(DamagePercent: 25)),
            (CampaignEventKind.AstralInfusion, 0) => new(Upgrade: Upgrade(EventUpgradeKind.Essence)),
            (CampaignEventKind.AstralInfusion, 1) => new(Coins: 10),
            _ => new()
        };
        return new(runId, battle, node, kind, choice, outcome, seed, endless, version);
    }
}
