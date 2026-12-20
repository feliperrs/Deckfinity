using System;
using System.Collections.Generic;
using System.Linq;

public static class EssenceSpells
{
    public static ArtifactEssence? FixedEssence(this Consumable spell) => spell switch
    {
        Consumable.Illuminate => ArtifactEssence.Radiant,
        Consumable.Ascension => ArtifactEssence.Ethereal,
        Consumable.Refraction => ArtifactEssence.Iridescent,
        Consumable.Abyss => ArtifactEssence.Abyssal,
        _ => null
    };

    public static bool IsEssenceSpell(this Consumable spell) =>
        spell == Consumable.Transmute || spell.FixedEssence().HasValue;

    // Only filter new rolls. Saved offers and pack validation use the full catalog.
    public static bool IncludeInRoll(this Consumable spell) =>
        !spell.FixedEssence().HasValue || Random.Shared.Next(2) == 0;

    public static string TargetBlock(this Consumable spell, ArtifactEssence current, bool artifact, bool full)
    {
        if (!spell.IsEssenceSpell()) return "Invalid Spell.";
        if (!artifact && spell == Consumable.Abyss) return "Choose an Artifact.";
        if (spell.FixedEssence() == current) return "Already has this Essence.";
        if (current == ArtifactEssence.Abyssal && full) return "Free an Artifact slot first.";
        return null;
    }
}

public partial class ScoreChallenge
{
    public string EssenceUseBlock(Consumable spell)
    {
        if (CurrentShop == null && spell != Consumable.Abyss) return null;
        bool full = Artifacts.Count >= ArtifactSlots;
        if (Enumerable.Range(0, Artifacts.Count).Any(i => spell.TargetBlock(EssenceAt(i), true, full) == null)) return null;
        if (full && spell != Consumable.Abyss && SlotEssences.ContainsValue(ArtifactEssence.Abyssal))
            return "Free an Artifact slot first.";
        return "Requires an eligible Artifact.";
    }

    // A null slot means Buy & Use. Validate both the source and target before rolling or charging.
    public bool TryCastEssence(Consumable spell, int? slot, List<Card> hand, List<Card> selected,
        Card card, Artifact? artifact, bool confirmed, int artifactIndex = -1)
    {
        if (!spell.IsEssenceSpell() || (card != null) == artifact.HasValue || CurrentShop?.Opening != null)
            return false;
        if (slot is int index)
        {
            if (index < 0 || index >= Consumables.Count || Consumables[index] != spell) return false;
        }
        else if (PurchaseBlock(spell, true) != null) return false;

        int runIndex = -1;
        ArtifactEssence current;
        if (artifact is Artifact item)
        {
            if (artifactIndex < 0) artifactIndex = Artifacts.IndexOf(item);
            if (artifactIndex < 0 || artifactIndex >= Artifacts.Count || Artifacts[artifactIndex] != item) return false;
            current = EssenceAt(artifactIndex);
        }
        else
        {
            if (CurrentShop != null || !hand.Contains(card)) return false;
            runIndex = RunCards.IndexOf(card.RunCopy());
            if (runIndex < 0) return false;
            current = (ArtifactEssence)card.Essence;
        }
        if (spell.TargetBlock(current, artifact.HasValue, Artifacts.Count >= ArtifactSlots) != null ||
            (current != ArtifactEssence.None && !confirmed)) return false;

        var result = spell.FixedEssence();
        if (result == null)
        {
            var choices = Enum.GetValues<ArtifactEssence>().Where(e => e != ArtifactEssence.None &&
                e != current && (artifact.HasValue || e != ArtifactEssence.Abyssal)).ToArray();
            result = choices[Random.Shared.Next(choices.Length)];
        }
        if (artifact.HasValue)
        {
            if (!SetEssenceAt(artifactIndex, result.Value)) return false;
        }
        else
        {
            var updated = card.WithEssence((Essence)result.Value);
            RunCards[runIndex] = updated.RunCopy();
            hand[hand.IndexOf(card)] = updated;
            int selectedIndex = selected.IndexOf(card);
            if (selectedIndex >= 0) selected[selectedIndex] = updated;
        }
        if (!slot.HasValue)
        {
            PayForPurchase(CardPrice(spell.Info().Price));
            CountConsumable(spell, "Purchased");
            CurrentShop.MarkSold(CurrentShop.Find(new ShopOffer(Consumable: spell)));
        }
        CountStat("Spells", spell, artifact.HasValue ? "Artifacts targeted" : "Cards targeted");
        FinishCast(spell, slot);
        return true;
    }
}
