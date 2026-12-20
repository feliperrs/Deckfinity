using System;
using System.Collections.Generic;
using System.Linq;

public sealed record DeckInfo(string Name, string Ability, string Requirement, int CardCount);

public static class DeckCatalog
{
    public static IReadOnlyList<DeckKind> Kinds { get; } = Enum.GetValues<DeckKind>();

    public static DeckInfo Info(DeckKind kind) => kind switch
    {
        DeckKind.Standard => new("Standard Deck", "+1 coin per victory", "Available initially", 52),
        DeckKind.Crimson => new("Crimson Deck", "+1 play per battle", "Defeat 1 boss", 52),
        DeckKind.Azure => new("Azure Deck", "+1 discard per battle", "Defeat 1 elite", 52),
        DeckKind.Emerald => new("Emerald Deck", "+1 hand size", "Reach player level 10", 52),
        DeckKind.Tactician => new("Tactician Deck", "+10 Hand Bonus after a discard", "Defeat 3 elites or bosses", 52),
        DeckKind.Fortune => new("Fortune Deck", "+2 victory coins and -1 reroll cost", "Defeat 5 bosses", 52),
        DeckKind.Royal => new("Royal Deck", "+0.25 Mult per scoring J, Q or K activation", "Level 5 face cards to 10", 40),
        DeckKind.Commoner => new("Commoner Deck", "+0.25 Mult per scoring 2–10 activation", "Level 5 numbered cards to 10", 40),
        DeckKind.TwinSuit => new("Twin Suit Deck", "+10 Hand Bonus on Flush, Straight Flush or Royal Flush", "Defeat 10 elites or bosses", 26),
        DeckKind.Arcane => new("Arcane Deck", "+1 consumable slot and 1 starting Spell", "Level 5 Artifacts to 10", 52),
        DeckKind.Shadow => new("Shadow Deck", "+15% damage after a discard", "Complete a campaign", 52),
        DeckKind.Celestial => new("Celestial Deck", "+15% player and deck XP", "Reach player prestige 1", 52),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public static IReadOnlyList<PlayingCard> StartingCards(DeckKind kind) => kind switch
    {
        DeckKind.Royal => PlayingCard.Standard.Where(card => card.Rank >= Rank.Nine)
            .Concat(PlayingCard.Standard.Where(card => card.Rank >= Rank.Jack)).ToArray(),
        DeckKind.Commoner => PlayingCard.Standard.Where(card => card.Rank <= Rank.Ten || card.Rank == Rank.Ace).ToArray(),
        DeckKind.TwinSuit => PlayingCard.Standard.Where(card => card.Suit is Suit.Spades or Suit.Clubs).ToArray(),
        _ => PlayingCard.Standard.ToArray()
    };

    public static bool MeetsRequirement(EquipmentInventory profile, DeckKind kind) => kind switch
    {
        DeckKind.Standard => true,
        DeckKind.Crimson => profile.PlayerSkills.BossClaims.Count >= 1,
        DeckKind.Azure => profile.EliteVictoryClaims.Count > 0 || profile.PlayerPassives.EncounterClaims.Count > profile.PlayerSkills.BossClaims.Count ||
            profile.PlayerExperienceClaims.Values.Any(receipt => receipt.GrantedExperience == 320),
        DeckKind.Emerald => profile.Player.Level >= 10 || profile.Player.Prestige > 0,
        DeckKind.Tactician => RecordedEliteOrBossCount(profile) >= 3,
        DeckKind.Fortune => profile.PlayerSkills.BossClaims.Count >= 5,
        DeckKind.Royal => profile.Cards.Count(card => (card.Identity.Rank is Rank.Jack or Rank.Queen or Rank.King) && (card.Level >= 10 || card.Prestige > 0)) >= 5,
        DeckKind.Commoner => profile.Cards.Count(card => card.Identity.Rank is >= Rank.Two and <= Rank.Ten && (card.Level >= 10 || card.Prestige > 0)) >= 5,
        DeckKind.TwinSuit => RecordedEliteOrBossCount(profile) >= 10,
        DeckKind.Arcane => profile.ArtifactLevels.Count(artifact => artifact.Level >= 10 || artifact.Prestige > 0) >= 5,
        DeckKind.Shadow => profile.CompletedCampaigns.Count > 0 || profile.PlayerExperienceClaims.Values.Any(receipt => receipt.GrantedExperience == 800),
        DeckKind.Celestial => profile.Player.Prestige >= 1,
        _ => false
    };

    private static int RecordedEliteOrBossCount(EquipmentInventory profile) => Math.Max(profile.PlayerPassives.EncounterClaims.Count,
        ScoreMath.ClampCoins((long)profile.PlayerSkills.BossClaims.Count + profile.EliteVictoryClaims.Count));

    public static int Plays(DeckKind kind) => kind == DeckKind.Crimson ? 1 : 0;
    public static int Discards(DeckKind kind) => kind == DeckKind.Azure ? 1 : 0;
    public static int HandSize(DeckKind kind) => kind == DeckKind.Emerald ? 1 : 0;
    public static int ConsumableSlots(DeckKind kind) => kind == DeckKind.Arcane ? 1 : 0;
    public static int RerollDiscount(DeckKind kind) => kind == DeckKind.Fortune ? 1 : 0;
    public static int VictoryCoins(DeckKind kind) => kind == DeckKind.Standard ? 1 : kind == DeckKind.Fortune ? 2 : 0;
    public static decimal DamageFactor(DeckKind kind, bool discarded) => kind == DeckKind.Shadow && discarded ? 1.15m : 1m;
    public static int HandBonus(DeckKind kind, string combination, bool discarded) => kind switch
    {
        DeckKind.Tactician when discarded => 10,
        DeckKind.TwinSuit when combination is "Flush" or "Straight Flush" or "Royal Flush" => 10,
        _ => 0
    };

    public static decimal Multiplier(DeckKind kind, IReadOnlyList<Card> scoringCards, ActivationPlan plan) => kind switch
    {
        DeckKind.Royal => 0.25m * scoringCards.Where(card => card.Rank is Rank.Jack or Rank.Queen or Rank.King).Sum(plan.Count),
        DeckKind.Commoner => 0.25m * scoringCards.Where(card => card.Rank is >= Rank.Two and <= Rank.Ten).Sum(plan.Count),
        _ => 0m
    };

    public static int BonusExperience(DeckKind kind, int experience) => kind == DeckKind.Celestial
        ? ScoreMath.ClampCoins(((long)experience * 115 + 50) / 100) : experience;
}
