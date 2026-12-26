using Godot;
using System.Linq;

public partial class MainMenu
{
    private void ShowDeckSelection()
    {
        _modeSelection?.Hide();
        _confirmation.Hide();
        GetNode<Control>("Layout").Hide();
        if (_deckSelection == null)
        {
            _deckSelection = new Control { Name = "DeckSelection", CustomMinimumSize = new Vector2(920, 500) };
            AddChild(_deckSelection);
        }
        foreach (Node child in _deckSelection.GetChildren())
        {
            _deckSelection.RemoveChild(child);
            child.QueueFree();
        }
        _deckSelection.Show();

        AddDeckPanel("111724", "6d5b50", 0, 0, 920, 500);
        DeckLabel(_deckSelection, "Choose Deck", 26, 15, 525, 44, 34, "f4d4a0")
            .AddThemeFontOverride("font", UiTypography.Display);
        DeckLabel(_deckSelection, $"{_selectedMode} Campaign", 28, 60, 520, 24, 16, "bbcce5");
        AddDeckPanel("171e2c", "48556e", 24, 94, 543, 347);
        AddDeckPanel("1b2434", "626481", 579, 94, 317, 347);
        var back = new Button { Text = "Back", Name = "BackToModes" };
        AddDeckButton(back, 24, 451, 120, 36);
        back.Pressed += ShowModeSelection;

        try
        {
            EquipmentStore.Update(profile => profile.RefreshDeckUnlocks(), out var profile);
            if (!profile.IsDifficultyUnlocked(_selectedDifficulty)) _selectedDifficulty = 1;
            var difficulty = AddDeckDifficulty(profile);
            var grid = new GridContainer { Name = "DeckGrid", Columns = 3 };
            grid.AddThemeConstantOverride("h_separation", 8);
            grid.AddThemeConstantOverride("v_separation", 8);
            PlaceFront(grid, 36, 106, 519, 232);
            _deckSelection.AddChild(grid);
            Button selectedButton = null;
            foreach (var kind in DeckCatalog.Kinds)
            {
                var entry = profile.DeckAt(kind);
                var info = DeckCatalog.Info(kind);
                bool unlocked = profile.IsDeckUnlocked(kind);
                bool selected = kind == _selectedDeckKind;
                var button = new Button
                {
                    Name = $"Deck{kind}",
                    Text = $"{info.Name}\n{(unlocked ? $"Lv. {entry.Level} · P{entry.Prestige}" : "Locked")}",
                    CustomMinimumSize = new Vector2(0, 52),
                    SizeFlagsHorizontal = SizeFlags.ExpandFill,
                    ClipText = true,
                    TooltipText = $"{info.CardCount} cards · {info.Ability}\n{info.Requirement}"
                };
                StyleFrontButton(button, selected);
                button.AddThemeFontSizeOverride("font_size", 14);
                if (!unlocked) button.AddThemeColorOverride("font_color", new Color("b0bacb"));
                button.Pressed += () => { _selectedDeckKind = kind; ShowDeckSelection(); };
                grid.AddChild(button);
                if (selected) selectedButton = button;
            }

            if (_selectedMode != CampaignMode.Classic) AddSeedControls(profile);

            bool ready = AddDeckDetails(profile);
            var start = new Button
            {
                Name = "StartCampaign",
                Text = $"Start {_selectedMode} · {DeckCatalog.Info(_selectedDeckKind).Name} · Difficulty {CampaignDifficulty.Name(_selectedDifficulty)}",
                Disabled = !ready,
                ClipText = true
            };
            AddDeckButton(start, 463, 451, 433, 36, primary: true);
            start.Pressed += ConfirmNewRun;
            (selectedButton ?? difficulty).GrabFocus(hideFocus: true);
        }
        catch (System.Exception error)
        {
            GD.PushError(error.Message);
            DeckLabel(_deckSelection, "Could not load deck progress. Return and try again.", 36, 116, 506, 60, 17, "ffc1a1");
            back.GrabFocus();
        }
    }

