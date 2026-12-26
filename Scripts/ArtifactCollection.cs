using Godot;
using System;
using System.Linq;

public enum AlbumSection { Artifacts, Spells, Constellations, Blessings, ForbiddenMagic }
public record AlbumEntry(int Id, string Name, string Effect, string Category, int Price, string Color,
    string Symbol = null, Artifact? Artifact = null, int Tier = 0, Consumable? Spell = null, Consumable? Constellation = null, Blessing? Blessing = null, ForbiddenMagic? Magic = null)
{
    public CardRarityInfo Rarity => Artifact is Artifact artifact ? CardRarityCatalog.Info(artifact)
        : Spell is Consumable spell ? CardRarityCatalog.Info(spell)
        : Constellation is Consumable constellation ? CardRarityCatalog.Info(constellation)
        : Blessing is Blessing blessing ? CardRarityCatalog.Info(blessing)
        : Magic is ForbiddenMagic magic ? CardRarityCatalog.Info(magic) : null;
}

public partial class ArtifactCollection : Control
{
    private const int Columns = 5, PageSize = Columns * 3;
    private AlbumEntry[] Catalog = [];
    private Button _previous, _next;
    private OptionButton _rarityFilter;
    private AlbumSection _section;
    private EquipmentInventory _profile;

    private static AlbumEntry[] Entries(AlbumSection section)
    {
        if (section == AlbumSection.Artifacts)
            return Enum.GetValues<Artifact>().Select(item =>
            {
                var info = item.Info();
                string extra = item == Artifact.ChaosOrb ? "\n" + PlayEffects.OrbOdds : "";
                return new AlbumEntry((int)item, info.Name, info.Effect + extra, Category(item),
                    info.Price, info.Color, Artifact: item);
            }).ToArray();

        if (section == AlbumSection.Blessings)
            return Enum.GetValues<Blessing>().Select(item =>
            {
                var info = item.Info();
                return new AlbumEntry((int)item, info.Name, info.Effect, "Blessing", info.Price, "e9ddc4", Blessing: item);
            }).ToArray();

        if (section == AlbumSection.ForbiddenMagic)
            return Enum.GetValues<ForbiddenMagic>().Select(item =>
                new AlbumEntry((int)item, item.DisplayName(), item.Info().Effect, "Forbidden Magic",
                    MagicCatalog.Price, "8c2149", item.Info().Symbol, Magic: item)).ToArray();

        bool spells = section == AlbumSection.Spells;
        var items = spells ? Enum.GetValues<Consumable>().Where(item => item.IsSpell()) : ConsumableCatalog.Constellations();
        return items.Select(item =>
        {
            var info = item.Info();
            string symbol = item.Spell()?.Target switch
            {
                Suit.Hearts => "♥", Suit.Clubs => "♣", Suit.Diamonds => "♦", Suit.Spades => "♠", _ => null
            };
            return new AlbumEntry((int)(spells ? item : item.BaseStar()), item.DisplayName(), info.Description, spells ? "Spell" : "Constellation",
                info.Price, spells ? "127672" : "48328c", symbol, Tier: spells ? 0 : item.Tier(),
                Spell: spells ? item : null, Constellation: spells ? null : item);
        }).ToArray();
    }
    private int Pages => (Catalog.Length + PageSize - 1) / PageSize;
    private readonly CollectionCard[] _cards = new CollectionCard[PageSize];
    private int _page, _hover = -1;
    private Panel _tip;
    private Label _title, _description, _footer, _pageLabel;

