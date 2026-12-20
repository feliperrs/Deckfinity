using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Serialization;

public enum ActiveSkillBranch { Power, Endurance, Mastery, Fortune, Progression }
public enum ActiveSkill
{
    PowerPoints, PowerMultiplier, PowerDamage,
    ExtraDiscard, ExtraPlay, Guard,
    DrawTwo, FreeDiscard, RepeatCard,
    QuickCoins, VictoryCoins, VictoryPercent,
    CardExperience, ArtifactExperience, DeckExperience
}

public sealed record ActiveSkillInfo(string Name, string Effect);

public static class ActiveSkillTree
{
    public const int SlotCount = 3;
    public const int ResetPrice = 5;
    private static readonly ActiveSkillInfo[] Infos =
    {
        new("Power Points", "+20 Card Points next attack"), new("Power Mult", "+1 Mult next attack"),
        new("Power Strike", "+25% damage next attack"), new("Extra Discard", "+1 discard"),
        new("Extra Play", "+1 play"), new("Guard", "+15% resistance next attack"),
        new("Draw Two", "Draw two cards from the deck"), new("Free Discard", "Next paid discard is free"),
        new("Repeat Card", "Repeat first scoring card next attack"), new("Quick Coins", "+3 coins immediately"),
        new("Victory Coins", "+5 coins on victory"), new("Victory Fortune", "+10% coins on victory"),
        new("Card XP", "+25% card XP on victory"), new("Artifact XP", "+25% Artifact XP on victory"),
        new("Deck XP", "+25% deck XP on victory")
    };

    public static ActiveSkillInfo Info(ActiveSkill skill) => Infos[(int)skill];
    public static int Cost(ActiveSkill skill) => (int)skill % 3 + 1;
    public static ActiveSkill SkillAt(ActiveSkillBranch branch, int rank) => (ActiveSkill)((int)branch * 3 + rank - 1);
    public static bool HasPrerequisite(HashSet<ActiveSkill> learned, ActiveSkill skill) =>
        Cost(skill) == 1 || learned.Contains((ActiveSkill)((int)skill - 1));
    public static bool ValidLoadout(ActiveSkill?[] slots) => slots != null && slots.Length == SlotCount &&
        slots.All(skill => !skill.HasValue || Enum.IsDefined(skill.Value)) &&
        slots.Where(skill => skill.HasValue).Distinct().Count() == slots.Count(skill => skill.HasValue);
    public static bool IsAttackSkill(ActiveSkill skill) => skill is ActiveSkill.PowerPoints or ActiveSkill.PowerMultiplier or
        ActiveSkill.PowerDamage or ActiveSkill.Guard or ActiveSkill.RepeatCard;
}

public sealed class PlayerActiveSkills
{
    [JsonInclude] public HashSet<Guid> BossClaims { get; private set; } = new();
    [JsonInclude] public HashSet<ActiveSkill> Learned { get; private set; } = new();
    [JsonInclude] public ActiveSkill?[] Slots { get; private set; } = new ActiveSkill?[ActiveSkillTree.SlotCount];
    [JsonInclude, JsonConverter(typeof(PrestigeJsonConverter))] public BigInteger LevelPoints { get; private set; }
    [JsonIgnore] public BigInteger Earned => BossClaims.Count + LevelPoints;
    [JsonIgnore] public int Spent => Learned.Sum(ActiveSkillTree.Cost);
    [JsonIgnore] public BigInteger Available => Earned - Spent;

    public bool IsValid() => BossClaims != null && !BossClaims.Contains(Guid.Empty) && Learned != null &&
        Learned.All(skill => Enum.IsDefined(skill) && ActiveSkillTree.HasPrerequisite(Learned, skill)) &&
        LevelPoints.Sign >= 0 && Available >= 0 && ActiveSkillTree.ValidLoadout(Slots) && Slots.All(skill => !skill.HasValue || Learned.Contains(skill.Value));

    internal void SetLevelPoints(BigInteger points) => LevelPoints = points;

