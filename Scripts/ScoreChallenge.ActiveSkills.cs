using System;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] public BattleActiveSkills ActiveSkills { get; private set; } = new();

    public void SetActiveSkills(ActiveSkill?[] slots) => ActiveSkills = new BattleActiveSkills(slots);

    public bool TryActivateSkill(ActiveSkill skill, int cardsInDeck)
    {
        if (Reward != null || Route.Count != Number || !ActiveSkills.TryActivate(skill, cardsInDeck)) return false;
        if (skill == ActiveSkill.QuickCoins) AddCoins(3);
        return true;
    }
}
