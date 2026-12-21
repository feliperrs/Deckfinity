using Godot;
using System.Collections.Generic;

// Cache only recently used art textures. The illustrations are embedded so a clean checkout
// can load them without relying on editor-generated import files.
internal static class ArtifactArt
{
    private const int CacheCapacity = 64;
    private static readonly Dictionary<(string Category, int Id), Texture2D> Cache = new();
    private static readonly LinkedList<(string Category, int Id)> Recent = new();
    private static readonly HashSet<(string Category, int Id)> Missing = new();
    private static Texture2D _frame;
    private static bool _frameLoaded;
    private static Texture2D _spellFrame;
    private static bool _spellFrameLoaded;
    private static Texture2D _constellationFrame;
    private static bool _constellationFrameLoaded;
    private static Texture2D _blessingFrame;
    private static bool _blessingFrameLoaded;
    private static Texture2D _forbiddenMagicFrame;
    private static bool _forbiddenMagicFrameLoaded;

    internal static Texture2D Get(Artifact artifact) => Get("Artifacts", (int)artifact);

    internal static Texture2D Get(Consumable item) => Get(item.IsSpell() ? "Spells" : "Constellations", (int)item);

    internal static Texture2D Get(Blessing blessing) => Get("Blessings", (int)blessing);

    internal static Texture2D Get(ForbiddenMagic magic) => Get("ForbiddenMagic", (int)magic);

    private static Texture2D Get(string category, int id)
    {
        var key = (category, id);
        if (Missing.Contains(key)) return null;
        if (Cache.TryGetValue(key, out var texture))
        {
            Recent.Remove(key);
            Recent.AddLast(key);
            return texture;
        }

        texture = Load(category, $"{id:D3}.jpg", false);
        if (texture == null) { Missing.Add(key); return null; }
        Cache.Add(key, texture);
        Recent.AddLast(key);
        if (Cache.Count > CacheCapacity)
        {
            Cache.Remove(Recent.First.Value);
            Recent.RemoveFirst();
        }
        return texture;
    }

    internal static Texture2D Frame
    {
        get
        {
            if (!_frameLoaded) { _frame = Load("Artifacts", "Frame.png", true); _frameLoaded = true; }
            return _frame;
        }
    }

    internal static Texture2D SpellFrame
    {
        get
        {
            if (!_spellFrameLoaded) { _spellFrame = Load("Spells", "Frame.png", true); _spellFrameLoaded = true; }
            return _spellFrame;
        }
    }

    internal static Texture2D ConstellationFrame
    {
        get
        {
            if (!_constellationFrameLoaded) { _constellationFrame = Load("Constellations", "Frame.png", true); _constellationFrameLoaded = true; }
            return _constellationFrame;
        }
    }

    internal static Texture2D BlessingFrame
    {
        get
        {
            if (!_blessingFrameLoaded) { _blessingFrame = Load("Blessings", "Frame.png", true); _blessingFrameLoaded = true; }
            return _blessingFrame;
        }
    }

    internal static Texture2D ForbiddenMagicFrame
    {
        get
        {
            if (!_forbiddenMagicFrameLoaded) { _forbiddenMagicFrame = Load("ForbiddenMagic", "Frame.png", true); _forbiddenMagicFrameLoaded = true; }
            return _forbiddenMagicFrame;
        }
    }

    private static Texture2D Load(string category, string file, bool png)
    {
        using var stream = typeof(ArtifactArt).Assembly.GetManifestResourceStream($"Deckfinity.Assets.{category}.{file}");
        if (stream == null) return null;
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        using var image = new Image();
        var error = png ? image.LoadPngFromBuffer(bytes) : image.LoadJpgFromBuffer(bytes);
        if (error != Error.Ok) return null;
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
}
