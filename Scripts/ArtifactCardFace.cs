using Godot;
using System;
using System.Collections.Generic;

// The shared face renders existing artifact data over independent artwork. It is visually
// passive so the containing slot, pack choice or collection card retains all inputs.
public partial class ArtifactCardFace : Control
{
    private Artifact? _artifact;
    private ArtifactProgress _progress;
    private ArtifactEssence _essence;
    private string _effect;
    private Texture2D _art;
    private static readonly Color Gold = new("d9b977");
    private static readonly Color Paper = new("fff2cf");

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Resized += QueueRedraw;
    }

    public void Display(Artifact artifact, ArtifactProgress progress = null, ArtifactEssence essence = ArtifactEssence.None, string effect = null)
    {
        _artifact = artifact;
        _art = ArtifactArt.Get(artifact);
        _progress = progress;
        _essence = essence;
        _effect = effect ?? artifact.Info().Effect;
        QueueRedraw();
    }

    internal static void SetPreview(Control parent, Artifact? artifact, ArtifactProgress progress = null,
        ArtifactEssence essence = ArtifactEssence.None, string effect = null, float inset = 0)
    {
        var face = parent.GetNodeOrNull<ArtifactCardFace>("ArtifactArtFace");
        if (!artifact.HasValue)
        {
            if (face != null) { parent.RemoveChild(face); face.QueueFree(); }
            return;
        }
        if (face == null)
        {
            face = new ArtifactCardFace { Name = "ArtifactArtFace", MouseFilter = MouseFilterEnum.Ignore };
            parent.AddChild(face);
        }
        face.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        face.OffsetLeft = face.OffsetTop = inset;
        face.OffsetRight = face.OffsetBottom = -inset;
        face.Display(artifact.Value, progress, essence, effect);
        face.Visible = true;
        face.MoveToFront();
    }

    public override void _Draw()
    {
        if (!_artifact.HasValue || Size.X <= 4 || Size.Y <= 4) return;
        float width = Size.X, height = Size.Y;
        Rect2 Area(float x, float y, float w, float h) => new(width * x, height * y, width * w, height * h);
        var bounds = new Rect2(Vector2.Zero, Size);
        if (ArtifactArt.Frame is Texture2D frame) DrawTextureRect(frame, bounds, false);
        else
        {
            var skin = new StyleBoxFlat { BgColor = new Color("121a2c"), BorderColor = Gold };
            skin.SetCornerRadiusAll(4);
            skin.SetBorderWidthAll(2);
            DrawStyleBox(skin, bounds);
            DrawRect(Area(.035f, .04f, .93f, .09f), new Color("4b202b"));
            DrawRect(Area(.045f, .77f, .91f, .19f), new Color("121a2c"));
            DrawLine(new(width * .07f, height * .77f), new(width * .93f, height * .77f), Gold);
        }

        var artBounds = Area(.065f, .115f, .87f, .655f);
        if (_art != null)
        {
            Vector2 sourceSize = _art.GetSize();
            float ratio = artBounds.Size.X / artBounds.Size.Y;
            float cropWidth = Mathf.Min(sourceSize.X, sourceSize.Y * ratio);
            float cropHeight = Mathf.Min(sourceSize.Y, sourceSize.X / ratio);
            var region = new Rect2((sourceSize - new Vector2(cropWidth, cropHeight)) / 2, new Vector2(cropWidth, cropHeight));
            DrawTextureRectRegion(_art, artBounds, region);
        }
        else
        {
            DrawRect(artBounds, new Color(_artifact.Value.Info().Color).Darkened(.4f));
            FitLine(_artifact.Value.Info().Symbol, artBounds, Mathf.Max(10, (int)(width * .30f)), Paper);
        }

        FitLine(_artifact.Value.Info().Name.ToUpperInvariant(), Area(.095f, .022f, .81f, .082f), Mathf.Clamp((int)(width * .105f), 6, 48), Paper);
        if (width >= 48)
        {
            DrawEffect(Area(.075f, .785f, .85f, .135f), Mathf.Clamp((int)(width * .095f), 6, 45));
            if (_progress != null)
                FitLine($"LV. {_progress.Level} · P{ProgressionUi.Compact(_progress.Prestige)}", Area(.14f, .925f, .72f, .055f),
                    Mathf.Clamp((int)(width * .075f), 5, 32), Paper);
        }
        if (_essence != ArtifactEssence.None)
        {
            var color = _essence switch
            {
                ArtifactEssence.Radiant => new Color("d8f0ff"), ArtifactEssence.Ethereal => new Color("7be8ed"),
                ArtifactEssence.Iridescent => new Color("f8a9e3"), _ => new Color("a486ff")
            };
            DrawRect(Area(.075f, .747f, .85f, .018f), color);
        }
    }

    private void DrawEffect(Rect2 area, int preferred)
    {
        var font = ThemeDB.FallbackFont;
        var words = (_effect ?? "").Replace('\n', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int size = preferred;
        List<string> lines = new();
        for (; size >= 6; size--)
        {
            lines.Clear();
            string line = "";
            foreach (string word in words)
            {
                string combined = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && font.GetStringSize(combined, fontSize: size).X > area.Size.X)
                { lines.Add(line); line = word; }
                else line = combined;
            }
            if (line.Length > 0) lines.Add(line);
            if (lines.Count <= 2 && lines.Count * size * 1.15f <= area.Size.Y) break;
        }
        if (lines.Count > 2) lines = new List<string> { lines[0], lines[1] + "…" };
        float lineHeight = area.Size.Y / Mathf.Max(1, lines.Count);
        for (int i = 0; i < lines.Count; i++)
            FitLine(lines[i], new Rect2(area.Position.X, area.Position.Y + i * lineHeight, area.Size.X, lineHeight), Math.Max(5, size), Paper);
    }

    private void FitLine(string text, Rect2 area, int size, Color color)
    {
        var font = ThemeDB.FallbackFont;
        while (size > 4 && (font.GetStringSize(text, fontSize: size).X > area.Size.X || font.GetHeight(size) > area.Size.Y)) size--;
        while (text.Length > 1 && font.GetStringSize(text, fontSize: size).X > area.Size.X) text = text[..^1];
        float y = area.Position.Y + (area.Size.Y - font.GetHeight(size)) / 2 + font.GetAscent(size);
        DrawString(font, new Vector2(area.Position.X, y), text, HorizontalAlignment.Center, area.Size.X, size, color);
    }
}
