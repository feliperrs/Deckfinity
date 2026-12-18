using System;
using System.Text.Json.Serialization;

public enum Enhancement { None, Empowered, Arcane, Golden, Steel, Crystal, Lucky, Wild }

// Value equality keeps two otherwise identical cards with different finishes distinct.
public readonly record struct EnhancementSlots(Enhancement First = default,
    Enhancement Second = default, Enhancement Third = default, int ExtraSlots = 0)
{
    [JsonIgnore] public int Capacity => 1 + ExtraSlots;
    [JsonIgnore] public int Count => Third != 0 ? 3 : Second != 0 ? 2 : First != 0 ? 1 : 0;
    [JsonIgnore] public bool Full => Count == Capacity;
    public Enhancement this[int index] => index switch
    {
        0 => First, 1 => Second, 2 => Third,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    public bool IsValid() => ExtraSlots is >= 0 and <= 2 && Count <= Capacity && Copies(Enhancement.Crystal) <= 1 &&
        Copies(Enhancement.Wild) <= 1 && Enum.IsDefined(First) && Enum.IsDefined(Second) && Enum.IsDefined(Third) &&
        (Second == 0 || First != 0) && (Third == 0 || Second != 0);

    public EnhancementSlots Apply(Enhancement effect, int? replacement)
    {
        if (!IsValid() || effect == Enhancement.None || !Enum.IsDefined(effect) || !CanReceive(effect) ||
            Full != replacement.HasValue || replacement < 0 || replacement >= Count)
            throw new InvalidOperationException("Invalid enhancement slot.");
        return (replacement ?? Count) switch
        {
            0 => this with { First = effect },
            1 => this with { Second = effect },
            _ => this with { Third = effect }
        };
    }

    public int Copies(Enhancement effect) =>
        (First == effect ? 1 : 0) + (Second == effect ? 1 : 0) + (Third == effect ? 1 : 0);

    public bool CanReceive(Enhancement effect) => effect is Enhancement.Crystal or Enhancement.Wild
        ? Copies(effect) == 0 : !Full || Copies(effect) < Capacity;

    public static string Describe(Enhancement effect) => effect switch
    {
        Enhancement.Empowered => "Empowered  +30 pts",
        Enhancement.Arcane => "Arcane  +4 mult",
        Enhancement.Golden => "Golden  +3 on win",
        Enhancement.Steel => "Steel  ×1.5 if held",
        Enhancement.Crystal => "Crystal  ×2 mult",
        Enhancement.Lucky => "Lucky  +20 mult / coins",
        Enhancement.Wild => "Wild  ·  Any suit",
        _ => ""
    };
}
