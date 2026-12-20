using System;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] public BattleActiveSkills ActiveSkills { get; private set; } = new();

    public void SetActiveSkills(ActiveSkill?[] slots) => ActiveSkills = new BattleActiveSkills(slots);

    public bool TryActivateSkill(ActiveSkill skill, int cardsInDeck)
    {
        if (Reward != null || Route.Count != Number || !ActiveSkills.TryActivate(skill, cardsInDeck)) return false;
        Statistics?.Use("Active skills", skill.ToString(), Number);
        CountStat("Active skills", skill, "Activations");
        if (skill == ActiveSkill.ExtraDiscard) CountStat("Active skills", skill, "Discards granted");
        if (skill == ActiveSkill.ExtraPlay) CountStat("Active skills", skill, "Plays granted");
        if (skill == ActiveSkill.QuickCoins) { AddCoins(3); AddStat("Active skills", skill, "Coins", 3); }
        return true;
    }
}
