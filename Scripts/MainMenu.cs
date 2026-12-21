using Godot;
using System.Linq;

public partial class MainMenu : CenterContainer
{
    private VBoxContainer _confirmation;
    private StatisticsView _statisticsView;
    private BestiaryView _bestiaryView;
    private Label _message;
    private EquipmentInventoryView _equipmentView;
    private VBoxContainer _deckSelection;
    private ScrollContainer _deckScroll;
    private DeckSkillsView _deckSkillsView;
    private CardProgressionView _cardProgressionView;
    private ArtifactProgressionView _artifactProgressionView;
    private ActiveSkillsView _activeSkillsView;
    private PassiveSkillsView _passiveSkillsView;
    private PlayerProgressionView _playerProgressionView;
    private DeckKind _selectedDeckKind = DeckKind.Standard;
    private int _selectedDifficulty = 1;
    private CampaignMode _selectedMode = CampaignMode.Procedural;
    private string _selectedSeed = "";

    public override void _Ready()
    {
        _confirmation = GetNode<VBoxContainer>("Layout/Confirmation");
        _message = GetNode<Label>("Layout/Message");
        GetNode<Button>("Layout/PlayButton").Pressed += OnPlayPressed;
        GetNode<Button>("Layout/ContinueButton").Pressed += OpenGame;
        GetNode<Button>("Layout/StatisticsButton").Pressed += OpenStatistics;
        GetNode<Button>("Layout/BestiaryButton").Pressed += OpenBestiary;
        GetNode<Button>("Layout/CollectionButton").Pressed += () =>
            GetTree().ChangeSceneToFile("res://Scenes/ArtifactCollection.tscn");
        GetNode<Button>("Layout/EquipmentButton").Pressed += OpenEquipment;
        GetNode<Button>("Layout/CardProgressionButton").Pressed += OpenCardProgression;
        GetNode<Button>("Layout/ArtifactProgressionButton").Pressed += OpenArtifactProgression;
        GetNode<Button>("Layout/ActiveSkillsButton").Pressed += OpenActiveSkills;
        GetNode<Button>("Layout/PassiveSkillsButton").Pressed += OpenPassiveSkills;
        GetNode<Button>("Layout/PlayerProgressionButton").Pressed += OpenPlayerProgression;
        GetNode<Button>("Layout/EquipmentDemoButton").Pressed += () =>
            GetTree().ChangeSceneToFile("res://Scenes/EquipmentDemo.tscn");
        GetNode<Button>("Layout/QuitButton").Pressed += OnQuitPressed;
        _confirmation.GetNode<Button>("Cancel").Pressed += ShowMainMenu;
        _confirmation.GetNode<Button>("NewRun").Pressed += StartNewRun;
        ShowMainMenu();
    }

    private void ShowMainMenu()
    {
        _deckScroll?.Hide();
        GetNode<Control>("Layout").Show();
        _confirmation.Hide();
        _message.Hide();
        var play = GetNode<Button>("Layout/PlayButton");
        var resume = GetNode<Button>("Layout/ContinueButton");
        play.Show();
        resume.Visible = RunSave.Exists;
        GetNode<Button>("Layout/CollectionButton").Show();
        GetNode<Button>("Layout/StatisticsButton").Show();
        GetNode<Button>("Layout/BestiaryButton").Show();
        GetNode<Button>("Layout/EquipmentButton").Show();
        GetNode<Button>("Layout/CardProgressionButton").Show();
        GetNode<Button>("Layout/ArtifactProgressionButton").Show();
        GetNode<Button>("Layout/ActiveSkillsButton").Show();
        GetNode<Button>("Layout/PassiveSkillsButton").Show();
        GetNode<Button>("Layout/PlayerProgressionButton").Show();
        GetNode<Button>("Layout/EquipmentDemoButton").Visible = OS.IsDebugBuild();
        GetNode<Button>("Layout/QuitButton").Show();
        (resume.Visible ? resume : play).GrabFocus();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (_bestiaryView != null && input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            CloseBestiary();
            return;
        }
        if (_statisticsView != null && input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            CloseStatistics();
            return;
        }
        if (_artifactProgressionView != null && input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            CloseArtifactProgression();
            return;
        }
        if (_cardProgressionView != null && input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            CloseCardProgression();
            return;
        }
        if (_deckSkillsView != null && input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            CloseDeckSkills();
            return;
        }
        if ((_confirmation.Visible || _deckScroll?.Visible == true) && input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            ShowMainMenu();
        }
    }