    private OptionButton AddDeckDifficulty(EquipmentInventory profile)
    {
        var picker = new OptionButton { Name = "DifficultyPicker", FitToLongestItem = false };
        for (int tier = 1; tier <= CampaignDifficulty.MaxLevel; tier++)
        {
            bool unlocked = profile.IsDifficultyUnlocked(tier);
            picker.AddItem($"Difficulty {CampaignDifficulty.Name(tier)}{(unlocked ? "" : " (Locked)")}", tier);
            picker.SetItemDisabled(tier - 1, !unlocked);
            picker.GetPopup().SetItemTooltip(tier - 1, tier == 1 ? "Initially available" :
                $"Complete Difficulty {CampaignDifficulty.Name(tier - 1)} to unlock");
        }
        picker.Select(_selectedDifficulty - 1);
        AddDeckButton(picker, 579, 42, 317, 34);
        int difficulty = _selectedDifficulty;
        var modifiers = DeckLabel(_deckSelection,
            $"HP ×{CampaignDifficulty.HealthMultiplier(difficulty):0.##}   ·   Coins +{CampaignDifficulty.CoinPercent(difficulty)}%   ·   XP +{CampaignDifficulty.ExperiencePercent(difficulty)}%   ·   Drop +{2 * (difficulty - 1)} pp",
            36, 349, 519, 28, 14, "bbcce5");
        modifiers.TooltipText = $"Victory XP multiplier: ×{CampaignDifficulty.ExperienceMultiplier(difficulty):0.#########} across all six progression systems.";
        picker.ItemSelected += index =>
        {
            _selectedDifficulty = picker.GetItemId((int)index);
            ShowDeckSelection();
            _deckSelection.GetNode<OptionButton>("DifficultyPicker").GrabFocus();
        };
        return picker;
    }

    private void AddSeedControls(EquipmentInventory profile)
    {
        bool endless = _selectedMode == CampaignMode.Endless;
        var seed = new LineEdit
        {
            Name = "CampaignSeed",
            PlaceholderText = "Seed (optional)",
            Text = _selectedSeed,
            TooltipText = "Blank starts generator V3. Versioned and previously shared seeds retain their original generation."
        };
        seed.TextChanged += text => _selectedSeed = text;
        PlaceFront(seed, 36, 385, endless ? 300 : 409, 28);
        _deckSelection.AddChild(seed);
        var random = new Button { Name = "RandomSeed", Text = "Random Seed" };
        AddDeckButton(random, endless ? 344 : 453, 385, 101, 28);
        random.Pressed += () => seed.Text = _selectedSeed = ProceduralCampaign.FormatSeed(System.Guid.NewGuid(), ProceduralCampaign.Version);
        if (!endless) return;

        var record = profile.EndlessBest(_selectedDeckKind, _selectedDifficulty);
        var overall = profile.EndlessRecords.OrderByDescending(entry => entry.BattlesWon).FirstOrDefault();
        string summary = record == null ? "No victories with this deck and difficulty" :
            $"World {record.WorldReached} · {record.BattlesWon} battles · {record.BossesDefeated} bosses";
        if (overall != null) summary += $" · Best world {overall.WorldReached}";
        var label = DeckLabel(_deckSelection, summary, 36, 414, 519, 21, 12, "bbcce5");
        if (record != null) label.TooltipText = ProceduralCampaign.FormatSeed(record.Seed, record.SeedVersion);
        var best = new Button { Name = "BestSeed", Text = "Use Best Seed", Disabled = record == null };
        AddDeckButton(best, 453, 385, 102, 28);
        if (record != null)
            best.Pressed += () => seed.Text = _selectedSeed = ProceduralCampaign.FormatSeed(record.Seed, record.SeedVersion);
    }

