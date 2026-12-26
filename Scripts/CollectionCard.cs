using Godot;

// The procedural emblem remains available for entries without an illustrated identity.
public partial class CollectionCard : Control
{
    private AlbumEntry _item;
    private ArtifactProgress _progress;
    private MagicCardProgress _magicProgress;
    private bool _lit;
    private static readonly Vector2 Center = new(44, 60);
    private static readonly Color Ink = new("10142c"), Gold = new("ffc065"), Light = new("fff5cf");

    public void Display(AlbumEntry item, ArtifactProgress progress = null, MagicCardProgress magicProgress = null)
    {
        _item = item;
        _progress = progress;
        _magicProgress = magicProgress;
        ArtifactCardFace.SetPreview(this, item.Artifact, progress, ArtifactEssence.None, item.Effect);
        ArtifactCardFace.SetConsumablePreview(this, item.Spell ?? item.Constellation, item.Effect);
        ArtifactCardFace.SetBlessingPreview(this, item.Blessing);
        ArtifactCardFace.SetMagicPreview(this, item.Magic);
        foreach (var child in GetChildren())
            if (child is ArtifactCardFace face)
            {
                face.ShowEffect = false;
                face.MagicProgress = magicProgress;
                face.QueueRedraw();
            }
        QueueRedraw();
    }

    public void Highlight(bool active)
    {
        _lit = active;
        ZIndex = active ? 2 : 0;
        Scale = Vector2.One * (active ? 1.07f : 1);
        QueueRedraw();
    }

