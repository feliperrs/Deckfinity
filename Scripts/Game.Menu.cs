using Godot;
using System;
using System.Linq;

public partial class Game
{
    private VBoxContainer _layout;
    private VBoxContainer _menu;
    private Control _previousFocus;
    private bool _loadFailed;
    private bool _reducedEffects;
    private const string PreferencesPath = "user://battle-effects.cfg";
    private bool RunEnded => _state is ChallengeState.Victory or ChallengeState.GameOver;

    private void SetupMenu()
    {
        _layout = GetNode<VBoxContainer>("Layout");
        _menu = GetNode<VBoxContainer>("GameMenu");
        _menu.GetNode<Label>("Heading").AddThemeFontOverride("font", UiTypography.Display);
        _menu.GetNode<Button>("Resume").Pressed += ResumeRun;
        _menu.GetNode<Button>("Settings").Pressed += () => ShowMenuPage("Settings");
        _menu.GetNode<Button>("Save").Pressed += SaveAndExit;
        _menu.GetNode<Button>("Abandon").Pressed += () => ShowMenuPage("Confirm");
        _menu.GetNode<Button>("Cancel").Pressed += () => ShowMenuPage("Menu");
        _menu.GetNode<Button>("Confirm").Pressed += ReturnToMainMenu;
        _menu.GetNode<CheckButton>("Fullscreen").Toggled += enabled =>
            GetWindow().Mode = enabled ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
        var preferences = new ConfigFile();
        if (preferences.Load(PreferencesPath) == Error.Ok)
            _reducedEffects = preferences.GetValue("battle", "reduced_effects", false).AsBool();
        _menu.GetNode<CheckButton>("ReducedEffects").Toggled += enabled =>
        {
            preferences.SetValue("battle", "reduced_effects", enabled);
            if (preferences.Save(PreferencesPath) == Error.Ok)
                _reducedEffects = enabled;
            else
            {
                _menu.GetNode<CheckButton>("ReducedEffects").SetPressedNoSignal(_reducedEffects);
                _menu.GetNode<Label>("Message").Text = "Could not save battle effects settings.";
            }
        };
    }

    public override void _Input(InputEvent input)
    {
        if (_summaryHistory != null || _equipmentView != null || _activeSkillsView != null || _passiveSkillsView != null || _experienceDialog?.Visible == true || _eventHistoryDialog?.Visible == true) return;
        if (_rankChoice != null) return;
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            DismissOutsideShopCard();
        if (_animatingHand)
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (input is InputEventKey { Pressed: true, Echo: false } key && _state == ChallengeState.Playing &&
            CanManageInventory() && _sellDialog?.Visible != true && _sellConsumable?.Visible != true)
        {
            Button shortcut = key.Keycode switch
            {
                Key.F => _playHandButton, Key.D => _discardButton, Key.C => _clearSelection,
                Key.R => _sortRank, Key.S => _sortSuit, Key.H => _pokerHandsButton, _ => null
            };
            if (shortcut != null)
            {
                GetViewport().SetInputAsHandled();
                if (!shortcut.Disabled) shortcut.EmitSignal(Button.SignalName.Pressed);
                return;
            }
        }
        if (input is not InputEventKey { Keycode: Key.Escape, Pressed: true, Echo: false } || RunEnded)
            return;

        GetViewport().SetInputAsHandled();
        if (_selectedShopCard != null)
            ClearShopSelection();
        else if (_replacementPanel != null)
            CloseReplacement();
        else if (_pokerHands.Visible)
            ClosePokerHands();
        else if (_viewer.Visible)
            CloseDeckViewer();
        else if (!_menu.Visible)
            OpenMenu();
        else if (_menu.GetNode<Button>("Cancel").Visible)
            ShowMenuPage("Menu");
        else if (_loadFailed)
            GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
        else
            ResumeRun();
    }

    private void OpenMenu()
    {
        _previousFocus = GetViewport().GuiGetFocusOwner();
        _layout.Hide();
        _menu.Show();
        ShowMenuPage("Menu");
    }

