using System;
using System.Linq;
using System.Text.Json.Serialization;

public enum CampaignEventKind
{
    LostChest, AncientFountain, WanderingMerchant, ForgottenShrine,
    ArcaneLibrary, RunicForge, MysticChest, MirrorChamber,
    InfernalPact, AbyssalGamble, AstralSanctuary, RoyalVault
}

public sealed record CampaignEventInfo(string Name, string Description, string FirstChoice, string SecondChoice);
public readonly record struct EventBattleBonus(int Plays = 0, int Discards = 0, int HandSize = 0, int DamagePercent = 0, int ExperiencePercent = 0)
{
    public int BonusExperience(int experience) => ScoreMath.ClampCoins(((long)experience * (100 + ExperiencePercent) + 50) / 100);
    public decimal DamageFactor => 1m + DamagePercent / 100m;
}

public sealed record CampaignEventOutcome(int Coins = 0, Consumable? Consumable = null, EquipmentItem Equipment = null,
    EquipmentStone Stone = null, EventBattleBonus Bonus = default)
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
        return parts.Count == 0 ? "No reward" : string.Join(" · ", parts);
    }
}

public sealed record PendingCampaignEvent(int Battle, int Node, CampaignEventKind Kind);

public sealed record CampaignEventResolution(Guid RunId, int Battle, int Node, CampaignEventKind Kind, int Choice, CampaignEventOutcome Outcome, Guid? Seed = null, bool Endless = false)
{
    [JsonIgnore] public Guid Id => CampaignEvents.ReceiptId(RunId, Battle, Node);
    public bool IsValid() => RunId != Guid.Empty && Battle >= 1 && (Endless ? Seed.HasValue : Battle <= Campaign.BattleCount) && Node is >= 0 and < Campaign.NodesPerWorld &&
        Choice is 0 or 1 && Seed != Guid.Empty && CampaignEvents.EventAt(Seed ?? RunId, Campaign.WorldNumber(Battle), Node, Endless) == Kind &&
        Campaign.StageOf(Node) == Campaign.BattleInWorld(Battle) && Outcome == CampaignEvents.Resolve(RunId, Battle, Node, Kind, Choice, Seed, Endless).Outcome;
}

public static class CampaignEvents
{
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
        new("Royal Vault", "A royal vault contains exceptional equipment or gold.", "Take Rare+ equipment", "Take 8 coins")
    };

    public static CampaignEventInfo Info(CampaignEventKind kind) => Infos[(int)kind];
    public static Guid ReceiptId(Guid runId, int battle, int node) => EquipmentCatalog.StableId($"{runId:N}:{battle}:{node}:map-event");
    private static Random RandomFor(string key) => new(BitConverter.ToInt32(EquipmentCatalog.StableId(key).ToByteArray(), 0));

    public static CampaignEventKind? EventAt(Guid runId, int world, int node, bool endless = false)
    {
        if (world < 1 || (!endless && world > Campaign.WorldCount) || node < 0 || node >= Campaign.NodesPerWorld) return null;
        int stage = Campaign.StageOf(node);
        if (stage is not (2 or 3)) return null;
        var random = RandomFor($"{runId:N}:{world}:map-events");
        int stageTwoNode = 2 + random.Next(3), stageThreeNode = 5 + random.Next(2);
        int pool = world > Campaign.WorldCount ? Infos.Length : 4;
        int first = random.Next(pool), second = (first + 1 + random.Next(pool - 1)) % pool;
        if (node != (stage == 2 ? stageTwoNode : stageThreeNode)) return null;
        int offset = world > Campaign.WorldCount ? 0 : (world - 1) * 4;
        return (CampaignEventKind)(offset + (stage == 2 ? first : second));
    }

    public static CampaignEventResolution Resolve(Guid runId, int battle, int node, CampaignEventKind kind, int choice, Guid? seed = null, bool endless = false)
    {
        if (choice is < 0 or > 1 || !Enum.IsDefined(kind)) throw new ArgumentException("Invalid event choice.");
        Guid id = ReceiptId(runId, battle, node);
        Guid outcomeId = seed.HasValue ? ReceiptId(seed.Value, battle, node) : id;
        var random = RandomFor($"{outcomeId:N}:choice:{choice}");
        EquipmentItem Equipment(EquipmentRarity minimum) => EquipmentCatalog.EventReward(
            EquipmentCatalog.StableId($"{outcomeId:N}:equipment"), EndlessCampaign.RewardWorld(Campaign.WorldNumber(battle)), minimum)
            with { Id = EquipmentCatalog.StableId($"{id:N}:equipment") };
        Consumable Card(bool spell)
        {
            var pool = (spell ? Enum.GetValues<Consumable>().Where(item => item.IsSpell() &&
                (!item.FixedEssence().HasValue || random.Next(2) == 0)) : ConsumableCatalog.Constellations()).ToArray();
            return pool[random.Next(pool.Length)];
        }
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
            _ => new()
        };
        return new(runId, battle, node, kind, choice, outcome, seed, endless);
    }
}