    private void OnPlayPressed()
    {
        if (_deckSelection == null)
        {
            _deckSelection = new VBoxContainer { CustomMinimumSize = new Vector2(920, 0) };
            _deckSelection.AddThemeConstantOverride("separation", 4);
            _deckScroll = new ScrollContainer { CustomMinimumSize = new Vector2(940, 510),
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
            _deckSelection.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _deckScroll.AddChild(_deckSelection);
            AddChild(_deckScroll);
        }
        foreach (Node child in _deckSelection.GetChildren())
        {
            _deckSelection.RemoveChild(child);
            child.QueueFree();
        }
        GetNode<Control>("Layout").Hide();
        _deckScroll.Show();
        _deckScroll.ScrollVertical = 0;
        var heading = new Label { Text = "Select Campaign and Deck", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 32);
        _deckSelection.AddChild(heading);
        try
        {
            EquipmentStore.Update(profile => profile.RefreshDeckUnlocks(), out var profile);
            if (!profile.IsDifficultyUnlocked(_selectedDifficulty)) _selectedDifficulty = 1;
            var difficultyRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            _deckSelection.AddChild(difficultyRow);
            var difficultyPicker = new OptionButton { CustomMinimumSize = new Vector2(190, 30) };
            for (int tier = 1; tier <= CampaignDifficulty.MaxLevel; tier++)
            {
                bool unlocked = profile.IsDifficultyUnlocked(tier);
                difficultyPicker.AddItem($"Difficulty {CampaignDifficulty.Name(tier)}{(unlocked ? "" : " (Locked)")}", tier);
                difficultyPicker.SetItemDisabled(tier - 1, !unlocked);
                difficultyPicker.GetPopup().SetItemTooltip(tier - 1, tier == 1 ? "Initially available" :
                    $"Complete Difficulty {CampaignDifficulty.Name(tier - 1)} to unlock");
            }
            difficultyPicker.Select(_selectedDifficulty - 1);
            difficultyRow.AddChild(difficultyPicker);
            var difficultyInfo = new Label { Text =
                $"Enemy HP x{CampaignDifficulty.HealthMultiplier(_selectedDifficulty):0.##}  |  Coins +{CampaignDifficulty.CoinPercent(_selectedDifficulty)}%  |  XP +{CampaignDifficulty.ExperiencePercent(_selectedDifficulty)}%  |  Drop +{2 * (_selectedDifficulty - 1)} pp" };
            difficultyInfo.TooltipText = $"Victory XP multiplier: ×{CampaignDifficulty.ExperienceMultiplier(_selectedDifficulty):0.#########}. Applies to all six progression systems.";
            difficultyRow.AddChild(difficultyInfo);
            difficultyPicker.ItemSelected += index =>
            {
                _selectedDifficulty = difficultyPicker.GetItemId((int)index);
                OnPlayPressed();
            };
            var modeRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            _deckSelection.AddChild(modeRow);
            var modePicker = new OptionButton { CustomMinimumSize = new Vector2(190, 30) };
            modePicker.AddItem("Classic", (int)CampaignMode.Classic);
            modePicker.AddItem("Procedural", (int)CampaignMode.Procedural);
            bool endlessUnlocked = profile.IsEndlessUnlocked();
            modePicker.AddItem(endlessUnlocked ? "Endless" : "Endless (Locked)", (int)CampaignMode.Endless);
            modePicker.SetItemDisabled((int)CampaignMode.Endless, !endlessUnlocked);
            modePicker.GetPopup().SetItemTooltip((int)CampaignMode.Endless, endlessUnlocked
                ? "After World III, each additional world multiplies enemy HP by 1.25, victory XP by 1.10 and victory coins by 1.05."
                : "Complete a Classic or Procedural campaign to unlock.");
            if (_selectedMode == CampaignMode.Endless && !endlessUnlocked) _selectedMode = CampaignMode.Procedural;
            modePicker.Select((int)_selectedMode);
            modeRow.AddChild(modePicker);
            var seedInput = new LineEdit { PlaceholderText = "Seed (blank = expanded generator)", Text = _selectedSeed,
                CustomMinimumSize = new Vector2(345, 30), Editable = _selectedMode != CampaignMode.Classic };
            seedInput.TooltipText = "Blank starts generator V3 with 24 biomes and 36 events. V2:GUID, V1:GUID and previously shared bare GUIDs preserve earlier generation.";
            seedInput.TextChanged += value => _selectedSeed = value;
            modeRow.AddChild(seedInput);
            var randomSeed = new Button { Text = "Random Seed", Disabled = _selectedMode == CampaignMode.Classic };
            randomSeed.Pressed += () =>
            {
                _selectedSeed = ProceduralCampaign.FormatSeed(System.Guid.NewGuid(), ProceduralCampaign.Version);
                seedInput.Text = _selectedSeed;
            };
            modeRow.AddChild(randomSeed);
            var endlessRecord = profile.EndlessBest(_selectedDeckKind, _selectedDifficulty);
            var overall = profile.EndlessRecords.OrderByDescending(record => record.BattlesWon).FirstOrDefault();
            var recordRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            var recordLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
            recordLabel.Text = endlessRecord == null ? "Endless record: No victories yet" :
                $"Endless record: World {endlessRecord.WorldReached} | {endlessRecord.BattlesWon} battles | {endlessRecord.BossesDefeated} bosses";
            if (overall != null) recordLabel.Text += $"  |  Overall best: World {overall.WorldReached}";
            recordLabel.TooltipText = endlessRecord == null ? "Record for the selected deck and difficulty." : $"Seed: {ProceduralCampaign.FormatSeed(endlessRecord.Seed, endlessRecord.SeedVersion)}";
            recordRow.AddChild(recordLabel);
            var useRecordSeed = new Button { Text = "Use Best Seed", Disabled = endlessRecord == null };
            useRecordSeed.Pressed += () =>
            {
                if (endlessRecord == null) return;
                _selectedSeed = ProceduralCampaign.FormatSeed(endlessRecord.Seed, endlessRecord.SeedVersion);
                seedInput.Text = _selectedSeed;
            };
            recordRow.AddChild(useRecordSeed);
            recordRow.Visible = _selectedMode == CampaignMode.Endless;
            _deckSelection.AddChild(recordRow);
            modePicker.ItemSelected += index =>
            {
                _selectedMode = (CampaignMode)modePicker.GetItemId((int)index);
                seedInput.Editable = _selectedMode != CampaignMode.Classic;
                randomSeed.Disabled = _selectedMode == CampaignMode.Classic;
                recordRow.Visible = _selectedMode == CampaignMode.Endless;
            };
            var grid = new GridContainer { Columns = 4 };
            grid.AddThemeConstantOverride("h_separation", 6);
            grid.AddThemeConstantOverride("v_separation", 4);
            _deckSelection.AddChild(grid);
            foreach (var kind in DeckCatalog.Kinds)
            {
                var entry = profile.DeckAt(kind);
                var info = DeckCatalog.Info(kind);
                bool unlocked = profile.IsDeckUnlocked(kind);
                var button = new Button { Text = $"{info.Name}\n{(unlocked ? $"Lv.{entry.Level} · P{entry.Prestige}" : "Locked")}",
                    CustomMinimumSize = new Vector2(0, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true };
                button.AddThemeFontSizeOverride("font_size", 13);
                button.TooltipText = $"{info.CardCount} cards · {info.Ability}\n{info.Requirement}";
                button.Modulate = kind == _selectedDeckKind ? new Color("9be5bd") : unlocked ? Colors.White : new Color("abb5c3");
                button.Pressed += () => { _selectedDeckKind = kind; OnPlayPressed(); };
                grid.AddChild(button);
            }
            var deck = profile.DeckAt(_selectedDeckKind);
            var selected = DeckCatalog.Info(_selectedDeckKind);
            bool available = profile.IsDeckUnlocked(_selectedDeckKind);
            var title = new Label { Text = $"{deck.Name} · {selected.CardCount} cards · {(available ? "Unlocked" : "Locked")}", HorizontalAlignment = HorizontalAlignment.Center, ClipText = true };
            title.AddThemeFontSizeOverride("font_size", 22);
            title.TooltipText = title.Text;
            _deckSelection.AddChild(title);
            _deckSelection.AddChild(new Label { Text = selected.Ability + " · " + selected.Requirement, HorizontalAlignment = HorizontalAlignment.Center });
            string composition = _selectedDeckKind switch
            {
                DeckKind.Royal => "Two copies of J, Q, K, A and one 9, 10 per suit",
                DeckKind.Commoner => "2–10 and Aces · all four suits",
                DeckKind.TwinSuit => "Spades and Clubs · all ranks",
                _ => ""
            };
            if (composition.Length > 0) _deckSelection.AddChild(new Label { Text = composition, HorizontalAlignment = HorizontalAlignment.Center });
            var level = new Label { Text = $"Lv. {deck.Level} · Prestige {deck.Prestige}", HorizontalAlignment = HorizontalAlignment.Center, ClipText = true, MouseFilter = MouseFilterEnum.Pass };
            level.TooltipText = level.Text;
            _deckSelection.AddChild(level);
            int required = DeckProgression.RequiredExperience(deck.Level);
            _deckSelection.AddChild(new ProgressBar { MaxValue = required == 0 ? 1 : required, Value = required == 0 ? 1 : deck.Experience, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 20) });
            _deckSelection.AddChild(new Label { Text = required == 0 ? "Max level · prestige available" : $"{deck.Experience} / {required} XP", HorizontalAlignment = HorizontalAlignment.Center });
            var bonuses = new Label { Text = $"Score bonus {deck.ScoreBonusDisplay}  ·  Permanent {deck.PrestigeBonusDisplay}  ·  Next prestige {deck.NextPrestigeBonusDisplay}", HorizontalAlignment = HorizontalAlignment.Center, ClipText = true };
            bonuses.TooltipText = bonuses.Text;
            _deckSelection.AddChild(bonuses);
            var points = new Label { Text = $"Available points {deck.AvailableSkillPoints}  ·  Invested {deck.Skills.Spent}", HorizontalAlignment = HorizontalAlignment.Center, ClipText = true };
            points.TooltipText = points.Text;
            _deckSelection.AddChild(points);
            var actions = new HBoxContainer();
            _deckSelection.AddChild(actions);
            var skills = new Button { Text = "Skills", CustomMinimumSize = new Vector2(0, 36), SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = !available };
            skills.Pressed += () => OpenDeckSkills(false);
            actions.AddChild(skills);
            var prestige = new Button { Text = "Prestige", CustomMinimumSize = new Vector2(0, 36), SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = required != 0 || !available };
            prestige.TooltipText = DeckProgression.PrestigePreview(deck) + (required != 0 ? "\nRequires level 100." : "");
            var prestigeDialog = new ConfirmationDialog { Title = "Prestige Deck", DialogText = DeckProgression.PrestigePreview(deck), DialogAutowrap = true };
            prestigeDialog.Confirmed += () => ConfirmDeckPrestige(deck);
            _deckSelection.AddChild(prestigeDialog);
            prestige.Pressed += () => prestigeDialog.PopupCentered(new Vector2I(620, 250));
            actions.AddChild(prestige);
            if (OS.IsDebugBuild())
            {
                var demo = new Button { Text = "Deck Skills Demo (Test)", CustomMinimumSize = new Vector2(0, 36), SizeFlagsHorizontal = SizeFlags.ExpandFill };
                demo.Pressed += () => OpenDeckSkills(true);
                actions.AddChild(demo);
            }
            var start = new Button { Text = $"Play with {deck.Name}", Disabled = !available, CustomMinimumSize = new Vector2(0, 39) };
            start.Pressed += ConfirmNewRun;
            _deckSelection.AddChild(start);
            modePicker.GrabFocus();
        }
        catch (System.Exception error)
        {
            GD.PushError(error.Message);
            _deckSelection.AddChild(new Label { Text = "Could not load deck progress. Return and try again." });
        }
        var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(0, 36) };
        back.Pressed += ShowMainMenu;
        _deckSelection.AddChild(back);
    }

