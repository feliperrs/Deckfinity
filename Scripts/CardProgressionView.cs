using System;
using System.Linq;
using Godot;

public partial class CardProgressionView : VBoxContainer
{
    public event Action Closed;
    private EquipmentInventory _profile;
    private VBoxContainer _cards;
    private OptionButton _suitFilter, _levelFilter, _prestigeFilter;
    private LineEdit _search;
    private const int PageSize = 8;
    private int _page;
    private Button _previous, _next;
    private Label _status;
    private Button _demo, _testVictory, _testMaxLevel;
    private bool _demoMode;
    private ConfirmationDialog _prestigeDialog;
    private CardProgress _pendingPrestige;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(900, 0);
        Theme = ProgressionUi.Theme();
        AddThemeConstantOverride("separation", 8);
        var heading = new Label { Text = "Card Progression", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 30);
        heading.AddThemeFontOverride("font", UiTypography.Display);
        AddChild(heading);
        AddChild(new Label { Text = "Victory XP: scoring cards 100% · other played cards 50% · discarded cards 0%",
            HorizontalAlignment = HorizontalAlignment.Center });
        var filters = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(filters);
        _suitFilter = new OptionButton { Name = "CardSuitFilter", CustomMinimumSize = new Vector2(160, 32) };
        _suitFilter.AddItem("All suits");
        foreach (var suit in Enum.GetValues<Suit>()) _suitFilter.AddItem(suit.ToString());
        void Filter() { _page = 0; Refresh(); }
        _suitFilter.ItemSelected += _ => Filter();
        filters.AddChild(_suitFilter);
        _levelFilter = new OptionButton { Name = "CardLevelFilter", CustomMinimumSize = new Vector2(180, 32) };
        foreach (string label in new[] { "All levels", "Level 1", "Levels 2–24", "Levels 25–49", "Levels 50–99", "Level 100" })
            _levelFilter.AddItem(label);
        _levelFilter.ItemSelected += _ => Filter();
        filters.AddChild(_levelFilter);
        _prestigeFilter = new OptionButton { Name = "CardPrestigeFilter", CustomMinimumSize = new Vector2(170, 32) };
        foreach (string label in new[] { "All prestige", "Prestige 0", "Prestige 1–9", "Prestige 10–99", "Prestige 100+" })
            _prestigeFilter.AddItem(label);
        _prestigeFilter.ItemSelected += _ => Filter();
        filters.AddChild(_prestigeFilter);
        _search = new LineEdit { Name = "CardSearch", PlaceholderText = "Search rank or suit", ClearButtonEnabled = true, CustomMinimumSize = new Vector2(190, 32) };
        _search.TextChanged += _ => Filter();
        filters.AddChild(_search);
        var content = new HBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        AddChild(content);
        var listPanel = AddCardPanel(content, 302);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 313),
            SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        listPanel.AddChild(scroll);
        _cards = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _cards.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(_cards);
        SetupCardDetails(content);
        var pages = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _previous = new Button { Name = "CardPreviousPage", Text = "‹ Previous", CustomMinimumSize = new Vector2(115, 30) };
        _previous.Pressed += () => { _page--; Refresh(); };
        _status = new Label { HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(300, 0) };
        _next = new Button { Name = "CardNextPage", Text = "Next ›", CustomMinimumSize = new Vector2(115, 30) };
        _next.Pressed += () => { _page++; Refresh(); };
        pages.AddChild(_previous); pages.AddChild(_status); pages.AddChild(_next);
        AddChild(pages);
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(actions);
        if (OS.IsDebugBuild())
        {
            _demo = new Button { Text = "Demo (Test)", CustomMinimumSize = new Vector2(155, 40) };
            _demo.Pressed += ToggleDemo;
            actions.AddChild(_demo);
            _testVictory = new Button { Text = "Test Victory (+100 XP)", CustomMinimumSize = new Vector2(200, 40), Visible = false };
            _testVictory.Pressed += () =>
            {
                _profile.TryAwardCardExperience(Guid.NewGuid(), CardIdentity.Standard.Where(card => card.Suit == Suit.Spades && card.Rank >= Rank.Ten), 100);
                Refresh();
                _status.Text = "Test victory: ten through ace of spades received XP.";
            };
            actions.AddChild(_testVictory);
            _testMaxLevel = new Button { Text = "Test Ace Lv.100", CustomMinimumSize = new Vector2(150, 40), Visible = false };
            _testMaxLevel.Pressed += () =>
            {
                _profile.TryAwardCardExperience(Guid.NewGuid(), new[] { new CardIdentity(Rank.Ace, Suit.Spades) }, 11682);
                Refresh();
                _status.Text = "Test ace of spades reached level 100.";
            };
            actions.AddChild(_testMaxLevel);
        }
        var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(130, 40) };
        back.Pressed += () => Closed?.Invoke();
        actions.AddChild(back);
        _prestigeDialog = new ConfirmationDialog { Title = "Prestige Card", DialogAutowrap = true };
        _prestigeDialog.Confirmed += PrestigeSelected;
        AddChild(_prestigeDialog);
        LoadProfile();
        back.GrabFocus();
    }

    public static EquipmentInventory CreateDemoProfile()
    {
        var profile = new EquipmentInventory();
        foreach (var identity in CardIdentity.Standard)
        {
            int level = identity == new CardIdentity(Rank.Ace, Suit.Spades) ? 100 : 1 + ((int)identity.Rank - 2 + 13 * (int)identity.Suit) * 99 / 52;
            int experience = Enumerable.Range(1, level - 1).Sum(CardProgression.RequiredExperience);
            if (experience > 0) profile.TryAwardCardExperience(Guid.NewGuid(), new[] { identity }, experience);
        }
        return profile;
    }

    private void ToggleDemo()
    {
        _demoMode = !_demoMode;
        _demo.Text = _demoMode ? "Real Profile" : "Demo (Test)";
        _testVictory.Visible = _demoMode;
        _testMaxLevel.Visible = _demoMode;
        LoadProfile();
    }

    private void LoadProfile()
    {
        try
        {
            _profile = _demoMode ? CreateDemoProfile() : EquipmentStore.Load();
            _page = 0;
            _selectedCard = null;
            _prestigeBefore = _prestigeAfter = null;
            Refresh();
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _profile = null;
            Refresh();
            _status.Text = "Could not load card progression. Return and try again.";
        }
    }

    private bool MatchesLevel(int level) => _levelFilter.Selected switch
    {
        1 => level == 1,
        2 => level is >= 2 and <= 24,
        3 => level is >= 25 and <= 49,
        4 => level is >= 50 and <= 99,
        5 => level == 100,
        _ => true
    };

    private bool MatchesPrestige(CardProgress card) => _prestigeFilter.Selected switch
    {
        1 => card.Prestige.IsZero,
        2 => card.Prestige >= 1 && card.Prestige < 10,
        3 => card.Prestige >= 10 && card.Prestige < 100,
        4 => card.Prestige >= 100,
        _ => true
    };

    private void ConfirmPrestige(CardProgress card)
    {
        if (card == null || card.Level != CardProgression.MaxLevel) return;
        _pendingPrestige = card;
        var after = CardProgression.Prestige(card);
        _prestigeDialog.DialogText = $"{card.Identity.Name} · Prestige {card.Prestige} → {after.Prestige}\n" +
            $"Level {card.Level} → {after.Level} · XP resets to {after.Experience}\n" +
            $"Total Card Points {BasePoints(card) + card.PointBonus} → {BasePoints(after) + after.PointBonus}\n" +
            $"Permanent Card Points +{card.PermanentPointBonus} → +{after.PermanentPointBonus}";
        _prestigeDialog.PopupCentered(new Vector2I(630, 240));
    }

    private void PrestigeSelected()
    {
        var selected = _pendingPrestige;
        if (selected == null) return;
        bool Change(EquipmentInventory profile) => profile.CardAt(selected.Identity) == selected && profile.TryPrestigeCard(selected.Identity);
        try
        {
            bool changed = _demoMode ? Change(_profile) : EquipmentStore.Update(Change, out _profile);
            if (changed)
            {
                _prestigeBefore = selected;
                _prestigeAfter = _profile.CardAt(selected.Identity);
            }
            Refresh(keepSelection: changed);
            _status.Text = changed ? $"{selected.Identity.Name} prestiged successfully." : "Card progression changed. Try again.";
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not save card prestige. Try again.";
        }
    }

    private void Refresh(bool keepSelection = false)
    {
        foreach (Node child in _cards.GetChildren())
        {
            _cards.RemoveChild(child);
            child.QueueFree();
        }
        if (_profile == null)
        {
            _previous.Disabled = _next.Disabled = true;
            RenderCardDetails(null);
            return;
        }
        var terms = _search.Text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        bool MatchesSearch(CardIdentity identity)
        {
            string name = $"{identity.Name} {identity.Rank} of {identity.Suit}";
            return terms.All(term => name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        var entries = CardIdentity.Standard.Select(_profile.CardAt)
            .Where(card => (_suitFilter.Selected == 0 || (int)card.Identity.Suit == _suitFilter.Selected - 1) &&
                MatchesLevel(card.Level) && MatchesPrestige(card) &&
                MatchesSearch(card.Identity)).ToArray();
        int pageCount = Math.Max(1, (entries.Length + PageSize - 1) / PageSize);
        _page = Math.Clamp(_page, 0, pageCount - 1);
        var visible = entries.Skip(_page * PageSize).Take(PageSize).ToArray();
        if (!keepSelection && !visible.Any(card => card.Identity == _selectedCard))
            _selectedCard = visible.FirstOrDefault()?.Identity;
        foreach (var card in visible)
        {
            bool selected = card.Identity == _selectedCard;
            var tile = new Button
            {
                Text = $"{card.Identity.Name}  ·  Lv.{card.Level}  ·  P{ProgressionUi.Compact(card.Prestige)}",
                CustomMinimumSize = new Vector2(0, 35), ClipText = true,
                TooltipText = $"{card.Identity.Name} · Level {card.Level} · Prestige {card.Prestige}"
            };
            tile.AddThemeFontSizeOverride("font_size", 14);
            tile.AddThemeStyleboxOverride("normal", ProgressionUi.Panel(selected ? "344454" : "192638",
                selected ? "dcb67e" : "455668"));
            tile.AddThemeColorOverride("font_color",
                new Color(card.Identity.Suit is Suit.Hearts or Suit.Diamonds ? "ffa7b3" : "e2edff"));
            tile.Pressed += () =>
            {
                _selectedCard = card.Identity;
                Refresh();
            };
            _cards.AddChild(tile);
        }
        RenderCardDetails(_selectedCard is CardIdentity identity ? _profile.CardAt(identity) : null);
        _previous.Disabled = _page == 0;
        _next.Disabled = _page == pageCount - 1;
        _status.Text = $"{entries.Length} of 52 · Page {_page + 1}/{pageCount}" + (_demoMode ? " · Demo" : "");
    }
}
