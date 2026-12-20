using System;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] public PassiveSkillRanks PassiveSkills { get; private set; }

    public void SetPassiveSkills(PassiveSkillRanks ranks)
    {
        if (!ranks.IsValid()) throw new ArgumentException("Invalid passive skill ranks.");
        PassiveSkills = ranks;
    }
}
