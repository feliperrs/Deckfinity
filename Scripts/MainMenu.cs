using Godot;

public partial class MainMenu : CenterContainer
{
    private VBoxContainer _confirmation;
    private Label _message;
    private EquipmentInventoryView _equipmentView;
    private VBoxContainer _deckSelection;
    private DeckSkillsView _deckSkillsView;
    private CardProgressionView _cardProgressionView;
    private ArtifactProgressionView _artifactProgressionView;
    private ActiveSkillsView _activeSkillsView;
    private PassiveSkillsView _passiveSkillsView;
    private PlayerProgressionView _playerProgressionView;

    public override void _Ready()
    {
        _confirmation = GetNode<VBoxContainer>("Layout/Confirmation");
        _message = GetNode<Label>("Layout/Message");
        GetNode<Button>("Layout/PlayButton").Pressed += OnPlayPressed;
        GetNode<Button>("Layout/ContinueButton").Pressed += OpenGame;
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
        _deckSelection?.Hide();
        GetNode<Control>("Layout").Show();
        _confirmation.Hide();
        _message.Hide();
        var play = GetNode<Button>("Layout/PlayButton");
        var resume = GetNode<Button>("Layout/ContinueButton");
        play.Show();
        resume.Visible = RunSave.Exists;
        GetNode<Button>("Layout/CollectionButton").Show();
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
        if ((_confirmation.Visible || _deckSelection?.Visible == true) && input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            ShowMainMenu();
        }
    }

    private void OnPlayPressed()
    {
        if (_deckSelection == null)
        {
            _deckSelection = new VBoxContainer { CustomMinimumSize = new Vector2(680, 0) };
            _deckSelection.AddThemeConstantOverride("separation", 12);
            AddChild(_deckSelection);
        }
        foreach (Node child in _deckSelection.GetChildren())
        {
            _deckSelection.RemoveChild(child);
            child.QueueFree();
        }
        GetNode<Control>("Layout").Hide();
        _deckSelection.Show();
        var heading = new Label { Text = "Select Deck", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 32);
        _deckSelection.AddChild(heading);
        try
        {
            var profile = EquipmentStore.Load();
            var deck = profile.DeckAt(DeckKind.Standard);
            var title = new Label { Text = $"{deck.Name}  ·  Lv. {deck.Level}  ·  Prestige {deck.Prestige}", HorizontalAlignment = HorizontalAlignment.Center, ClipText = true };
            title.AddThemeFontSizeOverride("font_size", 24);
            title.TooltipText = title.Text;
            _deckSelection.AddChild(title);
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
            var skills = new Button { Text = "Skills", CustomMinimumSize = new Vector2(0, 44), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            skills.Pressed += () => OpenDeckSkills(false);
            actions.AddChild(skills);
            var prestige = new Button { Text = "Prestige", CustomMinimumSize = new Vector2(0, 44), SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = required != 0 };
            prestige.TooltipText = DeckProgression.PrestigePreview(deck) + (required != 0 ? "\nRequires level 100." : "");
            var prestigeDialog = new ConfirmationDialog { Title = "Prestige Deck", DialogText = DeckProgression.PrestigePreview(deck), DialogAutowrap = true };
            prestigeDialog.Confirmed += () => ConfirmDeckPrestige(deck);
            _deckSelection.AddChild(prestigeDialog);
            prestige.Pressed += () => prestigeDialog.PopupCentered(new Vector2I(620, 250));
            actions.AddChild(prestige);
            if (OS.IsDebugBuild())
            {
                var demo = new Button { Text = "Deck Skills Demo (Test)", CustomMinimumSize = new Vector2(0, 44) };
                demo.Pressed += () => OpenDeckSkills(true);
                _deckSelection.AddChild(demo);
            }
            var start = new Button { Text = "Play with Standard Deck", CustomMinimumSize = new Vector2(0, 44) };
            start.Pressed += ConfirmNewRun;
            _deckSelection.AddChild(start);
            start.GrabFocus();
        }
        catch (System.Exception error)
        {
            GD.PushError(error.Message);
            _deckSelection.AddChild(new Label { Text = "Could not load deck progress. Return and try again." });
        }
        var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(0, 44) };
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
            OpenGame();
            return;
        }

        _deckSelection.Hide();
        GetNode<Control>("Layout").Show();
        GetNode<Button>("Layout/PlayButton").Hide();
        GetNode<Button>("Layout/ContinueButton").Hide();
        GetNode<Button>("Layout/CollectionButton").Hide();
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
        _deckSelection.Hide();
        _deckSkillsView = new DeckSkillsView { Kind = DeckKind.Standard, Demo = demo };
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
        try
        {
            RunSave.Clear();
        }
        catch (System.Exception error)
        {
            GD.PushError(error.Message);
            _message.Text = "Could not delete the saved run. Try again or cancel.";
            return;
        }
        OpenGame();
    }

    private void OpenGame()
    {
        GetTree().ChangeSceneToFile("res://Scenes/Game.tscn");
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
