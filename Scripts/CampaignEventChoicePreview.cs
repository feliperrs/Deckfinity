using System.Collections.Generic;

internal sealed record CampaignEventChoicePreview(string Details, string Forecast, string Title = null)
{
    // Preview the public possibilities, not the seeded result of a wager.
    internal static CampaignEventChoicePreview For(CampaignEventResolution resolution, int coins)
    {
        var outcome = resolution.Outcome;
        (int Win, int Loss)? wager = (resolution.Kind, resolution.Choice) switch
        {
            (CampaignEventKind.MysticChest, 1) => (8, 0),
            (CampaignEventKind.HiddenPurse, 1) => (6, 0),
            (CampaignEventKind.AbyssalGamble, 1) => (16, -4),
            (CampaignEventKind.FrozenCache, 1) => (10, -2),
            (CampaignEventKind.ChaosWell, 1) => (20, -5),
            _ => null
        };
        if (wager is { } chance)
        {
            string risk = chance.Loss == 0 ? "50%: no coins." : $"50%: lose {-chance.Loss} coins.";
            string requirement = chance.Loss == 0 ? "" : $"\nRequires {-chance.Loss} coins to cover the loss.";
            return new($"50%: gain {chance.Win} coins. {risk}{requirement}",
                $"Possible balance: {Balance(coins, chance.Loss)} or {Balance(coins, chance.Win)} coins", "Take the wager");
        }

        var details = new List<string>();
        var requirements = new List<string>();
        if (outcome.Coins > 0) details.Add($"Gain {outcome.Coins} coins.");
        if (outcome.Coins < 0) details.Add($"Pay {-outcome.Coins} coins.");
        if (outcome.Consumable is Consumable card)
        {
            string category = resolution.Kind switch
            {
                CampaignEventKind.PokerSage => "Tier I Constellation",
                CampaignEventKind.SpiritLibrary => "Tier II Constellation",
                CampaignEventKind.SoulMerchant => "Tier III Constellation",
                _ => card.IsSpell() ? "Spell" : "Constellation"
            };
            details.Add($"Receive a random {category}.");
            requirements.Add("Requires one free consumable slot.");
        }
        if (outcome.Equipment != null)
        {
            string rarity = resolution.Kind switch
            {
                CampaignEventKind.TravelingSmith => "Common or Uncommon",
                CampaignEventKind.RoyalVault or CampaignEventKind.AncientTreasury or CampaignEventKind.VoidTreasury => "Rare or better",
                CampaignEventKind.EternalForge => "Epic or better",
                _ => null
            };
            details.Add(rarity == null ? "Receive random equipment." : $"Receive random equipment ({rarity}).");
            requirements.Add("Requires one free equipment slot.");
        }
        if (outcome.Stone != null)
        {
            details.Add("Receive a random stone.");
            requirements.Add("Requires one free stone slot.");
        }
        if (outcome.Bonus != default)
            details.Add(new CampaignEventOutcome(Bonus: outcome.Bonus).Description() + ".");
        if (outcome.Upgrade is { } upgrade)
        {
            string target = upgrade.Kind switch
            {
                EventUpgradeKind.Rune => "a card without a Rune",
                EventUpgradeKind.Essence => "a card without an Essence",
                _ => "a card with a free Enhancement slot"
            };
            details.Add($"Apply a random {upgrade.Kind} to {target}.");
            if (upgrade.FallbackCoins > 0)
                requirements.Add($"Gain {upgrade.FallbackCoins} coins if no card qualifies.");
        }
        if (details.Count == 0) details.Add("Continue without spending coins or receiving a reward.");
        if (details.Count == 1 && outcome.Coins > 0) details[0] = "Guaranteed reward. Credited to your run balance.";
        string description = string.Join(" ", details);
        if (requirements.Count > 0) description += "\n" + string.Join(" ", requirements);
        string forecast = outcome.Upgrade is { FallbackCoins: > 0 } fallback
            ? $"Balance: {Balance(coins, outcome.Coins)} or {Balance(coins, outcome.Coins + fallback.FallbackCoins)} coins with fallback"
            : $"After confirmation: {Balance(coins, outcome.Coins)} coins";
        return new(description, forecast);
    }

    private static int Balance(int coins, int change) => ScoreMath.ClampCoins((long)coins + change);
}