    private void ConfirmDeckPrestige(DeckProgress selected)
    {
        string message;
        try
        {
            bool changed = EquipmentStore.Update(profile => profile.DeckAt(selected.Kind) == selected &&
                profile.TryPrestigeDeck(selected.Kind), out _);
            message = changed ? "Deck prestiged. Skills and points retained." : "Deck progression changed. Try again.";
        }
        catch (System.Exception error)
        {
            GD.PushError(error.Message);
            message = "Could not save deck prestige. Try again.";
        }
        OnPlayPressed();
        var result = new AcceptDialog { Title = "Deck Prestige", DialogText = message };
        _deckSelection.AddChild(result);
        result.PopupCentered();
    }

    private void ConfirmNewRun()
    {
        if (!RunSave.Exists)
        {
            StartNewRun();
            return;
        }

        _deckScroll.Hide();
        GetNode<Control>("Layout").Show();
        GetNode<Button>("Layout/PlayButton").Hide();
        GetNode<Button>("Layout/ContinueButton").Hide();
        GetNode<Button>("Layout/CollectionButton").Hide();
        GetNode<Button>("Layout/StatisticsButton").Hide();
        GetNode<Button>("Layout/BestiaryButton").Hide();
        GetNode<Button>("Layout/EquipmentButton").Hide();
        GetNode<Button>("Layout/CardProgressionButton").Hide();
        GetNode<Button>("Layout/ArtifactProgressionButton").Hide();
        GetNode<Button>("Layout/ActiveSkillsButton").Hide();
        GetNode<Button>("Layout/PassiveSkillsButton").Hide();
        GetNode<Button>("Layout/PlayerProgressionButton").Hide();
        GetNode<Button>("Layout/EquipmentDemoButton").Hide();
        GetNode<Button>("Layout/QuitButton").Hide();
        _message.Text = "Start a new run? This will delete your saved run.";
        _message.Show();
        _confirmation.Show();
        _confirmation.GetNode<Button>("Cancel").GrabFocus();
    }

