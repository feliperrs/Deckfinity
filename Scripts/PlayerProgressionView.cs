using System;
using Godot;

public partial class PlayerProgressionView : VBoxContainer
{
    public event Action Closed;
    public event Action ActiveSkillsRequested, PassiveSkillsRequested;
    private EquipmentInventory _profile;
    private bool _demoMode;
    private Label _identity, _xp, _bonus, _active, _passive, _status;
    private ProgressBar _bar;
    private Button _prestige, _demo, _testVictory, _testLevel;
    private ConfirmationDialog _confirmation;
    private PlayerProgress _selected;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(720, 0);
        Theme = ProgressionUi.Theme();
        AddThemeConstantOverride("separation", 12);
        var heading = new Label { Text = "Player Progression", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 32);
        heading.AddThemeFontOverride("font", UiTypography.Display);
        AddChild(heading);
        _identity = Line(24);
        _bar = new ProgressBar { CustomMinimumSize = new Vector2(0, 24), ShowPercentage = false };
        AddChild(_bar);
        _xp = Line(17);
        _bonus = Line(17);
        _active = Line(16);
        _passive = Line(16);
        if (ActiveSkillsRequested != null || PassiveSkillsRequested != null)
        {
            var skillActions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            AddChild(skillActions);
            var active = new Button { Text = "Active Skills", CustomMinimumSize = new Vector2(160, 34) };
            active.Pressed += () => ActiveSkillsRequested?.Invoke();
            skillActions.AddChild(active);
            var passive = new Button { Text = "Passive Skills", CustomMinimumSize = new Vector2(160, 34) };
            passive.Pressed += () => PassiveSkillsRequested?.Invoke();
            skillActions.AddChild(passive);
        }
        _status = Line(14);
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        actions.AddThemeConstantOverride("separation", 8);
        AddChild(actions);
        _prestige = new Button { Text = "Prestige", CustomMinimumSize = new Vector2(150, 40) };
        _prestige.Pressed += ConfirmPrestige;
        actions.AddChild(_prestige);
        if (OS.IsDebugBuild())
        {
            _demo = new Button { Text = "Demo (Test)", CustomMinimumSize = new Vector2(145, 40) };
            _demo.Pressed += () =>
            {
                _demoMode = !_demoMode;
                _demo.Text = _demoMode ? "Real Profile" : "Demo (Test)";
                _testVictory.Visible = _testLevel.Visible = _demoMode;
                LoadProfile();
            };
            actions.AddChild(_demo);
            _testVictory = new Button { Text = "Test Victory (+400 XP)", CustomMinimumSize = new Vector2(190, 40), Visible = false };
            _testVictory.Pressed += () => Change(profile => profile.TryAwardPlayerExperience(Guid.NewGuid(), 400), "Test victory XP awarded.");
            actions.AddChild(_testVictory);
            _testLevel = new Button { Text = "Test Level 100", CustomMinimumSize = new Vector2(145, 40), Visible = false };
            _testLevel.Pressed += () => Change(profile => profile.TryAwardPlayerExperience(Guid.NewGuid(), 58410), "Test player reached level 100.");
            actions.AddChild(_testLevel);
        }
        var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(105, 40) };
        back.Pressed += () => Closed?.Invoke();
        actions.AddChild(back);
        _confirmation = new ConfirmationDialog { Title = "Prestige Player", DialogAutowrap = true };
        _confirmation.Confirmed += () =>
        {
            var selected = _selected;
            Change(profile => profile.Player == selected && profile.TryPrestigePlayer(), "Player prestiged. All skill points retained.");
        };
        AddChild(_confirmation);
        LoadProfile();
        back.GrabFocus();
    }

    private Label Line(int fontSize)
    {
        var label = new Label { HorizontalAlignment = HorizontalAlignment.Center, ClipText = true, MouseFilter = MouseFilterEnum.Pass };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        AddChild(label);
        return label;
    }

    public static EquipmentInventory CreateDemoProfile()
    {
        var profile = new EquipmentInventory();
        profile.TryAwardPlayerExperience(Guid.NewGuid(), 58410);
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
            _status.Text = "Could not load player progression.";
        }
    }

    private void ConfirmPrestige()
    {
        if (_profile?.Player.Level != PlayerProgression.MaxLevel) return;
        _selected = _profile.Player;
        _confirmation.DialogText = PlayerProgression.PrestigePreview(_selected);
        _confirmation.PopupCentered(new Vector2I(680, 250));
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
            _status.Text = "Could not save player progression. Try again.";
        }
    }

    private void Refresh()
    {
        if (_profile == null)
        {
            _prestige.Disabled = true;
            if (_testVictory != null) _testVictory.Disabled = _testLevel.Disabled = true;
            return;
        }
        var player = _profile.Player;
        int required = PlayerProgression.RequiredExperience(player.Level);
        _identity.Text = $"Level {player.Level} · Prestige {ProgressionUi.Compact(player.Prestige)}";
        _bar.MaxValue = required == 0 ? 1 : required;
        _bar.Value = required == 0 ? 1 : player.Experience;
        _xp.Text = required == 0 ? "Max level · prestige available" : $"{player.Experience} / {required} XP · {required - player.Experience} to next";
        _bonus.Text = $"Score bonus {player.ScoreBonusDisplay}  ·  Permanent {player.PrestigeBonusDisplay}  ·  Next {player.NextPrestigeBonusDisplay}";
        _active.Text = $"Active skill points: {_profile.PlayerSkills.Available} available · {_profile.PlayerSkills.Spent} invested · {player.SkillPointsPerTree} from player levels";
        _passive.Text = $"Passive skill points: {_profile.PlayerPassives.Available} available · {_profile.PlayerPassives.Ranks.Spent} invested · {player.SkillPointsPerTree} from player levels";
        foreach (var line in new[] { _identity, _bonus, _active, _passive }) line.TooltipText = line.Text;
        _identity.TooltipText = $"Level {player.Level} · Prestige {player.Prestige}";
        _prestige.Disabled = required != 0;
        _prestige.TooltipText = PlayerProgression.PrestigePreview(player) + (_prestige.Disabled ? "\nRequires level 100." : "");
        if (_testVictory != null) _testVictory.Disabled = _testLevel.Disabled = required == 0;
        _status.Text = _demoMode ? "Isolated demo profile. Changes are discarded on exit." : "Earn one active and one passive skill point every ten player levels.";
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (!input.IsActionPressed("ui_cancel") || _confirmation.Visible) return;
        GetViewport().SetInputAsHandled();
        Closed?.Invoke();
    }
}
