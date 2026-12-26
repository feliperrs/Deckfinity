using Godot;
using System;
using System.Collections.Generic;

// The shared face renders existing collection data over independent artwork. It is visually
// passive so the containing slot, pack choice or collection card retains all inputs.
public partial class ArtifactCardFace : Control
{
    internal bool ShowEffect { get; set; } = true;
    internal MagicCardProgress MagicProgress { get; set; }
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
        var headingFont = UiTypography.Numbers;
        // Align the title box with the inset plaque in the frame, above the artwork.
        FitLine(name, Area(.18f, .018f, .64f, .074f), Mathf.Clamp((int)(width * .125f), 6, 48), paper, headingFont);
        if (_rarity != null)
        {
            var rarityColor = new Color(CardRarityCatalog.Color(_rarity.Rarity));
            var rarityBadge = Area(.12f, .116f, .76f, .073f);
            DrawRect(rarityBadge, new Color("09101bf2"));
            DrawRect(rarityBadge, rarityColor, false, Mathf.Clamp(width * .008f, 1, 3));
            FitLine(_rarity.Rarity.ToString(), rarityBadge.Grow(-Mathf.Max(1, width * .012f)),
                Mathf.Clamp((int)(width * .10f), 6, 32), rarityColor, headingFont);
        }
        var badge = ShowEffect
            ? (magic ? Area(.085f, .589f, .83f, .079f) : Area(.15f, .668f, .70f, .077f))
            : (magic ? Area(.10f, .755f, .80f, .105f) : Area(.13f, .797f, .74f, .103f));
        DrawRect(badge, new Color(magic ? "27080fee" : blessing ? "fff4deee" : constellation ? "104a39ee" : spell ? "211c69ee" : "411e27ee"));
        DrawRect(badge, trim, false, Mathf.Clamp(width * .009f, 1, 3));
        FitLine(magic ? "Forbidden Magic" : blessing ? "Blessing" : constellation ? "Constellation" : spell ? "Spell" : "Artifact",
            badge.Grow(-Mathf.Max(1, width * .012f)), Mathf.Clamp((int)(width * (ShowEffect ? .105f : .09f)), 6, 38), paper, headingFont);
        if (width >= 48)
        {
            float effectBottom = _progress != null || MagicProgress != null || constellation ? .914f : .955f;
            float effectTop = magic ? .695f : .773f;
            if (ShowEffect)
                DrawEffect(Area(.075f, effectTop, .85f, effectBottom - effectTop),
                    Mathf.Clamp((int)(width * .101f), 6, 45), paper, magic || _progress == null && !constellation ? 3 : 2);
            if (_progress != null)
                DrawProgressFooter(Area(.10f, .918f, .80f, .062f), headingFont, _progress.Level, _progress.Prestige);
            else if (MagicProgress != null)
                DrawProgressFooter(Area(.10f, .918f, .80f, .062f), headingFont, MagicProgress.Level, MagicProgress.Prestige);
        }
        if (constellation && MagicProgress == null)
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

    private void DrawProgressFooter(Rect2 area, Font font, int cardLevel, System.Numerics.BigInteger prestige)
    {
        DrawRect(area, new Color("171825f5"));
        var inner = area.Grow(-1);
        int size = Mathf.Clamp((int)(Size.X * .09f), 5, 32);
        while (size > 4 && font.GetHeight(size) > inner.Size.Y) size--;
        string level = $"Lv. {cardLevel} ·";
        if (prestige.IsZero)
        {
            FitLine($"{level} P0", inner, size, Paper, font);
            return;
        }

        var tint = new Color(prestige <= 5 ? "e6a878" : prestige <= 10 ? "d5e4ef" :
            prestige <= 25 ? "ffdb75" : prestige <= 50 ? "d4a1ff" : "83ddff");
        int stars = prestige <= 5 ? (int)prestige : 1;
        string count = $"P{prestige}";
        float TextWidth(string text) => font.GetStringSize(text, fontSize: size).X;
        float starSize = size * .94f;
        float gap = size * .32f;
        float levelWidth = TextWidth(level);
        if (TextWidth(count) + levelWidth + starSize + gap * 2 > inner.Size.X)
            count = $"P{ProgressionUi.Compact(prestige)}";
        float countWidth = TextWidth(count);
        float starsWidth = stars * starSize + (stars - 1) * gap * .33f;
        float groupWidth = starsWidth + levelWidth + countWidth + gap * 2;
        if (groupWidth > inner.Size.X)
        {
            float scale = inner.Size.X / groupWidth;
            starSize *= scale;
            starsWidth *= scale;
            gap *= scale;
            levelWidth *= scale;
            countWidth *= scale;
            groupWidth = inner.Size.X;
        }

        float x = inner.GetCenter().X - groupWidth / 2;
        FitLine(level, new Rect2(x, inner.Position.Y, levelWidth, inner.Size.Y), size, Paper, font);
        x += levelWidth + gap;
        FitLine(count, new Rect2(x, inner.Position.Y, countWidth, inner.Size.Y), size, tint, font);
        x += countWidth + gap;
        for (int index = 0; index < stars; index++)
        {
            var center = new Vector2(x + index * (starSize + gap * .33f) + starSize / 2, inner.GetCenter().Y);
            var points = new Vector2[10];
            for (int point = 0; point < points.Length; point++)
                points[point] = center + Vector2.Up.Rotated(point * Mathf.Tau / points.Length) * starSize * (point % 2 == 0 ? .50f : .22f);
            DrawColoredPolygon(points, tint);
        }
    }

    private void DrawEffect(Rect2 area, int preferred, Color color, int maxLines)
    {
        var font = UiTypography.Interface.DefaultFont;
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
            if (lines.Count <= maxLines && lines.Count * font.GetHeight(size) <= area.Size.Y) break;
        }
        if (lines.Count > maxLines)
        {
            lines.RemoveRange(maxLines, lines.Count - maxLines);
            lines[^1] += "…";
        }
        size = Math.Max(5, size);
        float lineHeight = Math.Min(font.GetHeight(size) + 1, area.Size.Y / Math.Max(1, lines.Count));
        float offset = Math.Max(0, (area.Size.Y - lines.Count * lineHeight) / 2);
        for (int i = 0; i < lines.Count; i++)
            FitLine(lines[i], new Rect2(area.Position.X, area.Position.Y + offset + i * lineHeight, area.Size.X, lineHeight), size, color, font);
    }

    private void FitLine(string text, Rect2 area, int size, Color color, Font font = null)
    {
        font ??= ThemeDB.FallbackFont;
        while (size > 4 && (font.GetStringSize(text, fontSize: size).X > area.Size.X || font.GetHeight(size) > area.Size.Y)) size--;
        if (font.GetStringSize(text, fontSize: size).X > area.Size.X)
        {
            while (text.Length > 0 && font.GetStringSize(text + "…", fontSize: size).X > area.Size.X) text = text[..^1];
            text += "…";
        }
        float y = area.Position.Y + (area.Size.Y - font.GetHeight(size)) / 2 + font.GetAscent(size);
        DrawString(font, new Vector2(area.Position.X, y), text, HorizontalAlignment.Center, area.Size.X, size, color);
    }
}
