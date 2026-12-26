using System;
using Godot;

public partial class PlayerProgressionView : VBoxContainer
{
    public event Action Closed;
    public event Action ActiveSkillsRequested, PassiveSkillsRequested;
    private EquipmentInventory _profile;
    private bool _demoMode;
    private Label _identity, _xp, _bonus, _active, _passive, _skillSources, _status;
    private Label _comparisonTitle, _beforeCaption, _projection, _comparisonNote;
    private ProgressBar _bar;
    private Button _prestige, _demo, _testVictory, _testLevel;
    private ConfirmationDialog _confirmation;
    private PlayerProgress _selected;
    private PlayerProgress _prestigeFrom, _prestigeTo;
    private readonly Label[] _before = new Label[5];
    private readonly Label[] _after = new Label[5];

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(920, 0);
        Theme = ProgressionUi.Theme();
        AddThemeConstantOverride("separation", 9);
        var heading = new Label { Text = "Player Progression", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 32);
        heading.AddThemeFontOverride("font", UiTypography.Display);
        AddChild(heading);
        var content = new HBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        AddChild(content);
        var overview = AddPanel(content, 391);
        AddLine(overview, "CurrentProgression", "Current progression", 16, "ffda85");
        _identity = AddLine(overview, "PlayerIdentity", "", 23, "e2edff");
        _xp = AddLine(overview, "PlayerExperience", "", 15, "bccddd");
        _bar = new ProgressBar { CustomMinimumSize = new Vector2(0, 13), ShowPercentage = false };
        overview.AddChild(_bar);
        _bonus = AddLine(overview, "PlayerBonuses", "", 15, "e2edff");
        overview.AddChild(new HSeparator());
        AddLine(overview, "SkillPointHeading", "Skill points", 16, "ffda85");
        _active = AddLine(overview, "PlayerActivePoints", "", 14, "e2edff");
        _passive = AddLine(overview, "PlayerPassivePoints", "", 14, "e2edff");
        _skillSources = AddLine(overview, "SkillPointSources", "", 13, "aebbc9");