    public bool TryAward(Guid id) => id != Guid.Empty && BossClaims.Add(id);
    public bool CanLearn(ActiveSkill skill) => Enum.IsDefined(skill) && !Learned.Contains(skill) &&
        ActiveSkillTree.HasPrerequisite(Learned, skill) && Available >= ActiveSkillTree.Cost(skill);
    public bool TryLearn(ActiveSkill skill) => CanLearn(skill) && Learned.Add(skill);
    public bool TryEquip(int slot, ActiveSkill? skill)
    {
        if (slot < 0 || slot >= Slots.Length || (skill.HasValue && !Learned.Contains(skill.Value)) || Slots[slot] == skill) return false;
        if (skill.HasValue)
        {
            int previous = Array.IndexOf(Slots, skill);
            if (previous >= 0) Slots[previous] = null;
        }
        Slots[slot] = skill;
        return true;
    }

    internal void Reset()
    {
        Learned.Clear();
        Array.Clear(Slots);
    }
}

public sealed class BattleActiveSkills
{
    [JsonInclude] public ActiveSkill?[] Slots { get; private set; } = new ActiveSkill?[ActiveSkillTree.SlotCount];
    [JsonInclude] public HashSet<ActiveSkill> Used { get; private set; } = new();
    [JsonInclude] public HashSet<ActiveSkill> Pending { get; private set; } = new();

    public BattleActiveSkills() { }
    public BattleActiveSkills(ActiveSkill?[] slots)
    {
        if (!ActiveSkillTree.ValidLoadout(slots)) throw new ArgumentException("Invalid active skill loadout.");
        Slots = slots.ToArray();
    }

    public bool IsValid() => ActiveSkillTree.ValidLoadout(Slots) && Used != null && Pending != null &&
        Used.All(skill => Slots.Contains(skill)) && Pending.All(skill => Used.Contains(skill) &&
            (ActiveSkillTree.IsAttackSkill(skill) || skill == ActiveSkill.FreeDiscard));

    public bool CanActivate(ActiveSkill skill, int cardsInDeck) => Enum.IsDefined(skill) && Slots.Contains(skill) &&
        !Used.Contains(skill) && (skill != ActiveSkill.DrawTwo || cardsInDeck >= 2);

    public bool TryActivate(ActiveSkill skill, int cardsInDeck)
    {
        if (!CanActivate(skill, cardsInDeck)) return false;
        Used.Add(skill);
        if (ActiveSkillTree.IsAttackSkill(skill) || skill == ActiveSkill.FreeDiscard) Pending.Add(skill);
        return true;
    }

    [JsonIgnore] public int AddedPlays => Used.Contains(ActiveSkill.ExtraPlay) ? 1 : 0;
    [JsonIgnore] public int AddedDiscards => Used.Contains(ActiveSkill.ExtraDiscard) ? 1 : 0;
    [JsonIgnore] public bool FreeDiscardReady => Pending.Contains(ActiveSkill.FreeDiscard);
    [JsonIgnore] public bool RepeatReady => Pending.Contains(ActiveSkill.RepeatCard);
    [JsonIgnore] public int Points => Pending.Contains(ActiveSkill.PowerPoints) ? 20 : 0;
    [JsonIgnore] public decimal Mult => Pending.Contains(ActiveSkill.PowerMultiplier) ? 1m : 0m;
    [JsonIgnore] public decimal DamageFactor => Pending.Contains(ActiveSkill.PowerDamage) ? 1.25m : 1m;
    [JsonIgnore] public decimal Resistance => Pending.Contains(ActiveSkill.Guard) ? 0.15m : 0m;
    [JsonIgnore] public int FlatVictoryCoins => Used.Contains(ActiveSkill.VictoryCoins) ? 5 : 0;
    public int VictoryPercentage(int subtotal) => Used.Contains(ActiveSkill.VictoryPercent) ? (int)(((long)subtotal + 5) / 10) : 0;
    public int BonusExperience(ActiveSkill skill, int experience) => Used.Contains(skill)
        ? ScoreMath.ClampCoins(((long)experience * 125 + 50) / 100) : experience;
    public void ConsumeAttack() => Pending.RemoveWhere(ActiveSkillTree.IsAttackSkill);
    public bool ConsumeFreeDiscard() => Pending.Remove(ActiveSkill.FreeDiscard);
}
