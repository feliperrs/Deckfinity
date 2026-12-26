using System;
using Godot;

public partial class DeckSkillsView : VBoxContainer
{
    public DeckKind Kind { get; set; }
    public bool Demo { get; set; }
    public bool AllowDeckSelection { get; set; }
    public event Action Closed;

    private EquipmentInventory _profile;
    private Label _summary, _status, _bonuses;
    private Label _xp;
    private ProgressBar _xpBar;
    private OptionButton _deckSelector;
    private Button _reset, _prestige, _testExperience;
    private ConfirmationDialog _confirmation, _prestigeConfirmation;
    private DeckProgress _pendingPrestige;
    private readonly Button[,] _nodes = new Button[5, DeckSkillTree.MaxRank];

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(920, 0);
        Theme = ProgressionUi.Theme();
        AddThemeConstantOverride("separation", 8);
        var heading = new Label { Text = Demo ? "Deck Skills Demo (Test)" : "Deck Skills", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 28);
        heading.AddThemeFontOverride("font", UiTypography.Display);
        AddChild(heading);
        if (AllowDeckSelection)
        {
            _deckSelector = new OptionButton { CustomMinimumSize = new Vector2(270, 30), SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
            foreach (var kind in DeckCatalog.Kinds) _deckSelector.AddItem(DeckCatalog.Info(kind).Name, (int)kind);
            _deckSelector.Select((int)Kind);
            _deckSelector.ItemSelected += index => { Kind = (DeckKind)_deckSelector.GetItemId((int)index); if (_profile != null) Refresh(); };
            AddChild(_deckSelector);
        }
        _summary = new Label { HorizontalAlignment = HorizontalAlignment.Center, ClipText = true };
        AddChild(_summary);
        _bonuses = new Label { HorizontalAlignment = HorizontalAlignment.Center, ClipText = true };
        AddChild(_bonuses);
        _xp = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        AddChild(_xp);
        _xpBar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 12) };
        AddChild(_xpBar);

        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 8);
        AddChild(columns);
        foreach (var branch in Enum.GetValues<DeckSkillBranch>())
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            column.AddThemeConstantOverride("separation", 1);
            columns.AddChild(column);
            var title = new Label { Text = branch.ToString(), HorizontalAlignment = HorizontalAlignment.Center };
            title.AddThemeFontSizeOverride("font_size", 18);
            column.AddChild(title);
            for (int rank = 1; rank <= DeckSkillTree.MaxRank; rank++)
            {
                int selectedRank = rank;
                if (rank > 1) ProgressionUi.Connect(column);
                var button = new Button { CustomMinimumSize = new Vector2(0, 52), ClipText = true };
                button.AddThemeFontSizeOverride("font_size", 12);
                button.Pressed += () => Learn(branch, selectedRank);
                _nodes[(int)branch, rank - 1] = button;
                column.AddChild(button);
            }
        }

        _status = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        AddChild(_status);
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(actions);
        _reset = new Button { Text = "Reset Skills · 5 Credits", CustomMinimumSize = new Vector2(220, 40) };
        _reset.Pressed += () => _confirmation.PopupCentered();
        actions.AddChild(_reset);
        _prestige = new Button { Text = "Prestige", CustomMinimumSize = new Vector2(140, 40) };
        _prestige.Pressed += ConfirmPrestige;
        actions.AddChild(_prestige);
        if (Demo)
        {
            _testExperience = new Button { Text = "Test Level 100", CustomMinimumSize = new Vector2(180, 40) };
            _testExperience.Pressed += () => Change(profile => profile.TryAwardDeckExperience(Guid.NewGuid(), Kind, 58410), "Test deck reached level 100.");
            actions.AddChild(_testExperience);
        }
        var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(130, 40) };
        back.Pressed += () => Closed?.Invoke();
        actions.AddChild(back);
        _confirmation = new ConfirmationDialog { Title = "Reset Deck Skills", DialogText = "Spend 5 Equipment Credits and return all invested skill points?" };
        _confirmation.Confirmed += () => Change(profile => profile.TryResetDeckSkills(Kind), "All skill points returned.");
        AddChild(_confirmation);
        _prestigeConfirmation = new ConfirmationDialog { Title = "Prestige Deck", DialogAutowrap = true };
        _prestigeConfirmation.Confirmed += () => Change(profile => profile.DeckAt(Kind) == _pendingPrestige &&
            profile.TryPrestigeDeck(Kind), "Deck prestiged. Skills and points retained.");
        AddChild(_prestigeConfirmation);

        try
        {
            _profile = Demo ? CreateDemoProfile(Kind) : EquipmentStore.Load();
            Refresh();
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not load deck skills. Return and try again.";
            _reset.Disabled = true;
            _prestige.Disabled = true;
            if (_testExperience != null) _testExperience.Disabled = true;
            foreach (var button in _nodes) button.Disabled = true;
        }
        back.GrabFocus();
    }

    public static EquipmentInventory CreateDemoProfile() => CreateDemoProfile(DeckKind.Standard);

    public static EquipmentInventory CreateDemoProfile(DeckKind kind)
    {
        var profile = new EquipmentInventory();
        profile.UnlockedDecks.Add(kind);
        profile.TryAwardDeckExperience(Guid.NewGuid(), kind, 58410);
        for (int i = 0; i < 5; i++)
        {
            var stone = new EquipmentStone(Guid.NewGuid(), StoneKind.Quartz);
            profile.TryGrantStone(stone);
            profile.TrySellStone(stone.Id);
        }
        return profile;
    }

    private void Learn(DeckSkillBranch branch, int rank)
    {
        Change(profile => profile.DeckAt(Kind).Skills.Rank(branch) == rank - 1 &&
            profile.TryLearnDeckSkill(Kind, branch), $"{branch} {rank} learned.");
    }

    private void ConfirmPrestige()
    {
        _pendingPrestige = _profile.DeckAt(Kind);
        if (_pendingPrestige.Level != DeckProgression.MaxLevel) return;
        _prestigeConfirmation.DialogText = DeckProgression.PrestigePreview(_pendingPrestige);
        _prestigeConfirmation.PopupCentered(new Vector2I(620, 250));
    }

    private void Change(Func<EquipmentInventory, bool> change, string success)
    {
        try
        {
            bool changed = Demo ? change(_profile) : EquipmentStore.Update(change, out _profile);
            Refresh();
            _status.Text = changed ? success : "Requirements are no longer met.";
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not save deck progression. Try again.";
        }
    }

    private void Refresh()
    {
        var deck = _profile.DeckAt(Kind);
        bool unlocked = _profile.IsDeckUnlocked(Kind);
        if (_deckSelector != null)
            foreach (var kind in DeckCatalog.Kinds)
            {
                int index = _deckSelector.GetItemIndex((int)kind);
                _deckSelector.SetItemText(index, DeckCatalog.Info(kind).Name + (_profile.IsDeckUnlocked(kind) ? "" : " · Locked"));
                _deckSelector.SetItemTooltip(index, DeckCatalog.Info(kind).Requirement);
            }
        int required = DeckProgression.RequiredExperience(deck.Level);
        _xp.Text = required == 0 ? "Max level · Prestige available" : $"XP {deck.Experience}/{required} · {required - deck.Experience} to next";
        _xpBar.MaxValue = Math.Max(1, required);
        _xpBar.Value = required == 0 ? 1 : deck.Experience;
        _summary.Text = $"{deck.Name} · Lv. {deck.Level} · P{deck.Prestige} · Points: {deck.AvailableSkillPoints} available / {deck.Skills.Spent} invested · Credits: {_profile.Credits}";
        _summary.TooltipText = _summary.Text;
        _bonuses.Text = $"Score bonus {deck.ScoreBonusDisplay} · Permanent {deck.PrestigeBonusDisplay} · Next prestige {deck.NextPrestigeBonusDisplay}";
        _bonuses.TooltipText = _bonuses.Text;
        _status.Text = Demo ? "Isolated test profile. Changes are discarded on exit." : !unlocked ? $"Locked · {DeckCatalog.Info(Kind).Requirement}" : "Learned skills apply at the next encounter. Redistribute between runs.";
        foreach (var branch in Enum.GetValues<DeckSkillBranch>())
        {
            int learned = deck.Skills.Rank(branch);
            for (int rank = 1; rank <= DeckSkillTree.MaxRank; rank++)
            {
                var button = _nodes[(int)branch, rank - 1];
                bool acquired = rank <= learned;
                bool available = unlocked && rank == learned + 1 && DeckSkillTree.CanLearn(deck, branch);
                string effect = DeckSkillTree.Effect(branch, rank);
                string status = acquired ? rank == DeckSkillTree.MaxRank ? "Mastered" : "Learned" : available ? $"Learn · {rank} pt" : $"Locked · {rank} pt";
                string displayEffect = effect.Replace(" after discard", "\nafter discard");
                button.Text = $"{rank}. {displayEffect}\n{status}";
                button.TooltipText = $"{branch} {rank}: {effect}\n{status}" + (rank > 1 ? $"\nRequires {branch} {rank - 1}" : "");
                ProgressionUi.Skill(button, acquired, available, acquired && rank == DeckSkillTree.MaxRank);
            }
        }
        _reset.Disabled = !unlocked || deck.Skills.Spent == 0 || _profile.Credits < DeckSkillTree.ResetPrice;
        _prestige.Disabled = !unlocked || deck.Level != DeckProgression.MaxLevel;
        _prestige.TooltipText = DeckProgression.PrestigePreview(deck) + (_prestige.Disabled ? "\nRequires level 100." : "");
        if (_testExperience != null) _testExperience.Disabled = deck.Level == DeckProgression.MaxLevel;
    }
}
