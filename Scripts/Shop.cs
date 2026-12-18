using System.Collections.Generic;

public enum Upgrade
{
    ExtraPlay, ExtraDiscard, BiggerHand
}

public class Shop
{
    [System.Text.Json.Serialization.JsonInclude]
    internal HashSet<Upgrade> Purchased { get; private set; } = new();

    public static int Price(Upgrade item) => item switch
    {
        Upgrade.ExtraPlay => 10,
        Upgrade.ExtraDiscard => 5,
        Upgrade.BiggerHand => 8,
        _ => throw new System.ArgumentOutOfRangeException(nameof(item))
    };

    public bool IsSold(Upgrade item) => Purchased.Contains(item);

    public bool TryBuy(Upgrade item, int coins)
    {
        if (coins < Price(item) || IsSold(item))
            return false;

        Purchased.Add(item);
        return true;
    }
}