    private void OpenDeckSkills(bool demo)
    {
        _deckScroll.Hide();
        _deckSkillsView = new DeckSkillsView { Kind = _selectedDeckKind, Demo = demo };
        _deckSkillsView.Closed += CloseDeckSkills;
        AddChild(_deckSkillsView);
    }

    private void CloseDeckSkills()
    {
        if (_deckSkillsView == null) return;
        _deckSkillsView.Hide();
        _deckSkillsView.QueueFree();
        _deckSkillsView = null;
        OnPlayPressed();
    }

    private void StartNewRun()
    {
        System.Guid? seed = null;
        int generatorVersion = ProceduralCampaign.Version;
        if (_selectedMode != CampaignMode.Classic && !string.IsNullOrWhiteSpace(_selectedSeed))
        {
            if (!ProceduralCampaign.TryParseSeed(_selectedSeed, out var parsed, out generatorVersion))
            {
                if (!_deckScroll.Visible) OnPlayPressed();
                var dialog = new AcceptDialog { Title = "Invalid Seed", DialogText = "Enter a valid GUID or a versioned seed (v1:GUID, v2:GUID or v3:GUID), or leave the field blank." };
                _deckSelection.AddChild(dialog);
                dialog.PopupCentered();
                return;
            }
            seed = parsed;
        }
        try
        {
            var profile = EquipmentStore.Load();
            if (!profile.IsDeckUnlocked(_selectedDeckKind) || !profile.IsDifficultyUnlocked(_selectedDifficulty) ||
                (_selectedMode == CampaignMode.Endless && !profile.IsEndlessUnlocked()))
                throw new System.InvalidOperationException("The selected deck or difficulty is locked.");
            if (RunSave.Exists)
            {
                try
                {
                    var abandoned = RunSave.Load().Challenge;
                    abandoned.BeginStatistics(partial: true);
                    abandoned.RecoverBestiaryHistory();
                    EquipmentStore.Update(inventory =>
                    {
                        bool updated = inventory.Statistics.Update(abandoned.Statistics);
                        bool closed = inventory.Statistics.Abandon(abandoned.RunId);
                        return updated || closed;
                    }, out _);
                }
                catch (System.IO.InvalidDataException) { }
                catch (System.Text.Json.JsonException) { }
            }
            RunSave.Clear();
        }
        catch (System.Exception error)
        {
            GD.PushError(error.Message);
            _message.Text = "Could not start the selected deck and difficulty. Try again or cancel.";
            _message.Show();
            if (_deckScroll.Visible)
            {
                var dialog = new AcceptDialog { Title = "Cannot Start Run", DialogText = _message.Text };
                _deckSelection.AddChild(dialog);
                dialog.PopupCentered();
            }
            return;
        }
        Game.SelectNextDeck(_selectedDeckKind, _selectedDifficulty, _selectedMode, seed, generatorVersion);
        OpenGame();
    }

