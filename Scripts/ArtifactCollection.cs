using Godot;
using System;

public partial class ArtifactCollection : Control
{
    private const int Columns = 5, PageSize = Columns * 3;
    private static readonly Artifact[] Catalog = Enum.GetValues<Artifact>();
    private static int Pages => (Catalog.Length + PageSize - 1) / PageSize;
    private readonly CollectionCard[] _cards = new CollectionCard[PageSize];
    private int _page, _hover = -1;
    private Panel _tip;
    private Label _title, _description, _footer, _pageLabel;

    public override void _Ready()
    {
        Add(new TextureRect {
            Texture = Game.BattleTexture("Arena"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered
        }, "Arena", 0, 0, 960, 540);
        Add(new ColorRect { Color = new Color("040e20a8") }, "Shade", 0, 0, 960, 540);
        var frame = Add(new Panel(), "Album", 198, 7, 564, 523);
        frame.AddThemeStyleboxOverride("panel", Skin("091a2af5", "65aba9", 16));
        var tray = Add(new Panel(), "Tray", 213, 20, 534, 409);
        tray.AddThemeStyleboxOverride("panel", Skin("061320", "214152", 12));

        for (int i = 0; i < PageSize; i++)
        {
            int slot = i;
            int col = i % Columns;
            var card = Add(new CollectionCard(), $"Card{i}", 228 + col * 104,
                31 + i / Columns * 131 + (col - 2) * (col - 2), 88, 121);
            card.PivotOffset = card.Size / 2;
            card.RotationDegrees = (col - 2) * 1.25f;
            card.MouseEntered += () => Hover(slot);
            card.MouseExited += () => { if (_hover == slot) Hover(-1); };
            _cards[i] = card;
        }
        Nav("Previous", "‹", 324, 440, 52, () => Turn(-1));
        Nav("Next", "›", 584, 440, 52, () => Turn(1));
        _pageLabel = Caption(this, "Page", 380, 440, 200, 35, 18, "fff1cf");
        Nav("Back", "Back", 216, 483, 528, Back);

        _tip = Add(new Panel { ZIndex = 10, MouseFilter = MouseFilterEnum.Ignore }, "Details", 0, 0, 246, 140);
        _tip.AddThemeStyleboxOverride("panel", Skin("101c30", "ffda85", 12));
        _title = Caption(_tip, "Title", 5, 4, 236, 30, 17, "ffdf95");
        _description = Caption(_tip, "Description", 10, 35, 226, 70, 14, "122539");
        _description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var paper = Skin("fff7e5", "fff7e5", 7);
        paper.ShadowSize = 0;
        paper.SetContentMarginAll(6);
        _description.AddThemeStyleboxOverride("normal", paper);
        _footer = Caption(_tip, "Footer", 4, 105, 238, 30, 14, "86e3d4");
        Turn(0);
    }

    private static StyleBoxFlat Skin(string fill, string rim, int radius)
    {
        var box = new StyleBoxFlat { BgColor = new Color(fill), BorderColor = new Color(rim),
            ShadowColor = new Color("010812ac"), ShadowSize = 4, ShadowOffset = new Vector2(0, 4) };
        box.SetCornerRadiusAll(radius);
        box.SetBorderWidthAll(2);
        return box;
    }

    private T Add<T>(T node, string name, int x, int y, int w, int h) where T : Control
    {
        node.Name = name;
        node.Position = new Vector2(x, y);
        node.Size = new Vector2(w, h);
        AddChild(node);
        return node;
    }

    private static Label Caption(Control parent, string name, int x, int y, int w, int h, int size, string color)
    {
        var label = new Label { Name = name, Position = new Vector2(x, y), Size = new Vector2(w, h),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        parent.AddChild(label);
        return label;
    }

    private void Nav(string name, string text, int x, int y, int width, Action action)
    {
        bool back = name == "Back";
        var button = Add(new Button { Text = text, FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand }, name, x, y, width, 35);
        button.AddThemeFontSizeOverride("font_size", back ? 17 : 23);
        string rim = back ? "ffce70" : "64cfc5";
        button.AddThemeStyleboxOverride("normal", Skin(back ? "974426" : "125766", rim, 8));
        button.AddThemeStyleboxOverride("hover", Skin(back ? "b95329" : "167b83", "ffefa2", 8));
        button.AddThemeStyleboxOverride("pressed", Skin("132f44", rim, 8));
        button.Pressed += action;
    }

    private void Turn(int delta)
    {
        _page = (_page + delta + Pages) % Pages;
        _pageLabel.Text = $"Page  {_page + 1} / {Pages}";
        for (int i = 0; i < PageSize; i++)
        {
            int index = _page * PageSize + i;
            _cards[i].Visible = index < Catalog.Length;
            if (_cards[i].Visible) _cards[i].Display(Catalog[index]);
        }
        Hover(_hover >= 0 && _cards[_hover].Visible ? _hover : -1);
    }

    private void Hover(int slot)
    {
        if (_hover >= 0) _cards[_hover].Highlight(false);
        _hover = slot;
        _tip.Hide();
        if (slot < 0) return;
        var card = _cards[slot];
        card.Highlight(true);
        var item = Catalog[_page * PageSize + slot];
        var info = item.Info();
        _title.Text = info.Name;
        _description.Text = info.Effect + (item == Artifact.ChaosOrb ? "\n" + PlayEffects.OrbOdds : "");
        _footer.Text = $"{Category(item)}   ·   {info.Price} coins";
        float height = Mathf.Max(52, _description.GetCombinedMinimumSize().Y);
        _description.Size = new Vector2(226, height);
        _footer.Position = new Vector2(4, 35 + height);
        _tip.Size = new Vector2(246, height + 69);
        var center = card.Position + card.Size / 2;
        float top = slot < Columns ? center.Y + 74 : center.Y - 74 - _tip.Size.Y;
        _tip.Position = new Vector2(center.X - 123, Mathf.Clamp(top, 5, 535 - _tip.Size.Y));
        _tip.Show();
    }

    private static string Category(Artifact item)
    {
        if (item is Artifact.ArcaneMastery or Artifact.DarkGrimoire || item.MagicArtifactInfo() != null) return "Magic";
        if (item.TransformationInfo() != null) return "Transformation";
        if (item.CompositionInfo() != null) return "Deck Composition";
        if (item.DiscardInfo() != null) return "Discard";
        if (item.ConditionalInfo() != null) return "Conditional";
        if (item.CopyInfo() != null) return "Copy";
        if (item.SynergyInfo() != null) return "Synergy";
        if (item.RetriggerInfo() != null) return "Retrigger";
        if (item.RuleInfo() != null) return "Rule Modifier";
        if (item.RiskInfo() != null) return "Risk";
        if (item.EvolutionInfo() != null) return "Evolving";
        if (item.SupportEffect() != null) return "Support";
        if (item.EconomyEffect() != null) return "Economy";
        if (item.SuitEffect() != null) return "Suit";
        if (item.ScoringEffect() != null) return "Rank";
        if (item.HandEffect() != null) return "Poker Hand";
        return item >= Artifact.PhoenixHeart ? "Special" : "Scoring";
    }

    private void Back() => GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");

    public override void _Input(InputEvent input)
    {
        if (input.IsActionPressed("ui_cancel")) Back();
        else if (input.IsActionPressed("ui_left") || input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }) Turn(-1);
        else if (input.IsActionPressed("ui_right") || input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }) Turn(1);
        else return;
        GetViewport().SetInputAsHandled();
    }
}
