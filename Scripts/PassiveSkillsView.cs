using System;
using Godot;

public partial class PassiveSkillsView : VBoxContainer
{
    public event Action Closed;
    public event Action ActiveRequested;
    private EquipmentInventory _profile;
    private PlayerSkillPanel _details;
    private bool _demoMode;
    private PassiveSkillBranch _selectedBranch;
    private int _selectedRank = 1;
    private (PassiveSkillBranch Branch, int Rank, System.Numerics.BigInteger Before, System.Numerics.BigInteger After)? _receipt;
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
        _details = new PlayerSkillPanel(this, LearnSelected);
        foreach (var branch in Enum.GetValues<PassiveSkillBranch>())
        {
            var row = _details.AddBranch(branch.ToString());
            for (int rank = 1; rank <= PassiveSkillTree.MaxRank; rank++)
            {
                int selectedRank = rank;
                _nodes[(int)branch, rank - 1] = PlayerSkillPanel.AddNode(row, $"Passive{branch}Rank{rank}", () =>
                {
                    _selectedBranch = branch;
                    _selectedRank = selectedRank;
                    Refresh();
                });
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
            _receipt = null;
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

    private bool Change(Func<EquipmentInventory, bool> change, string success)
    {
        if (_profile == null) return false;
        try
        {
            bool changed = _demoMode ? change(_profile) : EquipmentStore.Update(change, out _profile);
            Refresh();
            if (!changed || success.Length > 0) _status.Text = changed ? success : "Requirements are no longer met.";
            return changed;
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not save passive skills. Try again.";
            return false;
        }
    }

    private static string PreviewBonus(PassiveSkillRanks ranks, PassiveSkillBranch branch, int rank)
    {
        var before = ranks.WithRank(branch, rank - 1);
        var after = ranks.WithRank(branch, rank);
        var regular = new BattleContext(0, 1, 1, null, 2);
        var discarded = regular with { HasDiscarded = true };
        string Compare(string title, Func<PassiveSkillRanks, decimal> metric, string unit = "", string condition = "")
        {
            return $"{title}\n+{metric(before):0.##}{unit} → +{metric(after):0.##}{unit}" +
                (condition.Length > 0 ? $"\n{condition}" : "");
        }

        return (branch, rank) switch
        {
            (PassiveSkillBranch.Power, 1) => Compare("Card Points", value => PassiveSkillTree.CardPoints(value, regular)),
            (PassiveSkillBranch.Power, 2) => Compare("Hand Bonus", value => PassiveSkillTree.HandBonus(value, regular)),
            (PassiveSkillBranch.Power, 3) => Compare("Multiplier", value => PassiveSkillTree.Multiplier(value, 1)),
            (PassiveSkillBranch.Power, _) => Compare("Damage bonus", value => PassiveSkillTree.DamageBonus(value, regular) * 100, "%"),
            (PassiveSkillBranch.Endurance, 2) => Compare("Discards", value => PassiveSkillTree.Discards(value)),
            (PassiveSkillBranch.Endurance, 3) => Compare("Hand size", value => PassiveSkillTree.HandSize(value)),
            (PassiveSkillBranch.Endurance, 4) => Compare("Plays", value => PassiveSkillTree.Plays(value)),
            (PassiveSkillBranch.Endurance, _) =>
                $"Enemy penalty resistance\n{PassiveSkillTree.Resistance(before) * 100:0.##}% → {PassiveSkillTree.Resistance(after) * 100:0.##}%",
            (PassiveSkillBranch.Mastery, 1) => Compare("Card Points", value => PassiveSkillTree.CardPoints(value, discarded), condition: "After a discard"),
            (PassiveSkillBranch.Mastery, 2) => Compare("Multiplier", value => PassiveSkillTree.Multiplier(value, 5), condition: "On exactly five-card plays"),
            (PassiveSkillBranch.Mastery, 3) => Compare("Hand Bonus", value => PassiveSkillTree.HandBonus(value, regular with { PreviousPlays = 0 }),
                condition: "On the first attack"),
            (PassiveSkillBranch.Mastery, 4) => Compare("Damage bonus", value => PassiveSkillTree.DamageBonus(value, discarded) * 100, "%", "After a discard"),
            (PassiveSkillBranch.Mastery, _) => Compare("Damage bonus", value => PassiveSkillTree.DamageBonus(value, regular with { PlaysRemaining = 1 }) * 100,
                "%", "On the last play, with no discard used"),
            (PassiveSkillBranch.Fortune, <= 3) => Compare(rank == 1 ? "Coins per victory" : rank == 2 ? "Coins per elite victory" : "Coins per boss victory",
                value => PassiveSkillTree.VictoryCoins(value, rank == 1 ? "Normal" : rank == 2 ? "Elite" : "Boss")),
            (PassiveSkillBranch.Fortune, 4) => Compare("Reroll discount in coins", value => PassiveSkillTree.RerollDiscount(value),
                condition: "Price cannot go below zero"),
            (PassiveSkillBranch.Fortune, _) => Compare("Victory coins", value => PassiveSkillTree.VictoryCoinBonus(value, 100), "%"),
            _ => Compare(rank switch { 1 => "Deck XP", 2 => "Card XP", 3 => "Artifact XP", 4 => "Equipment XP", _ => "Stone XP" },
                value => PassiveSkillTree.BonusExperience(value, rank, 100) - 100, "%")
        };
    }

    private void LearnSelected()
    {
        var branch = _selectedBranch;
        int rank = _selectedRank;
        var tree = _profile?.PlayerPassives;
        if (tree == null || tree.Ranks.Rank(branch) != rank - 1 || !tree.CanLearn(branch)) return;
        var before = tree.Available;
        if (Change(profile => profile.PlayerPassives.Ranks.Rank(branch) == rank - 1 &&
            profile.PlayerPassives.Available == before && profile.PlayerPassives.TryLearn(branch), ""))
        {
            _receipt = (branch, rank, before, _profile.PlayerPassives.Available);
            Refresh();
            _nodes[(int)branch, rank - 1].GrabFocus();
        }
    }

    private void Refresh()
    {
        if (_profile == null)
        {
            _details.Disable();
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
                button.Text = $"{PlayerSkillPanel.Rank(rank)}\n{(acquired ? "Learned" : available ? "Available" : "Locked")}";
                button.TooltipText = effect;
                PlayerSkillPanel.StyleNode(button, branch == _selectedBranch && rank == _selectedRank, acquired, available);
            }
        }
        var selectedBranch = _selectedBranch;
        int selectedRank = _selectedRank;
        int current = tree.Ranks.Rank(selectedBranch);
        bool learnedRank = current >= selectedRank;
        bool canLearn = selectedRank == current + 1 && tree.CanLearn(selectedBranch);
        string requirement = selectedRank == 1 ? "No earlier rank required." :
            $"Requires {selectedBranch} {PlayerSkillPanel.Rank(selectedRank - 1)} · " + (current >= selectedRank - 1 ? "Learned" : "Missing");
        if (!learnedRank && tree.Available < selectedRank)
            requirement += $"\nNeed {selectedRank - tree.Available} more points.";
        var receipt = _receipt is { } purchase && purchase.Branch == selectedBranch && purchase.Rank == selectedRank && learnedRank
            ? (purchase.Before, purchase.After) : ((System.Numerics.BigInteger, System.Numerics.BigInteger)?)null;
        _details.Show($"{selectedBranch} {PlayerSkillPanel.Rank(selectedRank)}",
            learnedRank ? (receipt.HasValue ? "Upgrade applied" : "Learned") : canLearn ? "Available" : "Locked",
            PreviewBonus(tree.Ranks, selectedBranch, selectedRank), requirement, selectedRank, tree.Available, canLearn, learnedRank, receipt);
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
