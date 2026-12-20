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

    public EnemyHit ResolveHit(ScorePreview preview, BattleContext battle, int playedCount, int scoringCount)
    {
        var stats = GearStats + Equipment.AttackSpecializations(battle, playedCount, scoringCount);
        return Opponent.Resolve(preview, battle, playedCount, scoringCount, stats.DamageBonus,
            ScoreMath.Add(stats.ShieldResistance, DeckSkillTree.Resistance(ActiveDeck.Skills) + ActiveSkills.Resistance + PassiveSkillTree.Resistance(PassiveSkills)));
    }
}
