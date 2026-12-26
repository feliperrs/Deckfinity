using System;
using System.Linq;
using Godot;

public partial class ActiveSkillsView : VBoxContainer
{
    public event Action Closed;
    public event Action PassiveRequested;
    private EquipmentInventory _profile;
    private bool _demoMode;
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
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 8);
        AddChild(columns);
        foreach (var branch in Enum.GetValues<ActiveSkillBranch>())
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            column.AddThemeConstantOverride("separation", 1);
            columns.AddChild(column);
            var title = new Label { Text = branch.ToString(), HorizontalAlignment = HorizontalAlignment.Center };
            title.AddThemeFontSizeOverride("font_size", 18);
            column.AddChild(title);
            for (int rank = 1; rank <= 3; rank++)
            {
                if (rank > 1) ProgressionUi.Connect(column);
                var skill = ActiveSkillTree.SkillAt(branch, rank);
                var button = new Button { CustomMinimumSize = new Vector2(0, 66), ClipText = true };
                button.AddThemeFontSizeOverride("font_size", 13);
                button.Pressed += () => Change(profile => profile.PlayerSkills.TryLearn(skill), $"{ActiveSkillTree.Info(skill).Name} learned.");
                _skills[(int)skill] = button;
                column.AddChild(button);
            }
        }
        AddChild(new Label { Text = "EQUIPPED SKILLS · Once per battle", HorizontalAlignment = HorizontalAlignment.Center });
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 10);
        AddChild(row);
        for (int i = 0; i < _slots.Length; i++)
        {
            int slot = i;
            var option = new OptionButton { CustomMinimumSize = new Vector2(245, 38) };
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
            _status.Text = "Could not save active skills. Try again.";
        }
    }

    private void Refresh()
    {
        if (_profile == null)
        {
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
            int cost = ActiveSkillTree.Cost(skill);
            bool learned = tree.Learned.Contains(skill), available = tree.CanLearn(skill);
            var node = _skills[(int)skill];
            node.Text = $"{info.Name}\n{ProgressionUi.WrapWords(info.Effect, 26)}\n{(learned ? cost == 3 ? "Mastered" : "Learned" : available ? $"Learn · {cost} pt" : $"Locked · {cost} pt")}";
            node.TooltipText = info.Effect + (cost > 1 ? $"\nRequires {ActiveSkillTree.Info((ActiveSkill)((int)skill - 1)).Name}" : "");
            ProgressionUi.Skill(node, learned, available, learned && cost == 3);
        }
        for (int i = 0; i < _slots.Length; i++)
        {
            var option = _slots[i];
            option.Clear();
            option.AddItem($"Slot {i + 1} · Empty", 1000);
            int selected = 0;
            foreach (var skill in tree.Learned.OrderBy(skill => skill))
            {
                option.AddItem($"{i + 1} · {ActiveSkillTree.Info(skill).Name}", (int)skill);
                if (tree.Slots[i] == skill) selected = option.ItemCount - 1;
            }
            option.Select(selected);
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
