using System;
using Godot;

public partial class PassiveSkillsView : VBoxContainer
{
    public event Action Closed;
    public event Action ActiveRequested;
    private EquipmentInventory _profile;
    private bool _demoMode;
    private Label _summary, _status;
    private Button _reset, _demo, _benefits;
    private ConfirmationDialog _resetDialog;
    private AcceptDialog _benefitsDialog;
    private readonly Button[,] _nodes = new Button[5, PassiveSkillTree.MaxRank];

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(920, 0);
        Theme = ProgressionUi.Theme();
        AddThemeConstantOverride("separation", 8);
        var heading = new Label { Text = "Passive Skills", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 30);
        heading.AddThemeFontOverride("font", UiTypography.Display);
        AddChild(heading);
        _summary = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        AddChild(_summary);
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 8);
        AddChild(columns);
        foreach (var branch in Enum.GetValues<PassiveSkillBranch>())
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            column.AddThemeConstantOverride("separation", 1);
            columns.AddChild(column);
            var title = new Label { Text = branch.ToString(), HorizontalAlignment = HorizontalAlignment.Center };
            title.AddThemeFontSizeOverride("font_size", 18);
            column.AddChild(title);
            for (int rank = 1; rank <= PassiveSkillTree.MaxRank; rank++)
            {
                if (rank > 1) ProgressionUi.Connect(column);
                int selectedRank = rank;
                var button = new Button { CustomMinimumSize = new Vector2(0, 48), ClipText = true };
                button.AddThemeFontSizeOverride("font_size", 12);
                button.Pressed += () => Change(profile => profile.PlayerPassives.Ranks.Rank(branch) == selectedRank - 1 &&
                    profile.PlayerPassives.TryLearn(branch), $"{branch} {selectedRank} learned.");
                column.AddChild(button);
                _nodes[(int)branch, rank - 1] = button;
            }
        }
        _status = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        AddChild(_status);
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(actions);
        _reset = new Button { Text = "Reset · 5 Credits", CustomMinimumSize = new Vector2(170, 40) };
        _reset.Pressed += () => _resetDialog.PopupCentered();
        actions.AddChild(_reset);
        _benefits = new Button { Text = "View Bonuses", CustomMinimumSize = new Vector2(145, 40) };
        _benefits.Pressed += ShowBenefits;
        actions.AddChild(_benefits);
        if (ActiveRequested != null)
        {
            var active = new Button { Text = "Active Skills", CustomMinimumSize = new Vector2(135, 40) };
            active.Pressed += () => ActiveRequested.Invoke();
            actions.AddChild(active);
        }
        if (OS.IsDebugBuild())
        {
            _demo = new Button { Text = "Demo (Test)", CustomMinimumSize = new Vector2(135, 40) };
            _demo.Pressed += () =>
            {
                _demoMode = !_demoMode;
                _demo.Text = _demoMode ? "Real Profile" : "Demo (Test)";
                LoadProfile();
            };
            actions.AddChild(_demo);
        }
        var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(105, 40) };
        back.Pressed += () => Closed?.Invoke();
        actions.AddChild(back);
        _resetDialog = new ConfirmationDialog { Title = "Reset Passive Skills", DialogText = "Spend 5 Equipment Credits and return all invested passive points?" };
        _resetDialog.Confirmed += () => Change(profile => profile.TryResetPassiveSkills(), "All passive skill points returned.");
        AddChild(_resetDialog);
        _benefitsDialog = new AcceptDialog { Title = "Passive Skill Bonuses", DialogAutowrap = true };
        AddChild(_benefitsDialog);
        LoadProfile();
        back.GrabFocus();
    }

    public static EquipmentInventory CreateDemoProfile()
    {
        var profile = new EquipmentInventory();
        for (int i = 0; i < 75; i++) profile.PlayerPassives.TryAward(Guid.NewGuid());
        for (int i = 0; i < 5; i++)
        {
            var stone = new EquipmentStone(Guid.NewGuid(), StoneKind.Quartz);
            profile.TryGrantStone(stone);
            profile.TrySellStone(stone.Id);
        }
        return profile;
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
            _status.Text = "Could not load passive skills.";
        }
    }

    private void Change(Func<EquipmentInventory, bool> change, string success)
    {
        if (_profile == null) return;
        try
        {
            bool changed = _demoMode ? change(_profile) : EquipmentStore.Update(change, out _profile);
            Refresh();
            _status.Text = changed ? success : "Requirements are no longer met.";
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not save passive skills. Try again.";
        }
    }

    private void Refresh()
    {
        if (_profile == null)
        {
            foreach (var button in _nodes) button.Disabled = true;
            _reset.Disabled = _benefits.Disabled = true;
            return;
        }
        var tree = _profile.PlayerPassives;
        _summary.Text = $"Points {tree.Available} available / {tree.Ranks.Spent} invested · Encounter points {tree.EncounterClaims.Count} · Player level points {tree.LevelPoints} · Credits {_profile.Credits}";
        _summary.ClipText = true;
        _summary.MouseFilter = MouseFilterEnum.Pass;
        _summary.TooltipText = _summary.Text;
        _status.Text = _demoMode ? "Isolated demo profile." : "Earn one point per elite or boss victory. Learned skills are always active.";
        foreach (var branch in Enum.GetValues<PassiveSkillBranch>())
        {
            int learned = tree.Ranks.Rank(branch);
            for (int rank = 1; rank <= PassiveSkillTree.MaxRank; rank++)
            {
                var button = _nodes[(int)branch, rank - 1];
                bool acquired = rank <= learned, available = rank == learned + 1 && tree.CanLearn(branch);
                string effect = PassiveSkillTree.Effect(branch, rank);
                string display = effect.Replace(" after discard", "\nafter discard").Replace(" with five cards", "\nwith five cards")
                    .Replace(" on first attack", "\non first attack").Replace(" on last play", "\non last play");
                button.Text = $"{rank}. {display}\n{(acquired ? rank == PassiveSkillTree.MaxRank ? "Mastered" : "Learned" : available ? $"Learn · {rank} pt" : $"Locked · {rank} pt")}";
                button.TooltipText = effect + (rank > 1 ? $"\nRequires {branch} {rank - 1}" : "");
                ProgressionUi.Skill(button, acquired, available, acquired && rank == PassiveSkillTree.MaxRank);
            }
        }
        _reset.Disabled = tree.Ranks.Spent == 0 || _profile.Credits < PassiveSkillTree.ResetPrice;
        _benefits.Disabled = false;
    }

    private void ShowBenefits()
    {
        var ranks = _profile.PlayerPassives.Ranks;
        var regular = new BattleContext(0, 1, 1, null, 2, false);
        var discarded = new BattleContext(0, 1, 1, null, 2, true);
        var first = new BattleContext(0, 1, 0, null, 2, false);
        var last = new BattleContext(0, 1, 1, null, 1, true);
        _benefitsDialog.DialogText = $"Card Points: +{PassiveSkillTree.CardPoints(ranks, regular)} (+{PassiveSkillTree.CardPoints(ranks, discarded)} after discard)\n" +
            $"Hand Bonus: +{PassiveSkillTree.HandBonus(ranks, regular)} (+{PassiveSkillTree.HandBonus(ranks, first)} on first attack)\n" +
            $"Mult: +{PassiveSkillTree.Multiplier(ranks, 1):0.00} (+{PassiveSkillTree.Multiplier(ranks, 5):0.00} with five cards)\n" +
            $"Damage: +{PassiveSkillTree.DamageBonus(ranks, regular):P0} (+{PassiveSkillTree.DamageBonus(ranks, last):P0} on last play after discard)\n" +
            $"Resistance: +{PassiveSkillTree.Resistance(ranks):P0} · Plays +{PassiveSkillTree.Plays(ranks)} · Discards +{PassiveSkillTree.Discards(ranks)} · Hand size +{PassiveSkillTree.HandSize(ranks)}\n" +
            $"Victory coins: Normal +{PassiveSkillTree.VictoryCoins(ranks, "Normal")} · Elite +{PassiveSkillTree.VictoryCoins(ranks, "Elite")} · Boss +{PassiveSkillTree.VictoryCoins(ranks, "Boss")} · +{PassiveSkillTree.VictoryCoinBonus(ranks, 100)}% reward\n" +
            $"Reroll discount: {PassiveSkillTree.RerollDiscount(ranks)} coin\n" +
            $"XP: Deck +{PassiveSkillTree.BonusExperience(ranks, 1, 100) - 100}% · Cards +{PassiveSkillTree.BonusExperience(ranks, 2, 100) - 100}% · Artifacts +{PassiveSkillTree.BonusExperience(ranks, 3, 100) - 100}%\n" +
            $"Equipment +{PassiveSkillTree.BonusExperience(ranks, 4, 100) - 100}% · Stones +{PassiveSkillTree.BonusExperience(ranks, 5, 100) - 100}%";
        _benefitsDialog.PopupCentered(new Vector2I(760, 340));
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (!input.IsActionPressed("ui_cancel") || _resetDialog.Visible || _benefitsDialog.Visible) return;
        GetViewport().SetInputAsHandled();
        Closed?.Invoke();
    }
}
