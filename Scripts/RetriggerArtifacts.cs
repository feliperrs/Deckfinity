using System;
using System.Collections.Generic;

public static class RetriggerArtifacts
{
    public static ArtifactInfo RetriggerInfo(this Artifact item) => item switch
    {
        Artifact.Encore => new("Encore", 7, "Repeat the first scoring card", "1st", "216284"),
        Artifact.Finale => new("Finale", 7, "Repeat the last scoring card", "Last", "51448b"),
        Artifact.RoyalEncore => new("Royal Encore", 9, "Repeat scoring face cards", "♛", "85325d"),
        Artifact.LowTide => new("Low Tide", 8, "Repeat scoring 2s through 5s", "2–5", "146459"),
        Artifact.HighTide => new("High Tide", 8, "Repeat scoring 6s through 10s", "6–10", "225a84"),
        Artifact.Resonance => new("Resonance", 8, "Repeat scoring Aces", "A", "923450"),
        Artifact.RunicPulse => new("Runic Pulse", 9, "Repeat scoring cards with a Rune", "◆", "7a4c26"),
        Artifact.ArcanePulse => new("Arcane Pulse", 10, "Repeat once per Enhancement", "✦", "693d89"),
        Artifact.Solitude => new("Solitude", 8, "Play just 1 card to repeat it twice", "+2", "395380"),
        Artifact.Repetition => new("Repetition", 7, "25% to repeat each scoring card", "25%", "225f53"),
        _ => null
    };
}

// Build once from physical scoring cards. Extra activations never trigger another check.
public sealed class ActivationPlan
{
    private readonly Dictionary<Card, List<string>> _repeats = new();
    private readonly Dictionary<Card, List<Artifact?>> _artifactSources = new();
    private readonly Dictionary<Card, List<int>> _artifactSlotSources = new();
    public int Count(Card card) => 1 + _repeats[card].Count;
    public string Source(Card card, int activation) => _repeats[card][activation - 1];
    public Artifact? ArtifactSource(Card card, int activation) => _artifactSources[card][activation - 1];
    public int ArtifactSlotSource(Card card, int activation) => _artifactSlotSources[card][activation - 1];

    public ActivationPlan(IReadOnlyList<Card> scoring, int playedCount, ScoreChallenge run,
        Func<int, int> roll = null)
    {
        var rules = run.Rules;
        foreach (var card in scoring)
        {
            var repeats = new List<string>();
            _repeats.Add(card, repeats);
            var sources = new List<Artifact?>();
            _artifactSources.Add(card, sources);
            var slots = new List<int>();
            _artifactSlotSources.Add(card, slots);
            if (card.Rune == Rune.Echo) { repeats.Add("Echo"); sources.Add(null); slots.Add(-1); }
            if (run.ActiveSkills.RepeatReady && card == scoring[0]) { repeats.Add("Repeat Card"); sources.Add(null); slots.Add(-1); }
            for (int slot = 0; slot < run.Artifacts.Count; slot++)
            {
                if (run.ResolveEffect(slot) is not Artifact item) continue;
                int count = item switch
                {
                    Artifact.Encore when card == scoring[0] => 1,
                    Artifact.Finale when card == scoring[^1] => 1,
                    Artifact.RoyalEncore when rules.IsFace(card) => 1,
                    Artifact.LowTide when card.Rank is >= Rank.Two and <= Rank.Five => 1,
                    Artifact.HighTide when card.Rank is >= Rank.Six and <= Rank.Ten => 1,
                    Artifact.Resonance when card.Rank == Rank.Ace => 1,
                    Artifact.RunicPulse when card.Rune != Rune.None => 1,
                    Artifact.ArcanePulse => card.Enhancements.Count,
                    Artifact.Solitude when playedCount == 1 => 2,
                    Artifact.Repetition when roll != null && roll(100) < 25 => 1,
                    _ => 0
                };
                for (int i = 0; i < count; i++) { repeats.Add(item.Info().Name); sources.Add(item); slots.Add(slot); }
            }
        }
    }
}
