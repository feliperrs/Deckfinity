public record BattleHand(string Combination, decimal Damage,
    [property: System.Text.Json.Serialization.JsonConverter(typeof(PrestigeJsonConverter))] System.Numerics.BigInteger ExactDamage = default)
{
    [System.Text.Json.Serialization.JsonIgnore] public System.Numerics.BigInteger DamageAmount => ExactDamage > 0 ? ExactDamage : new System.Numerics.BigInteger(Damage);
}

public partial class Game
{
    private readonly System.Collections.Generic.List<BattleHand> _battleHands = new();
}
