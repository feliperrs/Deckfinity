using Godot;
using System.Collections.Generic;

internal static class BattleScenery
{
    private static readonly Dictionary<string, Texture2D> Textures = new();

    internal static string BiomeKey(string worldName) => worldName switch
    {
        "The Fallen Kingdom" => "Fallen Kingdom",
        "The Arcane Citadel" => "Arcane Citadel",
        _ => worldName
    };

    internal static Texture2D Find(string key)
    {
        if (Textures.TryGetValue(key, out var cached))
            return cached;

        if (key == "Fallen Kingdom")
            return Textures[key] = Game.BattleTexture("FallenKingdomArena");

        using var stream = typeof(BattleScenery).Assembly.GetManifestResourceStream($"Deckfinity.Assets.Biomes.{key}.jpg");
        if (stream == null) return null;

        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        using var image = new Image();
        if (image.LoadJpgFromBuffer(bytes) != Error.Ok) return null;
        return Textures[key] = ImageTexture.CreateFromImage(image);
    }
}