    public override GodotObject _MakeCustomTooltip(string forText)
    {
        if (_item == null) return null;
        var bodyFont = UiTypography.Interface.DefaultFont;
        string metadata = $"{_item.Price} coins";
        if (_progress != null)
            metadata += $"  ·  Lv. {_progress.Level}  ·  Prestige {_progress.Prestige}";
        if (_magicProgress != null)
            metadata += $"  ·  Lv. {_magicProgress.Level}  ·  Prestige {_magicProgress.Prestige}";
        float width = Mathf.Max(
            bodyFont.GetStringSize(_item.Effect.Replace('\n', ' '), fontSize: 13).X,
            bodyFont.GetStringSize(metadata, fontSize: 10).X);
        float panelWidth = Mathf.Clamp(width + 18, 150, 224);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(panelWidth, 0) };
        var style = ProgressionUi.Panel("111c2d", "92774e");
        style.ContentMarginLeft = style.ContentMarginRight = 9;
        style.ContentMarginTop = style.ContentMarginBottom = 7;
        style.ShadowSize = 6;
        style.ShadowColor = new Color("050810a8");
        panel.AddThemeStyleboxOverride("panel", style);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 3);
        panel.AddChild(content);

        Label Line(string text, int size, Color color, Font font = null, bool wrap = true)
        {
            var label = new Label
            {
                Text = text,
                AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
                CustomMinimumSize = new Vector2(wrap ? panelWidth - 18 : 0, 0)
            };
            label.AddThemeFontOverride("font", font ?? bodyFont);
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", color);
            return label;
        }

        content.AddChild(Line(_item.Name, 15, new Color("f4d89f"), UiTypography.Display));
        var tags = new HBoxContainer();
        tags.AddThemeConstantOverride("separation", 9);
        content.AddChild(tags);
        if (_item.Rarity is CardRarityInfo rarity)
            tags.AddChild(Line(rarity.Rarity.ToString(), 10, new Color(CardRarityCatalog.Color(rarity.Rarity)), wrap: false));
        tags.AddChild(Line(_item.Category, 10, new Color("aabbce"), wrap: false));
        content.AddChild(new HSeparator());
        content.AddChild(Line(_item.Effect, 13, new Color("f1f4f9")));
        if (_magicProgress?.BonusSteps > 0)
            content.AddChild(Line(_magicProgress.BonusDisplay(), 11, new Color("f4d89f")));
        content.AddChild(new HSeparator());
        content.AddChild(Line(metadata, 10, new Color("aabbce")));
        return panel;
    }

    private void Frame(float inset, Color color, float drop = 0)
    {
        float l = inset, r = Size.X - inset, t = inset + drop, b = Size.Y - inset + drop;
        DrawColoredPolygon([new(l+5,t),new(r-5,t),new(r,t+5),new(r,b-5),
            new(r-5,b),new(l+5,b),new(l,b-5),new(l,t+5)], color);
    }

    private void Star(Vector2 at, int rays, float outer, float inner, Color color, float turn = 0)
    {
        var points = new Vector2[2 * rays];
        for (int i = 0; i < points.Length; i++)
            points[i] = at + Vector2.Up.Rotated(turn + Mathf.Pi * i / rays) * (i % 2 == 0 ? outer : inner);
        DrawColoredPolygon(points, color);
    }

    private void Ring(float radius, Color color, float width = 1) =>
        DrawArc(Center, radius, 0, Mathf.Tau, 64, color, width, true);

    private void Gem(Vector2 at, float w, float h, Color tint)
    {
        Vector2 n = at + Vector2.Up*h, s = at + Vector2.Down*h;
        Vector2 e = at + Vector2.Right*w, west = at + Vector2.Left*w;
        DrawColoredPolygon([n,e,s,west], tint);
        DrawColoredPolygon([n,e,at], tint.Lightened(0.35f));
        DrawColoredPolygon([n,at,west], Light);
        DrawColoredPolygon([at,e,s], tint.Darkened(0.45f));
    }

    public override void _Draw()
    {
        if (_item == null) return;
        if (_item.Artifact.HasValue || _item.Spell.HasValue || _item.Constellation.HasValue || _item.Blessing.HasValue || _item.Magic.HasValue) return;
        int id = _item.Id;
        var baseColor = new Color(_item.Color);
        var bright = Color.FromHsv((baseColor.H + 0.04f * (id % 3)) % 1, 0.68f, 1);
        var accent = Color.FromHsv((baseColor.H + 0.38f + 0.07f * (id % 5)) % 1, 0.58f, 1);
        Frame(0, new Color("010612"), 5);
        Frame(_lit ? -1 : 0, _lit ? Gold : Light);
        Frame(2, Ink);
        Frame(4, baseColor.Darkened(0.48f));
        Frame(6, baseColor);
        // Radial engraving and a seeded star field stay fixed when pages change.
        for (int i = 0; i < 24; i++)
        {
            float a = i * Mathf.Tau / 24 + id * 0.13f;
            Vector2 Edge(float angle)
            {
                var p = Vector2.Up.Rotated(angle);
                return Center + p / Mathf.Max(Mathf.Abs(p.X)/37, Mathf.Abs(p.Y)/53);
            }
            DrawColoredPolygon([Center, Edge(a), Edge(a+0.12f)], new Color(bright, 0.23f));
        }
        for (int i = 0; i < 18; i++)
        {
            var p = new Vector2(11+(i*31+id*13)%66, 11+(i*i*7+id*23+i*17)%98);
            Star(p, 4, i % 3 == 0 ? 3 : 1.4f, 0.7f, Light);
        }
        foreach (int sign in new[]{-1,1})
        {
            if (sign > 0 && _item.Tier > 0) continue;
            var at = Center + Vector2.Down * sign * 45;
            DrawLine(at - new Vector2(26,0), at + new Vector2(26,0), Gold);
            Star(at, 4, 9, 5, Ink);
            Gem(at, 4, 7, accent);
            for (int j = 1; j <= 1 + id % 3; j++)
                foreach (int side in new[]{-1,1})
                    Gem(at + new Vector2(side*(6+j*6),0), 2, 3, Gold);
        }
        Star(Center, 8+id%6, 37, 22, Ink);
        Star(Center, 8+id%6, 34, 21, Gold);
        DrawCircle(Center, 28, Ink);
        Ring(27, bright, 2);
        Ring(24, Gold);
        DrawCircle(Center, 22, baseColor.Darkened(0.52f));
        DrawEmblem(id, bright, accent);
        Star(new Vector2(23,39), 4, 6, 1.6f, Light);
        Star(new Vector2(65,81), 4, 5, 1.5f, Light);
    }

    private void DrawEmblem(int id, Color bright, Color accent)
    {
        void Shape(Color color, params Vector2[] points) => DrawColoredPolygon(points, color);
        void Symbol(string text)
        {
            var font = ThemeDB.FallbackFont;
            int size = 35;
            float y = Center.Y + (font.GetAscent(size) - font.GetDescent(size)) / 2;
            DrawString(font, new Vector2(0,y+2), text, HorizontalAlignment.Center, 88, size, bright);
            DrawString(font, new Vector2(0,y), text, HorizontalAlignment.Center, 88, size, Light);
        }
        if (_item.Tier > 0)
        {
            // Keep the same star map for each hand and mark its tier with one to three stars.
            for (int i = 0; i < _item.Tier; i++)
            {
                var at = new Vector2(44 + (2 * i + 1 - _item.Tier) * 9, 104);
                Star(at, 5, 9, 4, Ink);
                Star(at, 5, 7, 3, Gold);
            }
            Vector2 previous = Center;
            for (int i = 0; i < 6; i++)
            {
                var point = Center + Vector2.Up.Rotated(i * 1.04f + id * 0.63f) * (11 + (id + i * 7) % 10);
                DrawLine(previous, point, accent, 1.5f, true);
                Star(point, 4, 4, 1.6f, Light);
                previous = point;
            }
            Star(Center, 4, 9, 3, Gold);
            return;
        }
        if (_item.Symbol != null)
        {
            Symbol(_item.Symbol);
            return;
        }
        if (_item.Artifact?.SuitEffect() is { } suit)
        {
            Symbol(suit.Symbol);
            return;
        }
        int motif = _item.Artifact switch
        {
            Artifact.PhoenixHeart => 0, Artifact.HourglassOfEternity => 10,
            Artifact.PhilosophersStone => 2, Artifact.ChaosOrb => 1,
            Artifact.InfinityCore => 11, _ => id % 14
        };
        switch (motif)
        {
            case 0:
                Shape(Gold, new(42,39),new(57,53),new(60,66),new(52,77),new(37,78),new(27,66),new(32,51),new(37,58),new(44,49));
                Shape(bright, new(45,49),new(55,65),new(48,76),new(38,76),new(33,66));
                Gem(new(44,68),5,10,Gold);
                break;
            case 1:
                DrawCircle(Center,18,Gold);
                DrawCircle(Center,15,bright.Darkened(0.3f));
                DrawCircle(Center+new Vector2(-3,-3),11,accent);
                DrawCircle(Center+new Vector2(-7,-7),4,Light);
                Star(Center+new Vector2(6,6),4,8,2,Light);
                break;
            case 2:
                Gem(Center,17,22,bright);
                Gem(Center,9,14,accent);
                break;
            case 3: Symbol("♠"); break;
            case 4:
                Shape(Gold,new(28,46),new(44,42),new(60,46),new(57,68),new(44,80),new(31,68));
                Shape(bright,new(31,49),new(44,45),new(57,49),new(54,66),new(44,76),new(34,66));
                Star(Center,4,13,5,Light);
                break;
            case 5:
                DrawCircle(Center,17,accent);
                DrawCircle(new(49,54),15,baseDark());
                Star(new(50,54),4,10,3,Gold);
                break;
            case 6:
                Shape(Gold,new(25,48),new(37,57),new(44,41),new(51,57),new(63,48),new(57,72),new(31,72));
                DrawRect(new Rect2(32,65,24,4),bright);
                Gem(new(44,62),5,8,accent);
                break;
            case 7:
                for(int r=6;r<=18;r+=6) Ring(r, r==12 ? accent : Gold,2);
                Star(Center,4,21,4,Light);
                break;
            case 8:
                Shape(Gold,new(45,40),new(59,40),new(47,56),new(59,56),new(32,81),new(40,63),new(29,63));
                Shape(Light,new(46,42),new(52,42),new(36,60));
                break;
            case 9:
                Shape(Gold,new(24,60),new(34,50),new(54,50),new(64,60),new(54,70),new(34,70));
                DrawCircle(Center,11,accent);
                Gem(Center,5,11,Ink);
                break;
            case 10:
                Shape(Light,new(31,44),new(57,44),new(44,60));
                Shape(accent,new(31,76),new(57,76),new(44,59));
                foreach(int y in new[]{42,76}) DrawRect(new Rect2(29,y,30,4),Gold);
                break;
            case 11: Symbol("∞"); break;
            case 12: Star(Center,6,21,10,Gold); Gem(Center,8,12,accent); break;
            default:
                DrawCircle(new(44,51),9,Gold);
                DrawCircle(new(44,51),5,Ink);
                DrawRect(new Rect2(42,58,4,20),Gold);
                DrawRect(new Rect2(46,70,7,5),Gold);
                break;
        }
        Color baseDark() => new Color(_item.Color).Darkened(0.52f);
    }
}
