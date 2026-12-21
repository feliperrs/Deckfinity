using Godot;
using System.Collections.Generic;

// Cache only recently used art textures. The illustrations are embedded so a clean checkout
// can load them without relying on editor-generated import files.
internal static class ArtifactArt
{
    private const int CacheCapacity = 64;
    private static readonly Dictionary<Artifact, Texture2D> Cache = new();
    private static readonly LinkedList<Artifact> Recent = new();
    private static readonly HashSet<Artifact> Missing = new();
    private static Texture2D _frame;
    private static bool _frameLoaded;

    internal static Texture2D Get(Artifact artifact)
    {
        if (Missing.Contains(artifact)) return null;
        if (Cache.TryGetValue(artifact, out var texture))
        {
            Recent.Remove(artifact);
            Recent.AddLast(artifact);
            return texture;
        }

        texture = Load($"{(int)artifact:D3}.jpg", false);
        if (texture == null) { Missing.Add(artifact); return null; }
        Cache.Add(artifact, texture);
        Recent.AddLast(artifact);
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
            if (!_frameLoaded) { _frame = Load("Frame.png", true); _frameLoaded = true; }
            return _frame;
        }
    }

    private static Texture2D Load(string file, bool png)
    {
        using var stream = typeof(ArtifactArt).Assembly.GetManifestResourceStream($"Deckfinity.Assets.Artifacts.{file}");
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
