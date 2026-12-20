using System;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

public static class PrestigeProgression
{
    public static BigInteger PotencyPercent(int level, BigInteger prestige) => 100 + level - 1 + 10 * prestige;

    public static decimal CombatPotency(BigInteger percent) =>
        (decimal)BigInteger.Min(percent, new BigInteger(decimal.MaxValue)) / 100m;
}

// Prestige has no game-defined maximum. Store its arbitrary-precision counter losslessly.
public sealed class PrestigeJsonConverter : JsonConverter<BigInteger>
{
    public override BigInteger Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string value;
        if (reader.TokenType == JsonTokenType.String)
            value = reader.GetString();
        else if (reader.TokenType == JsonTokenType.Number)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            value = document.RootElement.GetRawText();
        }
        else throw new JsonException("Invalid prestige.");
        if (!BigInteger.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var prestige) ||
            prestige.Sign < 0)
            throw new JsonException("Invalid prestige.");
        return prestige;
    }

    public override void Write(Utf8JsonWriter writer, BigInteger value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
}