    public override void _Ready()
    {
        try { _profile = EquipmentStore.Load(); }
        catch (Exception error) { GD.PushError($"Could not read artifact progression: {error.Message}"); }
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
            var card = Add(new CollectionCard(), $"Card{i}", 0, 0, 88, 121);
            card.PivotOffset = card.Size / 2;
            card.MouseEntered += () => Hover(slot);
            card.MouseExited += () => { if (_hover == slot) Hover(-1); };
            _cards[i] = card;
        }
        _previous = Nav("Previous", "‹", 324, 440, 52, () => Turn(-1));
        _next = Nav("Next", "›", 584, 440, 52, () => Turn(1));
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
        var heading = Caption(this, "Heading", 10, 103, 178, 36, 21, "ffda85");
        heading.Text = "Collection";
        heading.AddThemeFontOverride("font", UiTypography.Display);
        var tabs = new ButtonGroup();
        foreach (var section in Enum.GetValues<AlbumSection>())
        {
            string text = section == AlbumSection.ForbiddenMagic ? "Forbidden Magic" : section.ToString();
            var tab = Nav(section.ToString(), text, 12, 150 + (int)section * 48, 174, () => SelectSection(section));
            tab.AddThemeFontSizeOverride("font_size", 16);
            tab.ToggleMode = true;
            tab.ButtonGroup = tabs;
            tab.AddThemeStyleboxOverride("pressed", Skin("844224", "ffce70", 8));
            tab.ButtonPressed = section == AlbumSection.Artifacts;
        }
        _rarityFilter = Add(new OptionButton(), "RarityFilter", 12, 402, 174, 35);
        _rarityFilter.AddThemeFontSizeOverride("font_size", 14);
        _rarityFilter.AddItem("All rarities");
        foreach (var rarity in Enum.GetValues<CardRarity>()) _rarityFilter.AddItem(rarity.ToString());
        _rarityFilter.Select(0);
        _rarityFilter.ItemSelected += _ => SelectSection(_section);
        SelectSection(AlbumSection.Artifacts);
    }

    private void SelectSection(AlbumSection section)
    {
        Hover(-1);
        _section = section;
        Catalog = Entries(section).Where(item => _rarityFilter.Selected == 0 ||
            item.Rarity is CardRarityInfo rarity && (int)rarity.Rarity == _rarityFilter.Selected - 1).ToArray();
        _page = 0;
        _previous.Visible = _next.Visible = Pages > 1;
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

    private Button Nav(string name, string text, int x, int y, int width, Action action)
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
        return button;
    }

    private void Turn(int delta)
    {
        if (Pages == 0)
        {
            foreach (var card in _cards) card.Hide();
            _pageLabel.Text = "0 cards";
            return;
        }
        _page = (_page + delta + Pages) % Pages;
        int count = Math.Min(PageSize, Catalog.Length - _page * PageSize);
        int rows = (count + Columns - 1) / Columns;
        _pageLabel.Text = Pages == 1 ? $"{count} cards" : $"Page  {_page + 1} / {Pages}";
        for (int i = 0; i < PageSize; i++)
        {
            int index = _page * PageSize + i;
            _cards[i].Visible = index < Catalog.Length;
            if (!_cards[i].Visible) continue;
            int row = i / Columns;
            int width = Math.Min(Columns, count - row * Columns);
            float offset = i % Columns - (width - 1) / 2f;
            var card = _cards[i];
            card.Position = new Vector2(436 + offset * 104, 162 + (row - (rows - 1) / 2f) * 131 + offset * offset);
            card.RotationDegrees = offset * 1.25f;
            var entry = Catalog[index];
            card.Display(entry, entry.Artifact is Artifact artifact ? _profile?.ArtifactAt(artifact) ?? new ArtifactProgress(artifact) : null);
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
        _title.Text = item.Name;
        _description.Text = item.Effect;
        _footer.Text = $"{item.Category}   ·   {item.Price} coins\n{CardRarityCatalog.Label(item.Rarity)}";
        if (item.Artifact is Artifact artifact)
        {
            var progress = _profile?.ArtifactAt(artifact) ?? new ArtifactProgress(artifact);
            _footer.Text += $"\nLv. {progress.Level} · P{ProgressionUi.Compact(progress.Prestige)}";
            _footer.TooltipText = $"Prestige {progress.Prestige} · {progress.MultiplierDisplay} Mult";
        }
        else _footer.TooltipText = "";
        float height = Mathf.Max(52, _description.GetCombinedMinimumSize().Y);
        _description.Size = new Vector2(226, height);
        _footer.Position = new Vector2(4, 35 + height);
        _footer.Size = new Vector2(238, item.Artifact.HasValue ? 62 : 46);
        _tip.Size = new Vector2(246, height + (item.Artifact.HasValue ? 101 : 85));
        var center = card.Position + card.Size / 2;
        float top = slot < Columns ? center.Y + 74 : center.Y - 74 - _tip.Size.Y;
        _tip.Position = new Vector2(center.X - 123, Mathf.Clamp(top, 5, 535 - _tip.Size.Y));
        _tip.Show();
    }

    internal static string Category(Artifact item)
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
