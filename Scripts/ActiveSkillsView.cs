using System;
using System.Linq;
using Godot;

public partial class ActiveSkillsView : VBoxContainer
{
    public event Action Closed;
    public event Action PassiveRequested;
    private EquipmentInventory _profile;
    private PlayerSkillPanel _details;
    private bool _demoMode;
    private ActiveSkill _selectedSkill;
    private (ActiveSkill Skill, System.Numerics.BigInteger Before, System.Numerics.BigInteger After)? _receipt;
    private Label _summary, _status;
    private Button _reset, _demo;
    private ConfirmationDialog _resetDialog;
    private readonly Button[] _skills = new Button[15];
    private readonly OptionButton[] _slots = new OptionButton[ActiveSkillTree.SlotCount];

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(920, 0);
        Theme = ProgressionUi.Theme();
        AddThemeConstantOverride("separation", 10);
        var heading = new Label { Text = "Active Skills", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 32);
        heading.AddThemeFontOverride("font", UiTypography.Display);
        AddChild(heading);
        _summary = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        AddChild(_summary);
        _details = new PlayerSkillPanel(this, LearnSelected);
        foreach (var branch in Enum.GetValues<ActiveSkillBranch>())
        {
            var branchRow = _details.AddBranch(branch.ToString());
            for (int rank = 1; rank <= 3; rank++)
            {
                var skill = ActiveSkillTree.SkillAt(branch, rank);
                _skills[(int)skill] = PlayerSkillPanel.AddNode(branchRow, $"Active{branch}Rank{rank}", () =>
                {
                    _selectedSkill = skill;
                    Refresh();
                });
            }
        }
        AddChild(new Label { Text = "EQUIPPED SKILLS · Once per battle", HorizontalAlignment = HorizontalAlignment.Center });
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 10);
        AddChild(row);
        for (int i = 0; i < _slots.Length; i++)
        {
            int slot = i;
            var option = new OptionButton { Name = $"ActiveSkillSlot{slot + 1}", CustomMinimumSize = new Vector2(245, 38) };
            _slots[i] = option;
            option.ItemSelected += index =>
            {
                int id = option.GetItemId((int)index);
                ActiveSkill? skill = id == 1000 ? null : (ActiveSkill)id;
                Change(profile => profile.PlayerSkills.TryEquip(slot, skill), "Active skill loadout updated.");
            };
            row.AddChild(option);
        }
        _status = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        AddChild(_status);
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(actions);
        _reset = new Button { Text = "Reset Skills · 5 Credits", CustomMinimumSize = new Vector2(220, 40) };
        _reset.Pressed += () => _resetDialog.PopupCentered();
        actions.AddChild(_reset);
        if (PassiveRequested != null)
        {
            var passive = new Button { Text = "Passive Skills", CustomMinimumSize = new Vector2(145, 40) };
            passive.Pressed += () => PassiveRequested.Invoke();
            actions.AddChild(passive);
        }
        if (OS.IsDebugBuild())
        {
            _demo = new Button { Text = "Demo (Test)", CustomMinimumSize = new Vector2(150, 40) };
            _demo.Pressed += () =>
            {
                _demoMode = !_demoMode;
                _demo.Text = _demoMode ? "Real Profile" : "Demo (Test)";
                LoadProfile();
            };
            actions.AddChild(_demo);
        }
        var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(130, 40) };
        back.Pressed += () => Closed?.Invoke();
        actions.AddChild(back);
        _resetDialog = new ConfirmationDialog { Title = "Reset Active Skills", DialogText = "Spend 5 Equipment Credits, unequip all skills and recover all invested points?" };
        _resetDialog.Confirmed += () => Change(profile => profile.TryResetActiveSkills(), "All invested points returned.");
        AddChild(_resetDialog);
        LoadProfile();
        back.GrabFocus();
    }

    public static EquipmentInventory CreateDemoProfile()
    {
        var profile = new EquipmentInventory();
        for (int i = 0; i < 30; i++) profile.PlayerSkills.TryAward(Guid.NewGuid());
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
            _status.Text = "Could not load active skills.";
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
            _status.Text = "Could not save active skills. Try again.";
            return false;
        }
    }

    private void LearnSelected()
    {
        var skill = _selectedSkill;
        var tree = _profile?.PlayerSkills;
        if (tree?.CanLearn(skill) != true) return;
        var before = tree.Available;
        if (Change(profile => profile.PlayerSkills.Available == before && profile.PlayerSkills.TryLearn(skill), ""))
        {
            _receipt = (skill, before, _profile.PlayerSkills.Available);
            Refresh();
            _skills[(int)skill].GrabFocus();
        }
    }

    private void Refresh()
    {
        if (_profile == null)
        {
            _details.Disable();
            foreach (var button in _skills) button.Disabled = true;
            foreach (var option in _slots) option.Disabled = true;
            _reset.Disabled = true;
            return;
        }
        var tree = _profile.PlayerSkills;
        _summary.Text = $"Points {tree.Available} available / {tree.Spent} invested · Boss points {tree.BossClaims.Count} · Player level points {tree.LevelPoints} · Credits {_profile.Credits}";
        _summary.ClipText = true;
        _summary.MouseFilter = MouseFilterEnum.Pass;
        _summary.TooltipText = _summary.Text;
        _status.Text = _demoMode ? "Isolated demo profile." : "Earn one point per boss victory. Loadout changes apply next battle.";
        foreach (var skill in Enum.GetValues<ActiveSkill>())
        {
            var info = ActiveSkillTree.Info(skill);
            bool learned = tree.Learned.Contains(skill), available = tree.CanLearn(skill);
            var node = _skills[(int)skill];
            node.Text = $"{info.Name}\n{(tree.Slots.Contains(skill) ? "Equipped" : learned ? "Learned" : available ? "Available" : "Locked")}";
            node.TooltipText = info.Effect;
            PlayerSkillPanel.StyleNode(node, skill == _selectedSkill, learned, available);
        }
        var selected = _selectedSkill;
        var selectedInfo = ActiveSkillTree.Info(selected);
        int selectedCost = ActiveSkillTree.Cost(selected);
        bool acquired = tree.Learned.Contains(selected);
        bool canLearn = tree.CanLearn(selected);
        int equippedSlot = Array.IndexOf(tree.Slots, (ActiveSkill?)selected);
        var branch = (ActiveSkillBranch)((int)selected / 3);
        string requirement = selectedCost == 1 ? "No earlier rank required." :
            $"Requires {branch} {PlayerSkillPanel.Rank(selectedCost - 1)} · " +
            (ActiveSkillTree.HasPrerequisite(tree.Learned, selected) ? "Learned" : "Missing");
        if (!acquired && tree.Available < selectedCost)
            requirement += $"\nNeed {selectedCost - tree.Available} more {(selectedCost - tree.Available == 1 ? "point" : "points")}.";
        var receipt = _receipt is { } purchase && purchase.Skill == selected && acquired
            ? (purchase.Before, purchase.After) : ((System.Numerics.BigInteger, System.Numerics.BigInteger)?)null;
        string state = equippedSlot >= 0 ? $"Equipped · Slot {equippedSlot + 1}" :
            acquired ? "Learned · Select a slot below" : canLearn ? "Available" : "Locked";
        _details.Show($"{branch} {PlayerSkillPanel.Rank(selectedCost)} · {selectedInfo.Name}", state,
            $"{selectedInfo.Effect}\nManual activation · Once per encounter" +
            (selected == ActiveSkill.DrawTwo ? "\nRequires at least 2 cards in the deck." : ""), requirement,
            selectedCost, tree.Available, canLearn, acquired, receipt);
        for (int i = 0; i < _slots.Length; i++)
        {
            var option = _slots[i];
            option.Clear();
            option.AddItem($"Slot {i + 1} · Empty", 1000);
            int selectedOption = 0;
            foreach (var skill in tree.Learned.OrderBy(skill => skill))
            {
                option.AddItem($"{i + 1} · {ActiveSkillTree.Info(skill).Name}", (int)skill);
                int from = Array.IndexOf(tree.Slots, (ActiveSkill?)skill);
                string replacement = tree.Slots[i] is ActiveSkill prior && prior != skill
                    ? $"Replaces {ActiveSkillTree.Info(prior).Name} in slot {i + 1}. " : "";
                string move = from >= 0 && from != i ? $"Moves from slot {from + 1}." : "";
                option.SetItemTooltip(option.ItemCount - 1, $"{replacement}{move}".Trim());
                if (tree.Slots[i] == skill) selectedOption = option.ItemCount - 1;
            }
            option.Select(selectedOption);
            option.Disabled = false;
            option.TooltipText = tree.Slots[i] is ActiveSkill equipped ? ActiveSkillTree.Info(equipped).Effect : "Select a learned skill.";
        }
        _reset.Disabled = tree.Spent == 0 || _profile.Credits < ActiveSkillTree.ResetPrice;
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (!input.IsActionPressed("ui_cancel") || _resetDialog.Visible) return;
        GetViewport().SetInputAsHandled();
        Closed?.Invoke();
    }
}