    private void OpenGame()
    {
        GetTree().ChangeSceneToFile("res://Scenes/Game.tscn");
    }

    private void OpenBestiary()
    {
        GetNode<Control>("Layout").Hide();
        _bestiaryView = new BestiaryView();
        _bestiaryView.Closed += CloseBestiary;
        AddChild(_bestiaryView);
    }

    private void CloseBestiary()
    {
        if (_bestiaryView == null) return;
        _bestiaryView.Hide();
        _bestiaryView.QueueFree();
        _bestiaryView = null;
        ShowMainMenu();
    }

    private void OpenStatistics()
    {
        GetNode<Control>("Layout").Hide();
        _statisticsView = new StatisticsView();
        _statisticsView.Closed += CloseStatistics;
        AddChild(_statisticsView);
    }

    private void CloseStatistics()
    {
        if (_statisticsView == null) return;
        _statisticsView.Hide();
        _statisticsView.QueueFree();
        _statisticsView = null;
        ShowMainMenu();
    }

    private void OpenEquipment()
    {
        if (_equipmentView != null) return;
        GetNode<Control>("Layout").Hide();
        _equipmentView = new EquipmentInventoryView { CustomMinimumSize = new Vector2(960, 540) };
        _equipmentView.Closed += () =>
        {
            _equipmentView.Hide();
            _equipmentView.QueueFree();
            _equipmentView = null;
            GetNode<Control>("Layout").Show();
            ShowMainMenu();
        };
        AddChild(_equipmentView);
    }