    private void ShowMenuPage(string page)
    {
        bool main = page == "Menu";
        bool confirm = page == "Confirm";
        _menu.GetNode<Label>("Heading").Text = main ? "Game Menu" : confirm ? "Abandon Run?" : "Settings";
        _menu.GetNode<Label>("Message").Text = confirm ? "This run and its saved progress will be lost."
            : main && _loadFailed ? "Cannot load this run. Esc returns to the main menu." : "";
        _menu.GetNode<Button>("Resume").Visible = main && !_loadFailed;
        _menu.GetNode<Button>("Settings").Visible = main && !_loadFailed;
        _menu.GetNode<Button>("Save").Visible = main && !_loadFailed;
        _menu.GetNode<Button>("Abandon").Visible = main;
        _menu.GetNode<Button>("Confirm").Visible = confirm;
        var fullscreen = _menu.GetNode<CheckButton>("Fullscreen");
        fullscreen.Visible = page == "Settings";
        fullscreen.SetPressedNoSignal(GetWindow().Mode == Window.ModeEnum.Fullscreen);
        var reduced = _menu.GetNode<CheckButton>("ReducedEffects");
        reduced.Visible = page == "Settings";
        reduced.SetPressedNoSignal(_reducedEffects);
        var cancel = _menu.GetNode<Button>("Cancel");
        cancel.Visible = !main;
        cancel.Text = confirm ? "Cancel" : "Back";
        _menu.GetNode<Button>(main ? (_loadFailed ? "Abandon" : "Resume") : "Cancel").GrabFocus();
    }

    private void ResumeRun()
    {
        _menu.Hide();
        _layout.Show();
        if (IsInstanceValid(_previousFocus))
            _previousFocus.GrabFocus();
    }

    private void SaveAndExit()
    {
        try
        {
            if (!FlushStatistics(true)) throw new InvalidOperationException("Could not save statistics.");
            WriteCurrentRun();
            GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _menu.GetNode<Label>("Message").Text = "Save failed. Your run is still open.";
        }
    }

    private void WriteCurrentRun()
    {
        var selected = _selectedCards.Select(card => _hand.IndexOf(card)).ToArray();
        new RunSave(_challenge, _state, _damageDealt, _playsRemaining, _discardsRemaining,
            _deck.Cards.ToArray(), _hand.ToArray(), selected,
            _playedCards.ToArray(), _discardedCards.ToArray(), _battleHands.ToArray(),
            _recycledPlayed, _recycledDiscarded).Write();
    }

    private void RestoreRun()
    {
        try
        {
            var run = RunSave.Load();
            _challenge = run.Challenge;
            _challenge.BeginStatistics(partial: true);
            var profile = EquipmentStore.Load();
            if (profile.Statistics.Runs.TryGetValue(_challenge.RunId, out var recorded))
            {
                if (recorded.Result != RunResult.Active)
                {
                    RunSave.Clear();
                    GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
                    return;
                }
                if (recorded.Revision > _challenge.Statistics.Revision)
                    throw new InvalidOperationException("The saved run is older than its confirmed statistics checkpoint.");
            }
            StartStatisticsClock();
            _challenge.RecoverBestiaryHistory();
            _state = run.State;
            if (_state == ChallengeState.Playing) _challenge.RecordBattleStart();
            // Previous saves stored accumulated points in the same field.
            _damageDealt = run.Score;
            _playsRemaining = run.Plays;
            _discardsRemaining = Math.Min(run.Discards, BattleDiscardLimit + _challenge.BattleSpells.Discards + _challenge.ActiveSkills.AddedDiscards);
            _deck = new Deck(run.Deck);
            _hand = run.Hand.ToList();
            _playedCards.AddRange(run.Played ?? Array.Empty<Card>());
            _discardedCards.AddRange(run.Discarded ?? Array.Empty<Card>());
            _recycledPlayed = run.RecycledPlayed;
            _recycledDiscarded = run.RecycledDiscarded;
            _challenge.RestoreDiscardHistory(_recycledDiscarded + _discardedCards.Count);
            _battleHands.AddRange(run.BattleHands ?? Array.Empty<BattleHand>());
            _selectedCards.AddRange(run.Selected.Select(index => _hand[index]));
            if (_state == ChallengeState.Map)
                ShowMap();
            else if (_state == ChallengeState.Shopping)
                ShowShop();
            else
                ShowHand();
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _loadFailed = true;
            OpenMenu();
        }
    }

    private bool ClearSavedRun()
    {
        try
        {
            RunSave.Clear();
            return true;
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _menu.GetNode<Label>("Message").Text = "Could not remove the saved run.";
            return false;
        }
    }

    private void ReturnToMainMenu()
    {
        if (!_loadFailed && !FlushStatistics(true, abandon: !RunEnded)) return;
        if (ClearSavedRun())
            GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
    }
}
