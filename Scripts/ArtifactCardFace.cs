using Godot;
using System;
using System.Collections.Generic;

// The shared face renders existing collection data over independent artwork. It is visually
// passive so the containing slot, pack choice or collection card retains all inputs.
public partial class ArtifactCardFace : Control
{
    private Artifact? _artifact;
    private Consumable? _consumable;
    private Blessing? _blessing;
    private ForbiddenMagic? _magic;
    private ArtifactProgress _progress;
    private ArtifactEssence _essence;
    private string _effect;
    private Texture2D _art;
    private CardRarityInfo _rarity;
    private static readonly Color Gold = new("d9b977");
    private static readonly Color Paper = new("fff2cf");
    private static readonly Color Silver = new("d8efff");
    private static readonly Color Jade = new("8ef4c4");
    private static readonly Color IvoryInk = new("352a20");
    private static readonly Color IvoryTrim = new("c9b48a");
    private static readonly Color Crimson = new("ff667a");
    private static readonly Color MagicInk = new("ffe4e1");

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Resized += QueueRedraw;
    }

    public void Display(Artifact artifact, ArtifactProgress progress = null, ArtifactEssence essence = ArtifactEssence.None, string effect = null)
    {
        _artifact = artifact;
        _consumable = null;
        _blessing = null;
        _magic = null;
        _art = ArtifactArt.Get(artifact);
        _rarity = CardRarityCatalog.Info(artifact);
        _progress = progress;
        _essence = essence;
        _effect = effect ?? artifact.Info().Effect;
        QueueRedraw();
    }

    public void Display(Consumable item, string effect = null)
    {
        _artifact = null;
        _consumable = item;
        _blessing = null;
        _magic = null;
        _art = ArtifactArt.Get(item);
        _rarity = CardRarityCatalog.Info(item);
        _progress = null;
        _essence = ArtifactEssence.None;
        _effect = effect ?? item.Info().Description;
        QueueRedraw();
    }

    public void Display(Blessing blessing)
    {
        _artifact = null;
        _consumable = null;
        _blessing = blessing;
        _magic = null;
        _art = ArtifactArt.Get(blessing);
        _rarity = CardRarityCatalog.Info(blessing);
        _progress = null;
        _essence = ArtifactEssence.None;
        _effect = blessing.Info().Effect;
        QueueRedraw();
    }

    public void Display(ForbiddenMagic magic)
    {
        _artifact = null;
        _consumable = null;
        _blessing = null;
        _magic = magic;
        _art = ArtifactArt.Get(magic);
        _rarity = CardRarityCatalog.Info(magic);
        _progress = null;
        _essence = ArtifactEssence.None;
        _effect = magic.Info().Effect;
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

    internal static ArtifactCardFace SetConsumablePreview(Control parent, Consumable? item, string effect = null,
        float inset = 0, Rect2? bounds = null)
    {
        string name = item.HasValue ? item.Value.IsSpell() ? "SpellArtFace" : "ConstellationArtFace" : null;
        foreach (string other in new[] { "SpellArtFace", "ConstellationArtFace" })
        {
            if (other != name && parent.GetNodeOrNull<ArtifactCardFace>(other) is ArtifactCardFace previous)
            { parent.RemoveChild(previous); previous.QueueFree(); }
        }
        if (name == null) return null;
        var face = AttachPreview(parent, name, inset, bounds);
        face.Display(item.Value, effect);
        return face;
    }

    internal static ArtifactCardFace SetBlessingPreview(Control parent, Blessing? blessing, float inset = 0, Rect2? bounds = null)
    {
        const string name = "BlessingArtFace";
        if (!blessing.HasValue)
        {
            if (parent.GetNodeOrNull<ArtifactCardFace>(name) is ArtifactCardFace previous)
            { parent.RemoveChild(previous); previous.QueueFree(); }
            return null;
        }
        var face = AttachPreview(parent, name, inset, bounds);
        face.Display(blessing.Value);
        return face;
    }

    internal static ArtifactCardFace SetMagicPreview(Control parent, ForbiddenMagic? magic, float inset = 0)
    {
        const string name = "ForbiddenMagicArtFace";
        if (!magic.HasValue)
        {
            if (parent.GetNodeOrNull<ArtifactCardFace>(name) is ArtifactCardFace previous)
            { parent.RemoveChild(previous); previous.QueueFree(); }
            return null;
        }
        var face = AttachPreview(parent, name, inset, null);
        face.Display(magic.Value);
        return face;
    }

    private static ArtifactCardFace AttachPreview(Control parent, string name, float inset, Rect2? bounds)
    {
        var face = parent.GetNodeOrNull<ArtifactCardFace>(name);
        if (face == null)
        {
            face = new ArtifactCardFace { Name = name, MouseFilter = MouseFilterEnum.Ignore };
            parent.AddChild(face);
        }
        if (bounds is Rect2 rect)
        {
            face.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
            face.Position = rect.Position;
            face.Size = rect.Size;
        }
        else
        {
            face.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            face.OffsetLeft = face.OffsetTop = inset;
            face.OffsetRight = face.OffsetBottom = -inset;
        }
        face.Show();
        face.MoveToFront();
        return face;
    }

    public override void _Draw()
    {
        bool spell = _consumable?.IsSpell() == true;
        bool constellation = _consumable.HasValue && !spell;
        bool blessing = _blessing.HasValue;
        bool magic = _magic.HasValue;
        if ((!_artifact.HasValue && !_consumable.HasValue && !blessing && !magic) || Size.X <= 4 || Size.Y <= 4) return;
        var trim = magic ? Crimson : blessing ? IvoryTrim : constellation ? Jade : spell ? Silver : Gold;
        var paper = magic ? MagicInk : blessing ? IvoryInk : constellation ? new Color("dcfff0") : spell ? Silver : Paper;
        float width = Size.X, height = Size.Y;
        Rect2 Area(float x, float y, float w, float h) => new(width * x, height * y, width * w, height * h);
        var bounds = new Rect2(Vector2.Zero, Size);
        if ((magic ? ArtifactArt.ForbiddenMagicFrame : blessing ? ArtifactArt.BlessingFrame : constellation ? ArtifactArt.ConstellationFrame : spell ? ArtifactArt.SpellFrame : ArtifactArt.Frame) is Texture2D frame) DrawTextureRect(frame, bounds, false);
        else
        {
            var skin = new StyleBoxFlat { BgColor = new Color("121a2c"), BorderColor = trim };
            skin.SetCornerRadiusAll(4);
            skin.SetBorderWidthAll(2);
            DrawStyleBox(skin, bounds);
            DrawRect(Area(.035f, .04f, .93f, .09f), new Color(magic ? "2c0a10" : blessing ? "f6ebd7" : constellation ? "14543e" : spell ? "221b72" : "4b202b"));
            float effectTop = magic ? .68f : .77f;
            DrawRect(Area(.045f, effectTop, .91f, .96f - effectTop), new Color(blessing ? "f6ebd7" : "121a2c"));
            DrawLine(new(width * .07f, height * effectTop), new(width * .93f, height * effectTop), trim);
        }

        var artBounds = Area(.065f, .115f, .87f, magic ? .555f : .655f);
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
            DrawRect(artBounds, new Color(magic ? "42101a" : blessing ? "e5dbc6" : constellation ? "165746" : spell ? "242967" : _artifact.Value.Info().Color).Darkened(.4f));
            FitLine(magic ? _magic.Value.Info().Symbol : blessing ? "♛" : _consumable.HasValue ? "✦" : _artifact.Value.Info().Symbol, artBounds, Mathf.Max(10, (int)(width * .30f)), paper);
        }

        string name = _magic?.DisplayName() ?? _blessing?.Info().Name ?? _consumable?.DisplayName() ?? _artifact.Value.Info().Name;
        FitLine(name.ToUpperInvariant(), Area(.095f, .022f, .81f, .082f), Mathf.Clamp((int)(width * .105f), 6, 48), paper);
        if (_rarity != null)
        {
            var rarityColor = new Color(CardRarityCatalog.Color(_rarity.Rarity));
            var rarityBadge = Area(.12f, .12f, .76f, .073f);
            DrawRect(rarityBadge, new Color("09101be8"));
            DrawRect(rarityBadge, rarityColor, false, Mathf.Max(1, width * .008f));
            FitLine(_rarity.Rarity.ToString().ToUpperInvariant(), rarityBadge, Mathf.Clamp((int)(width * .10f), 6, 32), rarityColor);
        }
        var badge = magic ? Area(.065f, .582f, .87f, .085f) : constellation ? Area(.065f, .655f, .87f, .085f) : Area(.15f, .655f, .70f, .085f);
        DrawRect(badge, new Color(magic ? "27080fee" : blessing ? "fff4deee" : constellation ? "104a39ee" : spell ? "211c69ee" : "411e27ee"));
        DrawRect(badge, trim, false, Mathf.Max(1, width * .012f));
        FitLine(magic ? "FORBIDDEN MAGIC" : blessing ? "BLESSING" : constellation ? "CONSTELLATION" : spell ? "SPELL" : "ARTIFACT", badge, Mathf.Clamp((int)(width * .12f), 6, 38), paper);
        if (width >= 48)
        {
            DrawEffect(magic ? Area(.075f, .705f, .85f, .22f) : Area(.075f, .785f, .85f, .135f),
                Mathf.Clamp((int)(width * .095f), 6, 45), paper, magic ? 3 : 2);
            if (_progress != null)
                FitLine($"LV. {_progress.Level} · P{ProgressionUi.Compact(_progress.Prestige)}", Area(.14f, .925f, .72f, .055f),
                    Mathf.Clamp((int)(width * .075f), 5, 32), Paper);
        }
        if (constellation)
            FitLine(new string('★', _consumable.Value.Tier()), Area(.14f, .925f, .72f, .055f),
                Mathf.Clamp((int)(width * .085f), 5, 32), paper);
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

    private void DrawEffect(Rect2 area, int preferred, Color color, int maxLines)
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
            if (lines.Count <= maxLines && lines.Count * size * 1.15f <= area.Size.Y) break;
        }
        if (lines.Count > maxLines)
        {
            lines.RemoveRange(maxLines, lines.Count - maxLines);
            lines[^1] += "…";
        }
        float lineHeight = area.Size.Y / Mathf.Max(1, lines.Count);
        for (int i = 0; i < lines.Count; i++)
            FitLine(lines[i], new Rect2(area.Position.X, area.Position.Y + i * lineHeight, area.Size.X, lineHeight), Math.Max(5, size), color);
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