        var prestige = AddPanel(content, 519);
        _comparisonTitle = AddLine(prestige, "PrestigeComparisonTitle", "Prestige preview", 21, "ffda85");
        _comparisonTitle.AddThemeFontOverride("font", UiTypography.Display);
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 6);
        prestige.AddChild(grid);
        AddLine(grid, "PrestigeMetric", "", 13, "aebbc9");
        _beforeCaption = AddLine(grid, "PrestigeBeforeCaption", "BEFORE", 12, "aebbc9");
        AddLine(grid, "PrestigeAfterCaption", "AFTER", 12, "ffda85");
        string[] metrics = { "Level", "Prestige", "XP", "Total score bonus", "Permanent bonus" };
        for (int index = 0; index < metrics.Length; index++)
        {
            AddLine(grid, $"PrestigeMetric{index}", metrics[index], 14, "c4d2e1").SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _before[index] = AddLine(grid, $"PrestigeBefore{index}", "", 14, "e2edff");
            _after[index] = AddLine(grid, $"PrestigeAfter{index}", "", 14, "f4d89f");
            foreach (var cell in new[] { _before[index], _after[index] })
            {
                cell.ClipText = true;
                cell.CustomMinimumSize = new Vector2(106, 0);
                cell.MouseFilter = MouseFilterEnum.Pass;
            }
        }
        prestige.AddChild(new HSeparator());
        _projection = AddLine(prestige, "PrestigeProjection", "", 15, "c1d6e6");
        _comparisonNote = AddLine(prestige, "PrestigeNote", "", 13, "aebbc9");
        foreach (var label in new[] { _identity, _bonus, _active, _passive, _skillSources, _projection })
        {
            label.ClipText = true;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            label.MouseFilter = MouseFilterEnum.Pass;
        }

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
        _status = AddLine(this, "ProgressionStatus", "", 14, "e2edff");
        _status.HorizontalAlignment = HorizontalAlignment.Center;
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        actions.AddThemeConstantOverride("separation", 8);
        AddChild(actions);
        _prestige = new Button { Name = "ConfirmPrestigePreview", Text = "Prestige", CustomMinimumSize = new Vector2(150, 40) };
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
            if (Change(profile => profile.Player == selected && profile.TryPrestigePlayer(), "Prestige applied. Skill points retained."))
            {
                _prestigeFrom = selected;
                _prestigeTo = _profile.Player;
                RenderPrestige(_profile.Player);
            }
        };
        AddChild(_confirmation);
        LoadProfile();
        back.GrabFocus();
    }

    private static VBoxContainer AddPanel(Control parent, int width)
    {
        var frame = new PanelContainer { CustomMinimumSize = new Vector2(width, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var style = ProgressionUi.Panel("192638", "46596a");
        style.ContentMarginLeft = style.ContentMarginRight = 14;
        style.ContentMarginTop = style.ContentMarginBottom = 12;
        frame.AddThemeStyleboxOverride("panel", style);
        parent.AddChild(frame);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        frame.AddChild(column);
        return column;
    }

    private static Label AddLine(Control parent, string name, string value, int fontSize, string color)
    {
        var label = new Label { Name = name, Text = value, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", new Color(color));
        parent.AddChild(label);
        return label;
    }

    private void RenderPrestige(PlayerProgress player)
    {
        bool ready = player.Level == PlayerProgression.MaxLevel;
        bool applied = !ready && _prestigeTo?.Prestige == player.Prestige;
        var before = applied ? _prestigeFrom : player with { Level = PlayerProgression.MaxLevel, Experience = 0 };
        var after = applied ? _prestigeTo : PlayerProgression.Prestige(before);
        _comparisonTitle.Text = applied ? "Prestige Applied" : "Prestige Preview";
        _beforeCaption.Text = applied || ready ? "BEFORE" : "AT LEVEL 100";

        string[] Values(PlayerProgress value) => new[] { value.Level.ToString(), ProgressionUi.Compact(value.Prestige),
            $"{value.Experience:N0} XP", value.ScoreBonusDisplay, value.PrestigeBonusDisplay };
        var previous = Values(before);
        var next = Values(after);
        for (int index = 0; index < _before.Length; index++)
        {
            _before[index].Text = previous[index];
            _after[index].Text = next[index];
            _before[index].TooltipText = previous[index];
            _after[index].TooltipText = next[index];
        }
        _projection.Text = $"At level 100 · {(after with { Level = PlayerProgression.MaxLevel }).ScoreBonusDisplay} total score bonus";
        _projection.TooltipText = _projection.Text;
        _comparisonNote.Text = applied ? "Skill points were retained." : ready ? "Skill points carry over." : "Reach level 100 to prestige.";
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
            _prestigeFrom = _prestigeTo = null;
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
        var next = PlayerProgression.Prestige(_selected);
        _confirmation.DialogText = $"Prestige {_selected.Prestige} → {next.Prestige}\n" +
            $"Level {_selected.Level} → {next.Level} · XP resets to {next.Experience}\n" +
            $"Total score bonus {_selected.ScoreBonusDisplay} → {next.ScoreBonusDisplay}\n" +
            $"Permanent bonus {_selected.PrestigeBonusDisplay} → {next.PrestigeBonusDisplay}\n\n" +
            "Skill points and learned skills carry over.";
        _confirmation.PopupCentered(new Vector2I(680, 250));
    }

    private bool Change(Func<EquipmentInventory, bool> change, string success)
    {
        if (_profile == null) return false;
        try
        {
            bool changed = _demoMode ? change(_profile) : EquipmentStore.Update(change, out _profile);
            Refresh();
            _status.Text = changed ? success : "Requirements are no longer met.";
            return changed;
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not save player progression. Try again.";
            return false;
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
        _bar.Visible = required > 0;
        _xp.Text = required == 0 ? "Max level · Prestige available" : $"{player.Experience:N0} / {required:N0} XP · {required - player.Experience:N0} to next";
        _bonus.Text = $"Score bonus {player.ScoreBonusDisplay}  ·  Permanent {player.PrestigeBonusDisplay}";
        var active = _profile.PlayerSkills;
        var passive = _profile.PlayerPassives;
        _active.Text = $"Active: {ProgressionUi.Compact(active.Available)} available · {active.Spent} invested";
        _passive.Text = $"Passive: {ProgressionUi.Compact(passive.Available)} available · {passive.Ranks.Spent} invested";
        _active.TooltipText = $"{active.Available} available · {active.Spent} invested · {active.BossClaims.Count} from bosses";
        _passive.TooltipText = $"{passive.Available} available · {passive.Ranks.Spent} invested · {passive.EncounterClaims.Count} from elites and bosses";
        _skillSources.Text = required == 0 ? "Next point per tree at level 10 after prestige." :
            $"Next point per tree at level {(player.Level / 10 + 1) * 10}.";
        _skillSources.TooltipText = $"{player.SkillPointsPerTree} points per tree from levels and prestige.";
        _identity.TooltipText = $"Level {player.Level} · Prestige {player.Prestige}";
        _bonus.TooltipText = _bonus.Text;
        RenderPrestige(player);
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
