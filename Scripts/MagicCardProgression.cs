using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Serialization;

public enum MagicCardFamily { Spell, Constellation, Blessing, ForbiddenMagic }

internal sealed record MagicMasteryGain(MagicCardProgress Before, MagicCardProgress After, int AppliedExperience);

public readonly record struct MagicCardIdentity(MagicCardFamily Family, int Id)
{
    public static MagicCardIdentity Of(Consumable item) => new(item.IsSpell() ? MagicCardFamily.Spell : MagicCardFamily.Constellation, (int)item);
    public static MagicCardIdentity Of(Blessing item) => new(MagicCardFamily.Blessing, (int)item);
    public static MagicCardIdentity Of(ForbiddenMagic item) => new(MagicCardFamily.ForbiddenMagic, (int)item);

    [JsonIgnore] public string Category => Family switch
    {
        MagicCardFamily.Spell => "Spells", MagicCardFamily.Constellation => "Constellations",
        MagicCardFamily.Blessing => "Blessings", _ => "Forbidden Magic"
    };

    [JsonIgnore] public string StatId => Family switch
    {
        MagicCardFamily.Blessing => ((Blessing)Id).ToString(),
        MagicCardFamily.ForbiddenMagic => ((ForbiddenMagic)Id).ToString(),
        _ => ((Consumable)Id).ToString()
    };

    [JsonIgnore] public string Name => Family switch
    {
        MagicCardFamily.Blessing => ((Blessing)Id).Info().Name,
        MagicCardFamily.ForbiddenMagic => ((ForbiddenMagic)Id).DisplayName(),
        _ => ((Consumable)Id).DisplayName()
    };

    [JsonIgnore] public int ExperiencePerUse => Family switch
    {
        MagicCardFamily.Spell => 40, MagicCardFamily.Constellation => 60,
        MagicCardFamily.Blessing => 40, _ => 100
    };

    public static IReadOnlyList<MagicCardIdentity> Catalog { get; } = Enum.GetValues<Consumable>().Select(Of)
        .Concat(Enum.GetValues<Blessing>().Select(Of)).Concat(Enum.GetValues<ForbiddenMagic>().Select(Of)).ToArray();
}

public sealed record MagicCardProgress(MagicCardIdentity Identity, int Level = 1, int Experience = 0,
    [property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger Prestige = default)
{
    public const string ActivationMetric = "Magic mastery activations";
    public const int MaxLevel = 100;
    [JsonIgnore] public BigInteger BonusSteps => Prestige * 5 + Level / 5;

    public bool IsValid() => MagicCardIdentity.Catalog.Contains(Identity) && Prestige >= 0 &&
        Level is >= 1 and <= MaxLevel && Experience >= 0 &&
        (Level == MaxLevel ? Experience == 0 : Experience < RequiredExperience(Level));

    public static int RequiredExperience(int level) => level == MaxLevel ? 0 : CardProgression.RequiredExperience(level);

    public MagicCardProgress Gain(BigInteger xp)
    {
        int level = Level;
        BigInteger remaining = Experience + xp;
        while (level < MaxLevel && remaining >= RequiredExperience(level))
        {
            remaining -= RequiredExperience(level);
            level++;
        }
        return this with { Level = level, Experience = level == MaxLevel ? 0 : (int)remaining };
    }

    public string BonusDisplay(bool includeUnit = true) => Identity.Family switch
    {
        MagicCardFamily.Spell => $"+{BonusSteps}" + (includeUnit ? " Card Points" : ""),
        MagicCardFamily.Constellation => $"+{BonusSteps * 2}" + (includeUnit ? " Hand Bonus" : ""),
        MagicCardFamily.Blessing => $"+{BigInteger.DivRem(BonusSteps, 10, out var tenths)}.{tenths}" + (includeUnit ? " Mult" : ""),
        _ => $"+{BigInteger.DivRem(BonusSteps, 4, out var quarters)}.{(int)quarters * 25:00}%" + (includeUnit ? " damage" : "")
    };

    internal decimal CombatBonus => Identity.Family switch
    {
        MagicCardFamily.Spell => DeckProgression.CombatBonus(BonusSteps * 200),
        MagicCardFamily.Constellation => DeckProgression.CombatBonus(BonusSteps * 400),
        MagicCardFamily.Blessing => DeckProgression.CombatBonus(BonusSteps * 20),
        _ => PlayerProgression.CombatBonus(BonusSteps)
    };
}
