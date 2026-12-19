using System.Collections.Generic;
using System.Linq;

public static class CopyArtifacts
{
    public static ArtifactInfo CopyInfo(this Artifact item) => item switch
    {
        Artifact.Mimic => new("Mimic", 10, "Copy the Artifact to the right", "→", "216284"),
        Artifact.Reflection => new("Reflection", 10, "Copy the Artifact to the left", "←", "793c68"),
        Artifact.Mastermind => new("Mastermind", 12, "Copy the leftmost Artifact", "⇤", "225f53"),
        Artifact.Doppelganger => new("Doppelganger", 12, "Copy the rightmost Artifact", "⇥", "85325d"),
        _ => null
    };
}

public partial class ScoreChallenge
{
    // After visiting every slot, another hop can only leave the row or revisit a slot.
    internal Artifact? ResolveEffect(int index)
    {
        for (int step = 0; step < Artifacts.Count && index >= 0 && index < Artifacts.Count; step++)
        {
            switch (Artifacts[index])
            {
                case Artifact.Mimic: index++; break;
                case Artifact.Reflection: index--; break;
                case Artifact.Mastermind: index = 0; break;
                case Artifact.Doppelganger: index = Artifacts.Count - 1; break;
                default: return Artifacts[index];
            }
        }
        return null;
    }

    internal IEnumerable<Artifact> ActiveEffects()
    {
        for (int i = 0; i < Artifacts.Count; i++)
            if (ResolveEffect(i) is Artifact effect) yield return effect;
    }

    internal int EffectCount(Artifact item) => ActiveEffects().Count(effect => effect == item);

    internal int PlaysAfterSale(Artifact item)
    {
        var preview = (ScoreChallenge)MemberwiseClone();
        preview.Artifacts = new(Artifacts);
        preview.SoldPenalties = new(SoldPenalties);
        preview.ArtifactEssences = new(ArtifactEssences);
        preview.EvolutionCounts = new(EvolutionCounts);
        preview.DiscardCharges = new(DiscardCharges);
        preview.TrySell(item);
        return preview.PlayLimit;
    }

    internal string CopyStatus(int index)
    {
        if (Artifacts[index].CopyInfo() == null) return null;
        if (ResolveEffect(index) is not Artifact target) return "Inactive: no valid target";
        if (target == Artifact.PhoenixHeart) return "Phoenix Heart has one shared use";
        if (target == Artifact.HourglassOfEternity) return "Hourglass of Eternity converts each discard only once";
        var info = target.Info();
        return $"Copying {info.Name} · {info.Effect}";
    }
}
