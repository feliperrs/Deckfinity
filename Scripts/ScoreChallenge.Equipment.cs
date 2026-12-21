using System;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] public Guid RunId { get; private set; } = Guid.NewGuid();
    [JsonInclude] public EquipmentLoadout Equipment { get; private set; } = new();
    [JsonInclude] public DeckProgress ActiveDeck { get; private set; } = new();
    [JsonIgnore] public EquipmentStats GearStats => Equipment.Stats;

    internal void AssignLegacyRunId(string saveJson) => RunId = EquipmentCatalog.StableId("legacy:" + saveJson);

    public void SetEquipment(EquipmentLoadout loadout)
    {
        if (loadout == null || !loadout.IsValid()) throw new ArgumentException("Invalid equipment loadout.");
        Equipment = new EquipmentLoadout(loadout.Entries);
    }

    public void SetDeckProgress(DeckProgress deck)
    {
        if (deck == null || !deck.IsValid() || deck.Kind != ActiveDeck.Kind) throw new ArgumentException("Invalid deck progression.");
        ActiveDeck = deck;
    }

    public (int Equipment, int Stones, int Deck, int Cards, int Artifacts, int Player) CalculateVictoryExperience()
    {
        int world = RewardWorld;
        string category = Opponent.Category;
        var skills = ActiveDeck.Skills;
        int equipment = DeckSkillTree.EquipmentExperience(skills, EquipmentProgression.VictoryExperience(world, category));
        int stones = DeckSkillTree.StoneExperience(skills, StoneProgression.VictoryExperience(world, category));
        int deck = DeckSkillTree.DeckExperience(skills, DeckProgression.VictoryExperience(world, category));
        int cards = CardProgression.VictoryExperience(world, category);
        int artifacts = ArtifactProgression.VictoryExperience(world, category);
        int player = PlayerProgression.VictoryExperience(world, category);

        deck = ActiveSkills.BonusExperience(ActiveSkill.DeckExperience, deck);
        cards = ActiveSkills.BonusExperience(ActiveSkill.CardExperience, cards);
        artifacts = ActiveSkills.BonusExperience(ActiveSkill.ArtifactExperience, artifacts);
        deck = PassiveSkillTree.BonusExperience(PassiveSkills, 1, deck);
        cards = PassiveSkillTree.BonusExperience(PassiveSkills, 2, cards);
        artifacts = PassiveSkillTree.BonusExperience(PassiveSkills, 3, artifacts);
        equipment = PassiveSkillTree.BonusExperience(PassiveSkills, 4, equipment);
        stones = PassiveSkillTree.BonusExperience(PassiveSkills, 5, stones);
        player = DeckCatalog.BonusExperience(ActiveDeck.Kind, player);
        deck = DeckCatalog.BonusExperience(ActiveDeck.Kind, deck);
        var eventBonus = CurrentEventBonus;

        int Scale(int experience)
        {
            experience = eventBonus.BonusExperience(experience);
            experience = CampaignDifficulty.Experience(experience, Difficulty);
            return IsEndless ? EndlessCampaign.Experience(experience, WorldNumber) : experience;
        }

        return (Scale(equipment), Scale(stones), Scale(deck), Scale(cards), Scale(artifacts), Scale(player));
    }

    public EnemyHit ResolveHit(ScorePreview preview, BattleContext battle, int playedCount, int scoringCount)
    {
        var stats = GearStats + Equipment.AttackSpecializations(battle, playedCount, scoringCount);
        return Opponent.Resolve(preview, battle, playedCount, scoringCount, stats.DamageBonus,
            ScoreMath.Add(stats.ShieldResistance, DeckSkillTree.Resistance(ActiveDeck.Skills) + ActiveSkills.Resistance + PassiveSkillTree.Resistance(PassiveSkills)));
    }
}
