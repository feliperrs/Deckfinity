using Godot;
using System.Collections.Generic;

public partial class Game
{
    private readonly Dictionary<Suit, Texture2D> _suitArt = new();
    private readonly Dictionary<Rank, Texture2D> _courtArt = new();
    private FontVariation _indexFont;
    private readonly GradientTexture2D _prismatic = new()
    {
        Width = 128, Height = 180, FillFrom = Vector2.Zero, FillTo = Vector2.One,
        Gradient = new Gradient
        {
            Offsets = [0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f],
            Colors = [new("ffb8db"), new("ffe0af"), new("fff6af"), new("a6f6dc"), new("b5dcff"), new("e2baff")]
        }
    };

    private void LoadCardArt()
    {
        _indexFont = new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.65f };
        _courtArt[Rank.Jack] = BattleTexture("Jacks", true);
        _courtArt[Rank.Queen] = BattleTexture("Queens", true);
        _courtArt[Rank.King] = BattleTexture("Kings", true);

        // Render smooth suit outlines once, then share them across the whole deck.
        foreach (Suit suit in System.Enum.GetValues<Suit>())
        {
            string path = suit switch
            {
                Suit.Hearts => "M50 94 C43 82 3 56 3 30 C3 3 33 -2 50 20 C67 -2 97 3 97 30 C97 56 57 82 50 94Z",
                Suit.Diamonds => "M50 1 Q68 30 91 50 Q68 70 50 99 Q32 70 9 50 Q32 30 50 1Z",
                Suit.Spades => "M50 2 C39 21 4 39 4 60 C4 85 33 88 46 70 Q45 86 31 97 H69 Q55 86 54 70 C67 88 96 85 96 60 C96 39 61 21 50 2Z",
                _ => "M40 45 C12 -2 88 -2 60 45 C104 19 113 98 55 73 Q55 85 69 97 H31 Q45 85 45 73 C-13 98 -4 19 40 45Z"
            };
            using var image = new Image();
            image.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='256' height='256' viewBox='0 0 100 100'><path fill='white' d='{path}'/></svg>");
            image.GenerateMipmaps();
            _suitArt[suit] = ImageTexture.CreateFromImage(image);
        }
    }

    private static TextureRect CardImage(Control parent, Texture2D texture, Vector2 center, float size, bool flip)
    {
        var art = new TextureRect
        {
            Texture = texture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = Vector2.One * size, Position = center - Vector2.One * size / 2,
            FlipH = flip, FlipV = flip, TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = MouseFilterEnum.Ignore
        };
        parent.AddChild(art);
        return art;
    }

    private void SetPlayingCardPreview(Control parent, PlayingCard? card, Vector2 position, float scale)
    {
        var previous = parent.GetNodeOrNull<Panel>("PlayingCard");
        if (previous != null)
        {
            parent.RemoveChild(previous);
            previous.QueueFree();
        }
        if (card == null) return;
        var paper = Place(new Panel { MouseFilter = MouseFilterEnum.Ignore },
            "PlayingCard", position.X, position.Y, 92, 126, parent);
        paper.AddThemeStyleboxOverride("panel", CardStyle("ffffff"));
        paper.Scale = Vector2.One * scale;
        AddCardFace(paper, card.Value.CreateCopy());
    }

    private void AddFinish(Control face, EnhancementSlots slots)
    {
        if (slots.Count == 0) return;
        static (string Paper, string Rim, string Tint, string Ink) Palette(Enhancement effect) => effect switch
        {
            Enhancement.Empowered => ("e2f8ff", "0784c9", "90e6ff", "006aaa"),
            Enhancement.Arcane => ("f6edff", "9743cc", "dfb6ff", "7627af"),
            Enhancement.Golden => ("fff0b9", "d18a13", "ffce48", "99530b"),
            Enhancement.Steel => ("e1e8f0", "63798f", "b7cce0", "334c66"),
            Enhancement.Crystal => ("d8fbfa", "14989f", "8bebed", "075d78"),
            Enhancement.Lucky => ("e4f9d8", "309452", "a5ed96", "11683a"),
            Enhancement.Wild => ("fff4ec", "9156c7", "fffaff", "573087"),
            _ => throw new System.ArgumentOutOfRangeException(nameof(effect))
        };
        var layer = new Control { Name = "Finish", Size = face.Size, MouseFilter = MouseFilterEnum.Ignore };
        face.AddChild(layer);
        layer.Draw += () =>
        {
            var fill = CardStyle(Palette(slots.First).Paper);
            var rim = slots.Second == Enhancement.None ? slots.First : slots.Second;
            fill.BorderColor = new Color(Palette(rim).Rim);
            fill.SetBorderWidthAll(2);
            layer.DrawStyleBox(fill, new Rect2(3, 3, 86, 120));
            if (slots.First == Enhancement.Wild)
                layer.DrawTextureRect(_prismatic, new Rect2(6, 6, 80, 114), false);
            for (int side = 0; side < 2; side++)
            {
                var center = side == 0 ? new Vector2(14, 107) : new Vector2(78, 19);
                var effect = side == 1 && slots.Third != Enhancement.None ? slots.Third : slots.First;
                var palette = Palette(effect);
                var ink = new Color(palette.Ink);
                layer.DrawCircle(center, 9, new Color(palette.Tint), true, -1, true);
                Vector2[] glyph = effect switch
                {
                    Enhancement.Empowered => [new(2,-8), new(-5,1), new(-1,1), new(-2,8), new(5,-1), new(1,-1)],
                    Enhancement.Golden => [new(-7,-4), new(-3,0), new(0,-6), new(3,0), new(7,-4), new(5,4), new(-5,4)],
                    Enhancement.Steel => [new(-6,-5), new(0,-7), new(6,-5), new(5,2), new(0,7), new(-5,2)],
                    Enhancement.Crystal => [new(-7,-2), new(-3,-6), new(3,-6), new(7,-2), new(0,7)],
                    Enhancement.Lucky => [new(-1,0), new(1,0), new(3,7), new(1,7)],
                    Enhancement.Wild => [new(0,-7), new(7,5), new(-7,5)],
                    _ => [new(0,-8), new(2,-2), new(7,0), new(2,2), new(0,8), new(-2,2), new(-7,0), new(-2,-2)]
                };
                for (int i = 0; i < glyph.Length; i++) glyph[i] += center;
                layer.DrawColoredPolygon(glyph, ink);
                if (effect == Enhancement.Wild)
                {
                    layer.DrawColoredPolygon([center + new Vector2(0,-4), center + new Vector2(4,3),
                        center + new Vector2(-4,3)], new Color("66e7d2"));
                    layer.DrawLine(center + new Vector2(-3,2), center + new Vector2(3,2), new Color("ff6d9a"), 2);
                }
                if (effect == Enhancement.Crystal)
                {
                    layer.DrawLine(center + new Vector2(-6,-2), center + new Vector2(6,-2), Colors.White);
                    layer.DrawLine(center + new Vector2(-2,-2), center + new Vector2(0,5), Colors.White);
                }
                if (effect == Enhancement.Lucky)
                    foreach (var offset in new Vector2[] { new(-3,-4), new(3,-4), new(-3,2), new(3,2) })
                        layer.DrawCircle(center + offset, 3.5f, ink, true, -1, true);
                if (effect == Enhancement.Arcane) layer.DrawCircle(center, 1.5f, Colors.White);
                if (effect == Enhancement.Steel)
                    layer.DrawLine(center + new Vector2(0,-4), center + new Vector2(0,4), Colors.White, 1.5f);
                float direction = side == 0 ? -1 : 1;
                for (int i = 0; i < 4; i++)
                    layer.DrawCircle(center + new Vector2(0, direction * (14 + i * 6)), 1.8f - i * 0.3f, ink);
            }
        };
    }

    private static void AddRuneStamp(Control face, Rune rune)
    {
        var stamp = new Control { Name = "Rune", Position = new Vector2(3, 74), Size = new Vector2(22, 22),
            MouseFilter = MouseFilterEnum.Ignore };
        face.AddChild(stamp);
        stamp.Draw += () =>
        {
            var center = new Vector2(11, 11);
            var (edge, fill, mark) = rune switch
            {
                Rune.Wealth => ("8e4608", "ef9f1b", "fff4a7"),
                Rune.Wisdom => ("08378a", "146eda", "dbf7ff"),
                Rune.Echo => ("871431", "d72c41", "fff2dc"),
                _ => ("481484", "8337cf", "f3d5ff")
            };
            var dark = new Color(edge);
            var wax = new Color(fill);
            var light = new Color(mark);
            stamp.DrawCircle(center + Vector2.Down, 11, dark, true, -1, true);
            stamp.DrawCircle(center, 10.5f, wax, true, -1, true);
            stamp.DrawCircle(center, 8.5f, light, false, 1.2f, true);
            if (rune == Rune.Wisdom)
            {
                stamp.DrawColoredPolygon([new(5,6), new(10,8), new(10,17), new(5,15)], light);
                stamp.DrawColoredPolygon([new(12,8), new(17,6), new(17,15), new(12,17)], light);
            }
            else if (rune == Rune.Echo)
            {
                for (int x = 6; x <= 11; x += 5)
                    stamp.DrawPolyline([new(x,6), new(x+5,11), new(x,16)], light, 2.3f, true);
            }
            else if (rune == Rune.Wealth)
            {
                stamp.DrawColoredPolygon([new(11,4), new(16,11), new(11,18), new(6,11)], light);
                stamp.DrawColoredPolygon([new(11,8), new(13,11), new(11,14), new(9,11)], dark);
            }
            else
            {
                stamp.DrawCircle(new(10,11), 6, light, true, -1, true);
                stamp.DrawCircle(new(12.5f,9.5f), 5, wax, true, -1, true);
                stamp.DrawColoredPolygon([new(13,6), new(14,9), new(16,10), new(14,11),
                    new(13,14), new(12,11), new(10,10), new(12,9)], light);
            }
        };
    }

    private readonly Dictionary<Essence, GradientTexture2D> _sheens = new();

    private void AddEssence(Control face, Essence essence)
    {
        if (!_sheens.TryGetValue(essence, out var sheen))
        {
            string[] colors = essence switch
            {
                Essence.Radiant => ["70869f", "e9f6ff", "ffffff", "92a9bd", "fcfeff", "ffffff", "71849b"],
                Essence.Ethereal => ["855ae8", "7eeaff", "fffaff", "b99cff", "5bdbea", "ffffff", "9672f2"],
                _ => ["ef5aaa", "ffb745", "fffbb3", "59e9ac", "5ecaff", "a371ff", "ff75bd"]
            };
            sheen = new GradientTexture2D
            {
                Width = 128, Height = 180, FillFrom = Vector2.Zero, FillTo = Vector2.One,
                Gradient = new Gradient
                {
                    Offsets = [0f, 0.22f, 0.29f, 0.46f, 0.68f, 0.76f, 1f],
                    Colors = System.Array.ConvertAll(colors, hex => new Color(hex))
                }
            };
            _sheens[essence] = sheen;
        }
        var layer = new Control { Name = "Essence", Size = face.Size, MouseFilter = MouseFilterEnum.Ignore };
        face.AddChild(layer);
        layer.Draw += () =>
        {
            float opacity = face.HasNode("Finish") ? 0.38f : 0.68f;
            layer.DrawTextureRect(sheen, new Rect2(6, 6, 80, 114), false, new Color(1, 1, 1, opacity));
            var center = new Vector2(14, 51);
            var tint = sheen.Gradient.GetColor(0);
            foreach (float radius in new[] { 8f, 5f })
            {
                Vector2[] star = new Vector2[8];
                for (int i = 0; i < star.Length; i++)
                    star[i] = center + Vector2.Up.Rotated(i * Mathf.Pi / 4) * radius * (i % 2 == 0 ? 1 : 0.36f);
                layer.DrawColoredPolygon(star, radius == 8 ? tint.Darkened(0.25f) : Colors.White);
            }
        };
    }

    private void AddCardFace(Control button, Card card)
    {
        var face = new Control { Name = "Face", Size = button.Size, MouseFilter = MouseFilterEnum.Ignore,
            TextureFilter = TextureFilterEnum.Linear };
        button.AddChild(face);
        AddFinish(face, card.Enhancements);
        if (card.Essence != Essence.None) AddEssence(face, card.Essence);
        AddPrintedFace(button, face, card);
        if (card.Rune != Rune.None) AddRuneStamp(face, card.Rune);
    }

    private void AddPrintedFace(Control button, Control face, Card card)
    {
        var ink = new Color(card.Suit is Suit.Hearts or Suit.Diamonds ? "d21433" : "10162a");
        foreach (bool flip in new[] { false, true })
        {
            var index = new Control { Size = button.Size, PivotOffset = button.Size / 2,
                RotationDegrees = flip ? 180 : 0, MouseFilter = MouseFilterEnum.Ignore };
            face.AddChild(index);
            var rank = new Label { Text = RankLabel(card.Rank), Position = new Vector2(2, 2),
                Size = new Vector2(23, 22), HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
            rank.AddThemeFontOverride("font", _indexFont);
            rank.AddThemeFontSizeOverride("font_size", card.Rank == Rank.Ten ? 15 : 17);
            rank.AddThemeColorOverride("font_color", ink);
            index.AddChild(rank);
            CardImage(index, _suitArt[card.Suit], new Vector2(13.5f, 31), 15, false).Modulate = ink;
        }

        if (_courtArt.TryGetValue(card.Rank, out var sheet))
        {
            AddCourt(face, sheet, card.Suit);
            return;
        }

        void Pip(int x, int y, int size = 14) =>
            CardImage(face, _suitArt[card.Suit], new Vector2(x, y), size, y > 63).Modulate = ink;

        if (card.Rank == Rank.Ace)
        {
            Pip(46, 63, 48);
            return;
        }
        int count = (int)card.Rank;
        if (count <= 3)
        {
            Pip(46, 17, 18);
            if (count == 3) Pip(46, 63, 18);
            Pip(46, 109, 18);
            return;
        }

        int[] rows = count switch
        {
            <= 5 => [17, 109],
            <= 8 => [17, 63, 109],
            _ => [17, 48, 78, 109]
        };
        foreach (int y in rows)
        {
            Pip(31, y);
            Pip(61, y);
        }
        if (count is 5 or 9) Pip(46, 63);
        if (count is 7 or 8 or 10) Pip(46, count == 10 ? 32 : 40);
        if (count is 8 or 10) Pip(46, count == 10 ? 94 : 86);
    }

    private static void AddCourt(Control face, Texture2D sheet, Suit suit)
    {
        var cell = suit switch
        {
            Suit.Hearts => new Vector2(0, 0), Suit.Diamonds => new Vector2(1, 0),
            Suit.Clubs => new Vector2(0, 1), _ => new Vector2(1, 1)
        };
        var half = sheet.GetSize() / 2;
        var portrait = new AtlasTexture { Atlas = sheet, Region = new Rect2(cell * half, half), FilterClip = true };
        var frame = new ColorRect { Name = "Portrait", Color = new Color("263047"),
            Position = new Vector2(21, 14), Size = new Vector2(50, 98), MouseFilter = MouseFilterEnum.Ignore };
        face.AddChild(frame);
        CardImage(frame, portrait, new Vector2(25, 25), 48, false);
        CardImage(frame, portrait, new Vector2(25, 73), 48, true);
    }
}
