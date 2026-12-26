using Godot;
using System;
using System.Collections.Generic;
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
    private const int Columns = 6, PageSize = Columns * 2;
    private AlbumEntry[] Catalog = [];
    private readonly Dictionary<AlbumSection, AlbumEntry[]> _sections = new();
    private Button _previous, _next;
    private OptionButton _rarityFilter, _categoryFilter, _sort;
    private LineEdit _search;
    private Label _matches;
    private AlbumSection _section;
    private EquipmentInventory _profile;
    private Button _magicMasteryButton;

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
    private Label _pageLabel;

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
        var frame = Add(new Panel(), "Album", 158, 7, 793, 523);
        frame.AddThemeStyleboxOverride("panel", Skin("091a2af5", "65aba9", 16));
        var tray = Add(new Panel(), "Tray", 169, 76, 771, 390);
        tray.AddThemeStyleboxOverride("panel", Skin("061320", "214152", 12));

        for (int i = 0; i < PageSize; i++)
        {
            int slot = i;
            var card = Add(new CollectionCard(), $"Card{i}", 0, 0, 118, 176);
            card.PivotOffset = card.Size / 2;
            card.MouseEntered += () => Hover(slot);
            card.MouseExited += () => { if (_hover == slot) Hover(-1); };
            _cards[i] = card;
        }
        _previous = Nav("Previous", "‹", 170, 481, 36, () => Turn(-1));
        _next = Nav("Next", "›", 904, 481, 36, () => Turn(1));
        _pageLabel = Caption(this, "Page", 209, 481, 76, 35, 13, "fff1cf");
        _magicMasteryButton = Nav("CardProgression", "Card Progression", 455, 481, 190, OpenMagicProgression);
        _magicMasteryButton.AddThemeFontSizeOverride("font_size", 14);
        Nav("Back", "Back", 12, 481, 132, Back);
        var heading = Caption(this, "Heading", 6, 23, 145, 36, 20, "ffda85");
        heading.Text = "Collection";
        heading.AddThemeFontOverride("font", UiTypography.Display);
        var tabs = new ButtonGroup();
        foreach (var section in Enum.GetValues<AlbumSection>())
        {
            string text = section == AlbumSection.ForbiddenMagic ? "Forbidden Magic" : section.ToString();
            var tab = Nav(section.ToString(), text, 12, 83 + (int)section * 49, 132, () => SelectSection(section));
            tab.AddThemeFontSizeOverride("font_size", 13);
            tab.ToggleMode = true;
            tab.ButtonGroup = tabs;
            tab.AddThemeStyleboxOverride("pressed", Skin("844224", "ffce70", 8));
            tab.ButtonPressed = section == AlbumSection.Artifacts;
        }
        _rarityFilter = Add(new OptionButton { FitToLongestItem = false }, "RarityFilter", 12, 344, 132, 35);
        _rarityFilter.AddThemeFontSizeOverride("font_size", 13);
        _rarityFilter.AddItem("All rarities");
        foreach (var rarity in Enum.GetValues<CardRarity>()) _rarityFilter.AddItem(rarity.ToString());
        _rarityFilter.Select(0);
        _rarityFilter.ItemSelected += _ => SelectSection(_section);
        _categoryFilter = Add(new OptionButton { FitToLongestItem = false }, "CategoryFilter", 12, 386, 132, 35);
        _categoryFilter.AddThemeFontSizeOverride("font_size", 13);
        _categoryFilter.AddItem("All categories");
        foreach (string category in SectionEntries(AlbumSection.Artifacts).Select(entry => entry.Category)
            .Distinct().OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
            _categoryFilter.AddItem(category);
        _categoryFilter.Select(0);
        _categoryFilter.ItemSelected += _ => SelectSection(_section);
        _search = Add(new LineEdit { PlaceholderText = "Search by name or effect", ClearButtonEnabled = true },
            "Search", 169, 17, 570, 31);
        _search.TextChanged += _ => SelectSection(_section);
        _sort = Add(new OptionButton { FitToLongestItem = false }, "Sort", 749, 17, 191, 31);
        _sort.AddThemeFontSizeOverride("font_size", 13);
        foreach (string order in new[] { "Catalog order", "Name A–Z", "Name Z–A", "Rarest first", "Common first" })
            _sort.AddItem(order);
        _sort.Select(0);
        _sort.ItemSelected += _ => SelectSection(_section);
        var reset = Nav("ClearFilters", "Clear Filters", 12, 433, 132, ClearFilters);
        reset.AddThemeFontSizeOverride("font_size", 13);
        _matches = Caption(this, "Matches", 169, 50, 771, 24, 13, "b6cad7");
        SelectSection(AlbumSection.Artifacts);
    }

    private AlbumEntry[] SectionEntries(AlbumSection section)
    {
        if (!_sections.TryGetValue(section, out var entries))
            _sections[section] = entries = Entries(section);
        return entries;
    }

    private void ClearFilters()
    {
        _search.Text = "";
        _rarityFilter.Select(0);
        _categoryFilter.Select(0);
        SelectSection(_section);
    }

    private void SelectSection(AlbumSection section)
    {
        _magicMasteryButton.Visible = section != AlbumSection.Artifacts;
        Hover(-1);
        _section = section;
        foreach (var tab in Enum.GetValues<AlbumSection>())
            GetNode<Button>(tab.ToString()).SetPressedNoSignal(tab == section);
        _categoryFilter.Visible = section == AlbumSection.Artifacts;
        string category = _categoryFilter.Visible && _categoryFilter.Selected > 0
            ? _categoryFilter.GetItemText(_categoryFilter.Selected) : null;
        var terms = _search.Text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        var filtered = SectionEntries(section).Where(item => (_rarityFilter.Selected == 0 ||
            item.Rarity is CardRarityInfo rarity && (int)rarity.Rarity == _rarityFilter.Selected - 1) &&
            (category == null || item.Category == category) &&
            terms.All(term => item.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.Effect.Contains(term, StringComparison.OrdinalIgnoreCase)));
        Catalog = (_sort.Selected switch
        {
            1 => filtered.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
            2 => filtered.OrderByDescending(item => item.Name, StringComparer.OrdinalIgnoreCase),
            3 => filtered.OrderByDescending(item => item.Rarity?.Rarity)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
            4 => filtered.OrderBy(item => item.Rarity?.Rarity)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
            _ => filtered
        }).ToArray();
        _matches.Text = $"{Catalog.Length} {(Catalog.Length == 1 ? "match" : "matches")}";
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
        var button = Add(new Button { Text = text,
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
            _pageLabel.Text = "0 / 0";
            return;
        }
        _page = (_page + delta + Pages) % Pages;
        _pageLabel.Text = $"{_page + 1} / {Pages}";
        for (int i = 0; i < PageSize; i++)
        {
            int index = _page * PageSize + i;
            _cards[i].Visible = index < Catalog.Length;
            if (!_cards[i].Visible) continue;
            int row = i / Columns;
            var card = _cards[i];
            card.Position = new Vector2(178 + i % Columns * 127, 89 + row * 184);
            var entry = Catalog[index];
            var progress = entry.Artifact is Artifact artifact ? _profile?.ArtifactAt(artifact) ?? new ArtifactProgress(artifact) : null;
            MagicCardProgress mastery = MagicIdentity(entry) is MagicCardIdentity identity
                ? _profile?.MagicCardAt(identity) ?? new MagicCardProgress(identity) : null;
            card.Display(entry, progress, mastery);
            card.TooltipText = $"{entry.Name}\n{entry.Effect}\n{entry.Category} · {entry.Price} coins · {entry.Rarity?.Rarity}" +
                (progress != null ? $"\nLv. {progress.Level} · Prestige {progress.Prestige}" :
                 mastery != null ? $"\nLv. {mastery.Level} · Prestige {mastery.Prestige} · {mastery.BonusDisplay()}" : "");
        }
        Hover(_hover >= 0 && _cards[_hover].Visible ? _hover : -1);
    }

    private void Hover(int slot)
    {
        if (_hover >= 0) _cards[_hover].Highlight(false);
        _hover = slot;
        if (slot < 0) return;
        _cards[slot].Highlight(true);
    }

    private static MagicCardIdentity? MagicIdentity(AlbumEntry entry)
    {
        if ((entry.Spell ?? entry.Constellation) is Consumable consumable) return MagicCardIdentity.Of(consumable);
        if (entry.Blessing is Blessing blessing) return MagicCardIdentity.Of(blessing);
        if (entry.Magic is ForbiddenMagic magic) return MagicCardIdentity.Of(magic);
        return null;
    }

    private void OpenMagicProgression()
    {
        var family = _section switch
        {
            AlbumSection.Spells => MagicCardFamily.Spell, AlbumSection.Constellations => MagicCardFamily.Constellation,
            AlbumSection.Blessings => MagicCardFamily.Blessing, _ => MagicCardFamily.ForbiddenMagic
        };
        var view = new MagicProgressionWindow { Family = family };
        view.ProfileChanged += profile => { _profile = profile; Turn(0); };
        AddChild(view);
        view.PopupCentered();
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

    public override void _UnhandledInput(InputEvent input)
    {
        if (input.IsActionPressed("ui_cancel")) Back();
        else if (input.IsActionPressed("ui_left") || input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }) Turn(-1);
        else if (input.IsActionPressed("ui_right") || input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }) Turn(1);
        else return;
        GetViewport().SetInputAsHandled();
    }
}
