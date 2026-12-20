using System;
using System.Linq;

public static class TransformationArtifacts
{
    public static ArtifactInfo TransformationInfo(this Artifact item) => item switch
    {
        Artifact.Blacksmith => new("Blacksmith", 7, "15% per scoring card to add Empowered", "15%", "923450"),
        Artifact.Arcanist => new("Arcanist", 7, "15% per scoring card to add Arcane", "15%", "51448b"),
        Artifact.MidasTouch => new("Midas Touch", 8, "10% per discarded card to add Golden", "10%", "85511d"),
        Artifact.FortuneWeaver => new("Fortune Weaver", 7, "15% per scoring card to add Lucky", "15%", "225f53"),
        Artifact.Runemaster => new("Runemaster", 9, "10% per scoring card to add a missing Rune", "10%", "216284"),
        Artifact.MysticForge => new("Mystic Forge", 10, "5% per scoring card to add a missing Essence", "5%", "85325d"),
        Artifact.Ascendant => new("Ascendant", 8, "20% per scoring card to raise rank by 1 (A → 2)", "20%", "245779"),
        Artifact.Evolution => new("Evolution", 8, "Add a random Enhancement to the first scoring card each battle", "1st", "793c68"),
        Artifact.Replicator => new("Replicator", 9, "20% to duplicate a card played alone", "20%", "455399"),
        Artifact.Purifier => new("Purifier", 7, "On victory, remove a lowest-rank card unless only one remains", "−1", "87374b"),
        _ => null
    };
}

public partial class ScoreChallenge
{
    internal Func<int, int> TransformationRoll { get; set; } = Random.Shared.Next;

    private PlayingCard Enhance(PlayingCard card, Enhancement effect, int chance)
    {
        var slots = card.Enhancements;
        if (slots.Full || (chance < 100 && TransformationRoll(100) >= chance)) return card;
        if (effect == Enhancement.None)
        {
            var choices = Enum.GetValues<Enhancement>()
                .Where(e => e != Enhancement.None && slots.CanReceive(e)).ToArray();
            effect = choices[TransformationRoll(choices.Length)];
        }
        return card with { Enhancements = slots.Apply(effect, null) };
    }

    private Card StoreTransformation(Card original, PlayingCard result)
    {
        var before = original.RunCopy();
        if (result == before) return original;
        int index = RunCards.IndexOf(before);
        if (index < 0) return original;
        RunCards[index] = result;
        return result.CreateCopy();
    }

    internal Card TransformDiscardedCard(Card card)
    {
        if (!Artifacts.Contains(Artifact.MidasTouch)) return card;
        var result = card.RunCopy();
        for (int i = EffectCount(Artifact.MidasTouch); i > 0; i--)
        {
            var before = result;
            result = Enhance(result, Enhancement.Golden, 10);
            if (result != before) CountStat("Artifacts", Artifact.MidasTouch, "Activations");
        }
        return StoreTransformation(card, result);
    }

    private Card TransformScoringCard(Card card, bool first, bool alone, Deck drawPile)
    {
        var result = card.RunCopy();
        foreach (var effect in ActiveEffects())
        {
            var before = result;
            switch (effect)
            {
                case Artifact.Blacksmith: result = Enhance(result, Enhancement.Empowered, 15); break;
                case Artifact.Arcanist: result = Enhance(result, Enhancement.Arcane, 15); break;
                case Artifact.FortuneWeaver: result = Enhance(result, Enhancement.Lucky, 15); break;
                case Artifact.Evolution when first: result = Enhance(result, Enhancement.None, 100); break;
                case Artifact.Runemaster when result.Rune == Rune.None && TransformationRoll(100) < 10:
                    result = result with { Rune = (Rune)(1 + TransformationRoll(Enum.GetValues<Rune>().Length - 1)) };
                    break;
                case Artifact.MysticForge when result.Essence == Essence.None && TransformationRoll(100) < 5:
                    result = result with { Essence = (Essence)(1 + TransformationRoll(Enum.GetValues<Essence>().Length - 1)) };
                    break;
                case Artifact.Ascendant when TransformationRoll(100) < 20:
                    result = result with { Rank = result.Rank == Rank.Ace ? Rank.Two : result.Rank + 1 };
                    break;
                case Artifact.Replicator when alone && TransformationRoll(100) < 20:
                    // Snapshot the card at this point in the Artifact row, just like Duplicate.
                    var replica = AcquirePlayingCard(result);
                    drawPile?.InsertRandomly(replica.CreateCopy());
                    CountStat("Artifacts", effect, "Activations");
                    break;
            }
            if (result != before) CountStat("Artifacts", effect, "Activations");
        }
        return StoreTransformation(card, result);
    }

    private void PurifyDeck()
    {
        for (int i = EffectCount(Artifact.Purifier); i > 0 && DeckSize > 1; i--)
        {
            var lowest = RunCards.Min(c => c.Rank);
            var choices = RunCards.Where(c => c.Rank == lowest).ToArray();
            RunCards.Remove(choices[TransformationRoll(choices.Length)]);
            CountStat("Artifacts", Artifact.Purifier, "Activations");
            Grow(Artifact.Executioner);
        }
    }
}
