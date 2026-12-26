using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] public List<MagicCardProgress> MagicProgressSnapshot { get; private set; } = new();
    [JsonInclude] public int MagicBoostBattle { get; private set; }
    [JsonInclude] public List<MagicCardIdentity> MagicBoostCards { get; private set; } = new();

    internal void SetMagicProgress(IEnumerable<MagicCardProgress> progress) => MagicProgressSnapshot = progress.ToList();

    internal bool HasValidMagicProgress() => MagicProgressSnapshot != null && MagicBoostCards != null &&
        MagicProgressSnapshot.All(card => card?.IsValid() == true) &&
        MagicProgressSnapshot.Select(card => card.Identity).Distinct().Count() == MagicProgressSnapshot.Count &&
        MagicBoostBattle >= 0 && (long)MagicBoostBattle <= (long)Number + 1 &&
        (MagicBoostBattle > 0 || MagicBoostCards.Count == 0) &&
        MagicBoostCards.All(card => card.Family != MagicCardFamily.Blessing && MagicCardIdentity.Catalog.Contains(card)) &&
        MagicBoostCards.Select(card => card.Family).Distinct().Count() == MagicBoostCards.Count;

    internal MagicCardProgress MagicProgressAt(MagicCardIdentity identity) =>
        MagicProgressSnapshot.Find(card => card.Identity == identity) ?? new MagicCardProgress(identity);

    internal string MagicProgressTip(MagicCardIdentity identity)
    {
        var card = MagicProgressAt(identity);
        return $"Lv. {card.Level} · Prestige {card.Prestige} · {card.BonusDisplay()} mastery";
    }

    private void RecordMagicActivation(MagicCardIdentity identity)
    {
        CountStat(identity.Category, identity.StatId, MagicCardProgress.ActivationMetric);
        if (identity.Family == MagicCardFamily.Blessing) return;
        int targetBattle = Reward == null || Number == int.MaxValue ? Number : Number + 1;
        if (MagicBoostBattle != targetBattle)
        {
            MagicBoostBattle = targetBattle;
            MagicBoostCards.Clear();
        }
        int existing = MagicBoostCards.FindIndex(card => card.Family == identity.Family);
        if (existing < 0) MagicBoostCards.Add(identity);
        else if (MagicProgressAt(identity).BonusSteps > MagicProgressAt(MagicBoostCards[existing]).BonusSteps)
            MagicBoostCards[existing] = identity;
    }

    private decimal MagicCombatBonus(MagicCardFamily family)
    {
        if (family == MagicCardFamily.Blessing)
            return BlessingPurchased ? MagicProgressAt(MagicCardIdentity.Of(WorldBlessing)).CombatBonus : 0;
        if (MagicBoostBattle == Number)
            foreach (var identity in MagicBoostCards)
                if (identity.Family == family) return MagicProgressAt(identity).CombatBonus;
        return 0;
    }
}
