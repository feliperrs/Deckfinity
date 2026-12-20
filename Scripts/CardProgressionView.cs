using System;
using System.Linq;
using Godot;

public partial class CardProgressionView : VBoxContainer
{
    public event Action Closed;
    private EquipmentInventory _profile;
    private GridContainer _cards;
    private OptionButton _suitFilter, _levelFilter;
    private Label _status;
    private Button _demo, _testVictory;
    private bool _demoMode;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(900, 0);
        AddThemeConstantOverride("separation", 8);
        var heading = new Label { Text = "Card Progression", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 30);
        AddChild(heading);
        var filters = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(filters);
        _suitFilter = new OptionButton { CustomMinimumSize = new Vector2(160, 32) };
        _suitFilter.AddItem("All suits");
        foreach (var suit in Enum.GetValues<Suit>()) _suitFilter.AddItem(suit.ToString());
        _suitFilter.ItemSelected += _ => Refresh();
        filters.AddChild(_suitFilter);
        _levelFilter = new OptionButton { CustomMinimumSize = new Vector2(180, 32) };
        foreach (string label in new[] { "All levels", "Level 1", "Levels 2–24", "Levels 25–49", "Levels 50–99", "Level 100" })
            _levelFilter.AddItem(label);
        _levelFilter.ItemSelected += _ => Refresh();
        filters.AddChild(_levelFilter);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(900, 347), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        _cards = new GridContainer { Columns = 4, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _cards.AddThemeConstantOverride("h_separation", 8);
        _cards.AddThemeConstantOverride("v_separation", 6);
        scroll.AddChild(_cards);
        _status = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        AddChild(_status);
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
        }
        var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(130, 40) };
        back.Pressed += () => Closed?.Invoke();
        actions.AddChild(back);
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
        LoadProfile();
    }

    private void LoadProfile()
    {
        try
        {
            _profile = _demoMode ? CreateDemoProfile() : EquipmentStore.Load();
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

    private void Refresh()
    {
        foreach (Node child in _cards.GetChildren())
        {
            _cards.RemoveChild(child);
            child.QueueFree();
        }
        if (_profile == null) return;
        var entries = CardIdentity.Standard.Select(_profile.CardAt)
            .Where(card => (_suitFilter.Selected == 0 || (int)card.Identity.Suit == _suitFilter.Selected - 1) && MatchesLevel(card.Level)).ToArray();
        foreach (var card in entries)
        {
            var identity = card.Identity;
            var box = new VBoxContainer { CustomMinimumSize = new Vector2(192, 0) };
            box.AddThemeConstantOverride("separation", 2);
            var panel = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var style = new StyleBoxFlat { BgColor = new Color("19263b"), CornerRadiusTopLeft = 5, CornerRadiusTopRight = 5, CornerRadiusBottomLeft = 5, CornerRadiusBottomRight = 5 };
            style.ContentMarginLeft = style.ContentMarginRight = 8;
            style.ContentMarginTop = style.ContentMarginBottom = 4;
            panel.AddThemeStyleboxOverride("panel", style);
            panel.AddChild(box);
            _cards.AddChild(panel);
            var title = new Label { Text = $"{identity.Name} · Lv. {card.Level} · P{card.Prestige}", ClipText = true };
            title.AddThemeColorOverride("font_color", new Color(identity.Suit is Suit.Hearts or Suit.Diamonds ? "ffa7b3" : "edf4ff"));
            title.TooltipText = title.Text;
            box.AddChild(title);
            int basePoints = new Card(identity.Rank, identity.Suit).BasePoints;
            var points = new Label { Text = $"{basePoints} base · +{card.PointBonus} points" };
            points.AddThemeFontSizeOverride("font_size", 13);
            box.AddChild(points);
            int required = CardProgression.RequiredExperience(card.Level);
            box.AddChild(new ProgressBar { MaxValue = required == 0 ? 1 : required, Value = required == 0 ? 1 : card.Experience, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 10) });
            var xp = new Label { Text = required == 0 ? "Max level" : $"{card.Experience} / {required} XP" };
            xp.AddThemeFontSizeOverride("font_size", 12);
            box.AddChild(xp);
        }
        _status.Text = $"{entries.Length} of 52 cards" + (_demoMode ? " · Isolated demo profile" : " · Permanent progression");
    }
}
