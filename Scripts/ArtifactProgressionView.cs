using System;
using System.Linq;
using Godot;

public partial class ArtifactProgressionView : VBoxContainer
{
    private const int PageSize = 9;
    public event Action Closed;
    private EquipmentInventory _profile;
    private GridContainer _cards;
    private OptionButton _familyFilter, _categoryFilter, _levelFilter, _prestigeFilter;
    private LineEdit _search;
    private Label _status, _heading;
    private Button _previous, _next, _demo, _testVictory, _testMaxLevel;
    private ConfirmationDialog _prestigeDialog;
    private ArtifactProgress _pendingPrestige;
    private MagicCardProgress _pendingMagicPrestige;
    private bool _demoMode;
    private int _page;
    private readonly string[] _categories = ArtifactProgression.Catalog.Select(ArtifactCollection.Category).Distinct().OrderBy(category => category).ToArray();

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(900, 0);
        Theme = ProgressionUi.Theme();
        AddThemeConstantOverride("separation", 8);
        _heading = new Label { Text = "Artifact Progression", HorizontalAlignment = HorizontalAlignment.Center };
        _heading.AddThemeFontSizeOverride("font_size", 30);
        _heading.AddThemeFontOverride("font", UiTypography.Display);
        AddChild(_heading);
        var filters = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(filters);
        _familyFilter = new OptionButton { Name = "ProgressionFamily", CustomMinimumSize = new Vector2(160, 32) };
        _familyFilter.AddItem("Artifacts");
        foreach (var family in Enum.GetValues<MagicCardFamily>())
            _familyFilter.AddItem(new MagicCardIdentity(family, 0).Category);
        _familyFilter.ItemSelected += _ => ResetPage();
        filters.AddChild(_familyFilter);
        _search = new LineEdit { Name = "ArtifactSearch", PlaceholderText = "Search Artifacts", CustomMinimumSize = new Vector2(180, 32), ClearButtonEnabled = true };
        _search.TextChanged += _ => ResetPage();
        filters.AddChild(_search);
        _categoryFilter = new OptionButton { CustomMinimumSize = new Vector2(168, 32) };
        _categoryFilter.AddItem("All categories");
        foreach (var category in _categories) _categoryFilter.AddItem(category);
        _categoryFilter.ItemSelected += _ => ResetPage();
        filters.AddChild(_categoryFilter);
        _levelFilter = new OptionButton { CustomMinimumSize = new Vector2(160, 32) };
        foreach (string label in new[] { "All levels", "Level 1", "Levels 2–24", "Levels 25–49", "Levels 50–99", "Level 100" })
            _levelFilter.AddItem(label);
        _levelFilter.ItemSelected += _ => ResetPage();
        filters.AddChild(_levelFilter);
        _prestigeFilter = new OptionButton { CustomMinimumSize = new Vector2(170, 32) };
        foreach (string label in new[] { "All prestige", "Prestige 0", "Prestige 1–9", "Prestige 10–99", "Prestige 100+" })
            _prestigeFilter.AddItem(label);
        _prestigeFilter.ItemSelected += _ => ResetPage();
        filters.AddChild(_prestigeFilter);
        _cards = new GridContainer { Columns = 3, CustomMinimumSize = new Vector2(900, 338) };
        _cards.AddThemeConstantOverride("h_separation", 8);
        _cards.AddThemeConstantOverride("v_separation", 6);
        AddChild(_cards);
        var navigation = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(navigation);
        _previous = new Button { Text = "Previous", CustomMinimumSize = new Vector2(120, 32) };
        _previous.Pressed += () => { _page--; Refresh(); };
        navigation.AddChild(_previous);
        _status = new Label { HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(400, 0) };
        navigation.AddChild(_status);
        _next = new Button { Text = "Next", CustomMinimumSize = new Vector2(120, 32) };
        _next.Pressed += () => { _page++; Refresh(); };
        navigation.AddChild(_next);
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(actions);
        if (OS.IsDebugBuild())
        {
            _demo = new Button { Text = "Demo (Test)", CustomMinimumSize = new Vector2(155, 38) };
            _demo.Pressed += ToggleDemo;
            actions.AddChild(_demo);
            _testVictory = new Button { Text = "Test Victory (+100 XP)", CustomMinimumSize = new Vector2(210, 38), Visible = false };
            _testVictory.Pressed += () =>
            {
                _profile.TryAwardArtifactExperience(Guid.NewGuid(), ArtifactProgression.Catalog.Take(5), 100);
                Refresh();
                _status.Text = "Test victory: first five Artifacts received XP.";
            };
            actions.AddChild(_testVictory);
            _testMaxLevel = new Button { Text = "Test Ember Lv.100", CustomMinimumSize = new Vector2(165, 38), Visible = false };
            _testMaxLevel.Pressed += () =>
            {
                _profile.TryAwardArtifactExperience(Guid.NewGuid(), new[] { Artifact.Ember }, 11682);
                Refresh();
                _status.Text = "Test Ember reached level 100.";
            };
            actions.AddChild(_testMaxLevel);
        }
        var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(130, 38) };
        back.Pressed += () => Closed?.Invoke();
        actions.AddChild(back);
        _prestigeDialog = new ConfirmationDialog { Title = "Prestige Artifact", DialogAutowrap = true };
        _prestigeDialog.Confirmed += PrestigeSelected;
        AddChild(_prestigeDialog);
        LoadProfile();
        back.GrabFocus();
    }

    public static EquipmentInventory CreateDemoProfile()
    {
        var profile = new EquipmentInventory();
        foreach (var identity in ArtifactProgression.Catalog)
        {
            int level = identity == Artifact.Ember ? 100 : 1 + (int)identity % 99;
            int experience = Enumerable.Range(1, level - 1).Sum(ArtifactProgression.RequiredExperience);
            if (experience > 0) profile.TryAwardArtifactExperience(Guid.NewGuid(), new[] { identity }, experience);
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
            ResetPage();
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _profile = null;
            Refresh();
            _status.Text = "Could not load Artifact progression.";
        }
    }

    private void ResetPage()
    {
        _page = 0;
        Refresh();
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

    private bool MatchesPrestige(System.Numerics.BigInteger prestige) => _prestigeFilter.Selected switch
    {
        1 => prestige.IsZero,
        2 => prestige >= 1 && prestige < 10,
        3 => prestige >= 10 && prestige < 100,
        4 => prestige >= 100,
        _ => true
    };

    private void ConfirmPrestige(ArtifactProgress artifact)
    {
        _pendingPrestige = artifact;
        _pendingMagicPrestige = null;
        _prestigeDialog.Title = "Prestige Artifact";
        _prestigeDialog.DialogText = ArtifactProgression.PrestigePreview(artifact);
        _prestigeDialog.PopupCentered(new Vector2I(630, 250));
    }

    private void PrestigeSelected()
    {
        if (_pendingMagicPrestige is MagicCardProgress magic)
        {
            SavePrestige(profile => profile.MagicCardAt(magic.Identity) == magic && profile.TryPrestigeMagicCard(magic.Identity), magic.Identity.Name);
            return;
        }
        var selected = _pendingPrestige;
        if (selected == null) return;
        SavePrestige(profile => profile.ArtifactAt(selected.Identity) == selected && profile.TryPrestigeArtifact(selected.Identity), selected.Identity.Info().Name);
    }

    private void SavePrestige(Func<EquipmentInventory, bool> change, string name)
    {
        try
        {
            bool changed = _demoMode ? change(_profile) : EquipmentStore.Update(change, out _profile);
            Refresh();
            _status.Text = changed ? $"{name} prestiged successfully." : "Card progression changed. Try again.";
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not save card prestige. Try again.";
        }
    }

    private void Refresh()
    {
        foreach (Node child in _cards.GetChildren())
        {
            _cards.RemoveChild(child);
            child.QueueFree();
        }
        if (_profile == null)
        {
            _previous.Disabled = _next.Disabled = true;
            if (_testVictory != null) _testVictory.Disabled = true;
            if (_testMaxLevel != null) _testMaxLevel.Disabled = true;
            return;
        }
        if (_testVictory != null) _testVictory.Disabled = false;
        if (_testMaxLevel != null) _testMaxLevel.Disabled = _profile.ArtifactAt(Artifact.Ember).Level == ArtifactProgression.MaxLevel;
        bool artifacts = _familyFilter.Selected <= 0;
        _categoryFilter.Visible = artifacts;
        var family = (MagicCardFamily)(_familyFilter.Selected - 1);
        string category = artifacts ? "Artifacts" : new MagicCardIdentity(family, 0).Category;
        _heading.Text = artifacts ? "Artifact Progression" : $"{category} Progression";
        _search.PlaceholderText = $"Search {category}";
        if (_testVictory != null) _testVictory.Visible = _testMaxLevel.Visible = _demoMode && artifacts;
        if (!artifacts)
        {
            var catalog = MagicCardIdentity.Catalog.Where(card => card.Family == family).ToArray();
            var matching = catalog.Where(card => card.Name.Contains(_search.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                .Select(_profile.MagicCardAt).Where(card => MatchesLevel(card.Level) && MatchesPrestige(card.Prestige)).ToArray();
            UpdatePagination(matching.Length, catalog.Length);
            foreach (var card in matching.Skip(_page * PageSize).Take(PageSize)) AddMagicCard(card);
            return;
        }
        var entries = ArtifactProgression.Catalog.Where(artifact =>
            (_categoryFilter.Selected == 0 || ArtifactCollection.Category(artifact) == _categories[_categoryFilter.Selected - 1]) &&
            artifact.Info().Name.Contains(_search.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(_profile.ArtifactAt).Where(artifact => MatchesLevel(artifact.Level) && MatchesPrestige(artifact.Prestige)).ToArray();
        UpdatePagination(entries.Length, ArtifactProgression.Catalog.Count);
        foreach (var artifact in entries.Skip(_page * PageSize).Take(PageSize)) AddArtifact(artifact);
    }

    private void UpdatePagination(int count, int total)
    {
        int pages = Math.Max(1, (count + PageSize - 1) / PageSize);
        _page = Math.Clamp(_page, 0, pages - 1);
        _previous.Disabled = _page == 0;
        _next.Disabled = _page == pages - 1;
        _status.Text = $"{count} of {total} · Page {_page + 1}/{pages}" + (_demoMode ? " · Demo" : "");
    }

    private void AddArtifact(ArtifactProgress artifact)
    {
        var info = artifact.Identity.Info();
        AddCard(info.Name, info.Effect, info.Color, artifact.Level, artifact.Experience, artifact.Prestige,
            $"{ArtifactCollection.Category(artifact.Identity)} · {artifact.MultiplierDisplay} Mult",
            $"Permanent {artifact.PermanentMultiplierDisplay} · Next {artifact.NextPrestigeMultiplierDisplay}",
            ArtifactProgression.RequiredExperience(artifact.Level), face => face.Display(artifact.Identity, artifact),
            () => ConfirmPrestige(artifact), ArtifactProgression.PrestigePreview(artifact));
    }

    private void AddMagicCard(MagicCardProgress card)
    {
        var identity = card.Identity;
        var next = card with { Level = 1, Experience = 0, Prestige = card.Prestige + 1 };
        string effect = identity.Family switch
        {
            MagicCardFamily.Blessing => ((Blessing)identity.Id).Info().Effect,
            MagicCardFamily.ForbiddenMagic => ((ForbiddenMagic)identity.Id).Info().Effect,
            _ => ((Consumable)identity.Id).Info().Description
        };
        string color = identity.Family switch
        {
            MagicCardFamily.Spell => "7ba3ea", MagicCardFamily.Constellation => "6ac8a3",
            MagicCardFamily.Blessing => "cbb889", _ => "bc617c"
        };
        int nextMilestone = (card.Level / 5 + 1) * 5;
        string milestone = card.Level == MagicCardProgress.MaxLevel
            ? "Prestige available"
            : $"Lv.{nextMilestone} · {(card with { Level = nextMilestone }).BonusDisplay()}";
        string preview = $"{identity.Name} · Prestige {card.Prestige} → {next.Prestige}\n" +
            $"Level 100 → 1 · XP resets to 0\n{card.BonusDisplay()} → {next.BonusDisplay()}\n" +
            $"Current permanent bonus: {(card with { Level = 1 }).BonusDisplay()}";
        AddCard(identity.Name, effect, color, card.Level, card.Experience, card.Prestige,
            card.BonusDisplay(), milestone,
            MagicCardProgress.RequiredExperience(card.Level), face =>
            {
                switch (identity.Family)
                {
                    case MagicCardFamily.Blessing: face.Display((Blessing)identity.Id, card); break;
                    case MagicCardFamily.ForbiddenMagic: face.Display((ForbiddenMagic)identity.Id, card); break;
                    default: face.Display((Consumable)identity.Id, progress: card); break;
                }
            }, () =>
            {
                _pendingPrestige = null;
                _pendingMagicPrestige = card;
                _prestigeDialog.Title = "Prestige Card";
                _prestigeDialog.DialogText = preview;
                _prestigeDialog.PopupCentered(new Vector2I(520, 200));
            }, preview);
    }

    private void AddCard(string name, string effect, string color, int level, int experience, System.Numerics.BigInteger prestigeRank,
        string bonusText, string permanentText, int required, Action<ArtifactCardFace> draw, Action confirm, string preview)
    {
        var panel = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var style = new StyleBoxFlat { BgColor = new Color("19263b"), BorderColor = new Color(color) };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(6);
        style.SetContentMarginAll(4);
        panel.AddThemeStyleboxOverride("panel", style);
        _cards.AddChild(panel);
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(270, 0) };
        row.AddThemeConstantOverride("separation", 5);
        panel.AddChild(row);
        var face = new ArtifactCardFace { CustomMinimumSize = new Vector2(72, 96), SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore };
        row.AddChild(face);
        draw(face);
        face.MouseFilter = MouseFilterEnum.Pass;
        face.TooltipText = $"{name}\n{effect}";
        var box = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(190, 0) };
        box.AddThemeConstantOverride("separation", 1);
        row.AddChild(box);
        var title = new Label { Text = $"{name} · Lv.{level} · P{ProgressionUi.Compact(prestigeRank)}", ClipText = true, MouseFilter = MouseFilterEnum.Pass };
        title.AddThemeFontSizeOverride("font_size", 14);
        title.TooltipText = $"{name} · Level {level} · Prestige {prestigeRank}\n{effect}";
        box.AddChild(title);
        var bonus = new Label { Text = bonusText, ClipText = true, MouseFilter = MouseFilterEnum.Pass };
        bonus.TooltipText = bonusText;
        bonus.AddThemeFontSizeOverride("font_size", 13);
        box.AddChild(bonus);
        var permanent = new Label { Text = permanentText, ClipText = true, MouseFilter = MouseFilterEnum.Pass };
        permanent.TooltipText = permanent.Text;
        permanent.AddThemeFontSizeOverride("font_size", 12);
        box.AddChild(permanent);
        box.AddChild(new ProgressBar { MaxValue = required == 0 ? 1 : required, Value = required == 0 ? 1 : experience, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 9) });
        var xp = new Label { Text = required == 0 ? "Max level" : $"{experience}/{required} XP · {required - experience} left" };
        xp.AddThemeFontSizeOverride("font_size", 12);
        box.AddChild(xp);
        var prestige = new Button { Name = "PrestigeCard", Text = "Prestige", Disabled = required != 0, CustomMinimumSize = new Vector2(0, 24) };
        prestige.AddThemeFontSizeOverride("font_size", 12);
        prestige.TooltipText = preview + (prestige.Disabled ? "\nRequires level 100." : "");
        prestige.Pressed += confirm;
        box.AddChild(prestige);
    }
}
