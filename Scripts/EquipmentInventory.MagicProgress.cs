using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Serialization;

public sealed partial class EquipmentInventory
{
    [JsonInclude] public List<MagicCardProgress> MagicCardLevels { get; private set; } = new();

    private bool ValidMagicProgress() => MagicCardLevels != null && MagicCardLevels.All(card => card?.IsValid() == true) &&
        MagicCardLevels.Select(card => card.Identity).Distinct().Count() == MagicCardLevels.Count;

    public MagicCardProgress MagicCardAt(MagicCardIdentity identity) =>
        MagicCardLevels.Find(card => card.Identity == identity) ?? new MagicCardProgress(identity);

    public bool TryPrestigeMagicCard(MagicCardIdentity identity)
    {
        int index = MagicCardLevels.FindIndex(card => card.Identity == identity);
        if (index < 0 || MagicCardLevels[index].Level != MagicCardProgress.MaxLevel) return false;
        var card = MagicCardLevels[index];
        MagicCardLevels[index] = card with { Level = 1, Experience = 0, Prestige = card.Prestige + 1 };
        Statistics.Career.Count(identity.Category, identity.StatId, "Prestiges");
        return true;
    }

    public bool SaveRunStatistics(RunStatistics run) => SaveRunStatistics(run, null);

    internal bool SaveRunStatistics(RunStatistics run, List<MagicMasteryGain> gains)
    {
        if (run == null) return false;
        Statistics.Runs.TryGetValue(run.RunId, out var previous);
        if (!Statistics.Update(run)) return false;

        // The checkpoint and its XP are saved in the same transaction. A replay can only award the delta.
        foreach (var identity in MagicCardIdentity.Catalog)
        {
            string key = StatisticsBook.Key(identity.Category, identity.StatId);
            if (!run.Book.Rows.TryGetValue(key, out var row)) continue;
            BigInteger oldCount = previous?.Book.Rows.GetValueOrDefault(key)?.Get(MagicCardProgress.ActivationMetric) ?? 0;
            BigInteger uses = row.Get(MagicCardProgress.ActivationMetric) - oldCount;
            if (uses <= 0) continue;
            BigInteger xp = uses * identity.ExperiencePerUse;
            int index = MagicCardLevels.FindIndex(card => card.Identity == identity);
            var current = index < 0 ? new MagicCardProgress(identity) : MagicCardLevels[index];
            var next = current.Gain(xp);
            if (gains != null && next != current)
            {
                int appliedExperience = next.Experience - current.Experience;
                for (int level = current.Level; level < next.Level; level++)
                    appliedExperience += MagicCardProgress.RequiredExperience(level);
                gains.Add(new MagicMasteryGain(current, next, appliedExperience));
            }
            if (index < 0) MagicCardLevels.Add(next);
            else MagicCardLevels[index] = next;
            Statistics.Career.Add(identity.Category, identity.StatId, "Mastery XP granted", xp);
        }
        return true;
    }
}