    private bool AddDeckDetails(EquipmentInventory profile)
    {
        var deck = profile.DeckAt(_selectedDeckKind);
        var info = DeckCatalog.Info(_selectedDeckKind);
        bool available = profile.IsDeckUnlocked(_selectedDeckKind);
        int required = DeckProgression.RequiredExperience(deck.Level);

        DeckLabel(_deckSelection, deck.Name, 594, 104, 287, 33, 24, "f4d4a0").ClipText = true;
        DeckLabel(_deckSelection, $"{info.CardCount} cards · {(available ? $"Lv. {deck.Level} · Prestige {deck.Prestige}" : "Locked")}", 595, 138, 285, 24, 15, "bbcce5").ClipText = true;
        var scroll = new ScrollContainer
        {
            Name = "DeckInformation",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        PlaceFront(scroll, 594, 170, 287, 213);
        var body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 5);
        scroll.AddChild(body);
        _deckSelection.AddChild(scroll);
        AddDeckDetailLine(body, info.Ability, "f4d4a0", 16);
        if (!available) AddDeckDetailLine(body, info.Requirement, "ffc1a1");

        string composition = _selectedDeckKind switch
        {
            DeckKind.Royal => "Two copies of J, Q, K, A and one 9, 10 per suit",
            DeckKind.Commoner => "2–10 and Aces · all four suits",
            DeckKind.TwinSuit => "Spades and Clubs · all ranks",
            _ => ""
        };
        if (composition.Length > 0) AddDeckDetailLine(body, composition, "bbcce5");
        AddDeckDetailLine(body, required == 0 ? "Max level · prestige available" : $"{deck.Experience} / {required} XP", "bbcce5");
        var bar = new ProgressBar { MaxValue = required == 0 ? 1 : required, Value = required == 0 ? 1 : deck.Experience,
            ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) };
        bar.AddThemeStyleboxOverride("background", FrontStyle("141c2b", "354562"));
        bar.AddThemeStyleboxOverride("fill", FrontStyle("75a792", "add5b9"));
        body.AddChild(bar);
        AddDeckDetailLine(body, $"Score bonus {deck.ScoreBonusDisplay} · Permanent {deck.PrestigeBonusDisplay}", "e5ebf7");
        AddDeckDetailLine(body, $"Next prestige {deck.NextPrestigeBonusDisplay}", "bbcce5");
        AddDeckDetailLine(body, $"Skill points {deck.AvailableSkillPoints} available · {deck.Skills.Spent} invested", "bbcce5");

        var skills = new Button { Text = "Skills", Disabled = !available };
        AddDeckButton(skills, 594, 395, 88, 33);
        skills.Pressed += () => OpenDeckSkills(false);
        var prestige = new Button { Text = "Prestige", Disabled = required != 0 || !available,
            TooltipText = DeckProgression.PrestigePreview(deck) + (required != 0 ? "\nRequires level 100." : "") };
        AddDeckButton(prestige, 689, 395, 88, 33);
        var dialog = new ConfirmationDialog { Title = "Prestige Deck", DialogText = DeckProgression.PrestigePreview(deck), DialogAutowrap = true };
        dialog.Confirmed += () => ConfirmDeckPrestige(deck);
        _deckSelection.AddChild(dialog);
        prestige.Pressed += () => dialog.PopupCentered(new Vector2I(620, 250));
        if (OS.IsDebugBuild())
        {
            var demo = new Button { Text = "Skill Demo", TooltipText = "Deck Skills Demo (Test)" };
            AddDeckButton(demo, 784, 395, 97, 33);
            demo.Pressed += () => OpenDeckSkills(true);
        }
        return available;
    }

    private void AddDeckPanel(string fill, string border, int x, int y, int width, int height)
    {
        var panel = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", FrontStyle(fill, border));
        PlaceFront(panel, x, y, width, height);
        _deckSelection.AddChild(panel);
    }

    private void AddDeckButton(Button button, int x, int y, int width, int height, bool primary = false)
    {
        StyleFrontButton(button, primary);
        button.AddThemeFontSizeOverride("font_size", height <= 30 ? 13 : 15);
        PlaceFront(button, x, y, width, height);
        _deckSelection.AddChild(button);
    }

    private static Label DeckLabel(Control parent, string text, int x, int y, int width, int height, int size, string color)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        PlaceFront(label, x, y, width, height);
        parent.AddChild(label);
        return label;
    }

    private static void AddDeckDetailLine(VBoxContainer parent, string text, string color, int size = 14)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        parent.AddChild(label);
    }
}
