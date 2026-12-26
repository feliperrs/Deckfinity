using Godot;
using System.Linq;

public partial class MainMenu : CenterContainer
{
    private VBoxContainer _confirmation;
    private StatisticsView _statisticsView;
    private BestiaryView _bestiaryView;
    private Label _message;
    private ProgressionHub _progressionHub;
    private Control _deckSelection;
    private DeckSkillsView _deckSkillsView;
    private DeckKind _selectedDeckKind = DeckKind.Standard;
    private int _selectedDifficulty = 1;
    private CampaignMode _selectedMode = CampaignMode.Procedural;
    private string _selectedSeed = "";

    public override void _Ready()
    {
        _confirmation = GetNode<VBoxContainer>("Layout/Confirmation");
        _message = GetNode<Label>("Layout/Message");
        GetNode<Button>("Layout/PlayButton").Pressed += ShowModeSelection;
        GetNode<Button>("Layout/ContinueButton").Pressed += OpenGame;
        GetNode<Button>("Layout/StatisticsButton").Pressed += OpenStatistics;
        GetNode<Button>("Layout/BestiaryButton").Pressed += OpenBestiary;
        GetNode<Button>("Layout/CollectionButton").Pressed += () =>
            GetTree().ChangeSceneToFile("res://Scenes/ArtifactCollection.tscn");
        GetNode<Button>("Layout/PlayerProgressionButton").Pressed += OpenPlayerProgression;
        GetNode<Button>("Layout/EquipmentDemoButton").Pressed += () =>
            GetTree().ChangeSceneToFile("res://Scenes/EquipmentDemo.tscn");
        GetNode<Button>("Layout/QuitButton").Pressed += OnQuitPressed;
        _confirmation.GetNode<Button>("Cancel").Pressed += ShowDeckSelection;
        _confirmation.GetNode<Button>("NewRun").Pressed += StartNewRun;
        SetupFrontMenu();
        ShowMainMenu();
    }

    private void ShowMainMenu()
    {
        _deckSelection?.Hide();
        _modeSelection?.Hide();
        GetNode<Control>("Layout").Show();
        _confirmation.Hide();
        _message.Hide();
        var play = GetNode<Button>("Layout/PlayButton");
        var resume = GetNode<Button>("Layout/ContinueButton");
        play.Show();
        ShowResumeSummary(resume);
        GetNode<Button>("Layout/CollectionButton").Show();
        GetNode<Button>("Layout/StatisticsButton").Show();
        GetNode<Button>("Layout/BestiaryButton").Show();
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
        if (_deckSkillsView != null && input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            CloseDeckSkills();
            return;
        }
        if (input.IsActionPressed("ui_cancel"))
        {
            if (_confirmation.Visible)
                ShowDeckSelection();
            else if (_deckSelection?.Visible == true)
                ShowModeSelection();
            else if (_modeSelection?.Visible == true)
                ShowMainMenu();
            else
                return;
            GetViewport().SetInputAsHandled();
        }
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
        ShowDeckSelection();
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

        _deckSelection.Hide();
        GetNode<Control>("Layout").Show();
        GetNode<Button>("Layout/PlayButton").Hide();
        GetNode<Button>("Layout/ContinueButton").Hide();
        GetNode<Button>("Layout/CollectionButton").Hide();
        GetNode<Button>("Layout/StatisticsButton").Hide();
        GetNode<Button>("Layout/BestiaryButton").Hide();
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
        ShowDeckSelection();
    }

    private void StartNewRun()
    {
        System.Guid? seed = null;
        int generatorVersion = ProceduralCampaign.Version;
        if (_selectedMode != CampaignMode.Classic && !string.IsNullOrWhiteSpace(_selectedSeed))
        {
            if (!ProceduralCampaign.TryParseSeed(_selectedSeed, out var parsed, out generatorVersion))
            {
                if (!_deckSelection.Visible) ShowDeckSelection();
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
            if (_deckSelection.Visible)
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


    private void OpenProgression(ProgressionHub.Page page)
    {
        if (_progressionHub != null) return;
        GetNode<Control>("Layout").Hide();
        _progressionHub = new ProgressionHub { InitialPage = page };
        _progressionHub.Closed += () =>
        {
            _progressionHub.Hide();
            _progressionHub.QueueFree();
            _progressionHub = null;
            ShowMainMenu();
        };
        AddChild(_progressionHub);
    }

    private void OpenPlayerProgression() => OpenProgression(ProgressionHub.Page.Player);

    private void OnQuitPressed()
    {
        GetTree().Quit();
    }
}