    private void OpenCardProgression()
    {
        if (_cardProgressionView != null) return;
        GetNode<Control>("Layout").Hide();
        _cardProgressionView = new CardProgressionView();
        _cardProgressionView.Closed += CloseCardProgression;
        AddChild(_cardProgressionView);
    }

    private void CloseCardProgression()
    {
        _cardProgressionView.Hide();
        _cardProgressionView.QueueFree();
        _cardProgressionView = null;
        ShowMainMenu();
    }

    private void OpenArtifactProgression()
    {
        if (_artifactProgressionView != null) return;
        GetNode<Control>("Layout").Hide();
        _artifactProgressionView = new ArtifactProgressionView();
        _artifactProgressionView.Closed += CloseArtifactProgression;
        AddChild(_artifactProgressionView);
    }

    private void CloseArtifactProgression()
    {
        _artifactProgressionView.Hide();
        _artifactProgressionView.QueueFree();
        _artifactProgressionView = null;
        ShowMainMenu();
    }

    private void OpenActiveSkills()
    {
        if (_activeSkillsView != null) return;
        GetNode<Control>("Layout").Hide();
        _activeSkillsView = new ActiveSkillsView();
        _activeSkillsView.Closed += () =>
        {
            _activeSkillsView.Hide();
            _activeSkillsView.QueueFree();
            _activeSkillsView = null;
            ShowMainMenu();
        };
        AddChild(_activeSkillsView);
    }

    private void OpenPassiveSkills()
    {
        if (_passiveSkillsView != null) return;
        GetNode<Control>("Layout").Hide();
        _passiveSkillsView = new PassiveSkillsView();
        _passiveSkillsView.Closed += () =>
        {
            _passiveSkillsView.Hide();
            _passiveSkillsView.QueueFree();
            _passiveSkillsView = null;
            ShowMainMenu();
        };
        AddChild(_passiveSkillsView);
    }

    private void OpenPlayerProgression()
    {
        if (_playerProgressionView != null) return;
        GetNode<Control>("Layout").Hide();
        _playerProgressionView = new PlayerProgressionView();
        _playerProgressionView.Closed += () =>
        {
            _playerProgressionView.Hide();
            _playerProgressionView.QueueFree();
            _playerProgressionView = null;
            ShowMainMenu();
        };
        AddChild(_playerProgressionView);
    }

    private void OnQuitPressed()
    {
        GetTree().Quit();
    }
}
