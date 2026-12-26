using Godot;
using System;
using System.Numerics;

internal sealed class PlayerSkillPanel
{
    internal VBoxContainer Tree { get; }
    private readonly Label _title, _state, _bonus, _requirements, _cost;
    private readonly Button _upgrade;

    internal PlayerSkillPanel(Control parent, Action upgrade)
    {
        var split = new HBoxContainer();
        split.AddThemeConstantOverride("separation", 10);
        parent.AddChild(split);
        Tree = Section(split, 575);
        var detail = Section(split, 330);
        _title = AddLabel(detail, "PlayerSkillTitle", 20, "ffda85");
        _title.AddThemeFontOverride("font", UiTypography.Display);
        _state = AddLabel(detail, "PlayerSkillState", 13, "c1d1df");
        detail.AddChild(new HSeparator());
        _bonus = AddLabel(detail, "PlayerSkillBonus", 15, "e2edff");
        _bonus.CustomMinimumSize = new Godot.Vector2(0, 59);
        _requirements = AddLabel(detail, "PlayerSkillRequirements", 13, "c1d1df");
        _requirements.CustomMinimumSize = new Godot.Vector2(0, 39);
        _cost = AddLabel(detail, "PlayerSkillCost", 13, "ffda85");
        _cost.CustomMinimumSize = new Godot.Vector2(0, 38);
        _upgrade = new Button { Name = "UpgradePlayerSkill", Text = "Learn", Disabled = true };
        _upgrade.Pressed += upgrade;
        detail.AddChild(_upgrade);
    }

    internal HBoxContainer AddBranch(string title)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 5);
        Tree.AddChild(row);
        var name = AddLabel(row, "Branch", 13, "e2edff");
        name.CustomMinimumSize = new Godot.Vector2(103, 0);
        name.VerticalAlignment = VerticalAlignment.Center;
        name.Text = title;
        return row;
    }

    internal static Button AddNode(HBoxContainer row, string name, Action select)
    {
        var button = new Button { Name = name, ClipText = true, CustomMinimumSize = new Godot.Vector2(0, 45), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.AddThemeFontSizeOverride("font_size", 12);
        button.Pressed += select;
        row.AddChild(button);
        return button;
    }

    internal static void StyleNode(Button node, bool selected, bool learned, bool available)
    {
        node.Disabled = false;
        node.AddThemeStyleboxOverride("normal", ProgressionUi.Panel(selected ? "293e51" :
            learned ? "233e35" : available ? "254238" : "1a2636",
            selected ? "dcb67e" : learned || available ? "70a796" : "485568"));
        node.AddThemeColorOverride("font_color", new Color(selected ? "ffdfac" : learned || available ? "bae4d1" : "aab9ca"));
    }

    internal void Show(string title, string state, string bonus, string requirements, int cost, BigInteger points,
        bool available, bool learned, (BigInteger Before, BigInteger After)? receipt)
    {
        _title.Text = title;
        _state.Text = state;
        _state.AddThemeColorOverride("font_color", new Color(available || learned ? "a5e3bd" : "ffaba0"));
        _bonus.Text = bonus;
        _requirements.Text = requirements;
        string balance = receipt is { } applied ? $"{applied.Before} → {applied.After}" :
            available ? $"{points} → {points - cost}" : $"{points} available";
        _cost.Text = $"Cost  {cost} {(cost == 1 ? "point" : "points")}\nBalance  {balance}";
        _upgrade.Text = learned ? "Learned" : "Learn";
        _upgrade.Disabled = !available;
    }

    internal void Disable() => _upgrade.Disabled = true;

    internal static string Rank(int rank) => rank switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V", _ => "" };

    private static VBoxContainer Section(Control parent, int width)
    {
        var frame = new PanelContainer { CustomMinimumSize = new Godot.Vector2(width, 0), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var style = ProgressionUi.Panel("192638", "46596a");
        style.ContentMarginLeft = style.ContentMarginRight = 10;
        style.ContentMarginTop = style.ContentMarginBottom = 8;
        frame.AddThemeStyleboxOverride("panel", style);
        parent.AddChild(frame);
        var section = new VBoxContainer();
        section.AddThemeConstantOverride("separation", 4);
        frame.AddChild(section);
        return section;
    }

    private static Label AddLabel(Control parent, string name, int size, string color)
    {
        var label = new Label { Name = name, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        parent.AddChild(label);
        return label;
    }
}
