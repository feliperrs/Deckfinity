using Godot;
using System;
using System.Collections.Generic;
using BigInteger = System.Numerics.BigInteger;

internal static class ProgressionUi
{
    internal static StyleBoxFlat Panel(string fill = "151e2f", string border = "a88958", int padding = 4)
    {
        var style = new StyleBoxFlat { BgColor = new Color(fill), BorderColor = new Color(border) };
        style.SetCornerRadiusAll(6);
        style.SetBorderWidthAll(2);
        style.SetContentMarginAll(padding);
        return style;
    }

    internal static Theme Theme()
    {
        var theme = new Theme { DefaultFontSize = 15, DefaultFont = UiTypography.Interface.DefaultFont };
        foreach (string type in new[] { "Button", "OptionButton" })
        {
            theme.SetStylebox("normal", type, Panel("243449", "776953"));
            theme.SetStylebox("hover", type, Panel("32475d", "e4bc79"));
            theme.SetStylebox("pressed", type, Panel("265c55", "e4bc79"));
            theme.SetStylebox("disabled", type, Panel("1c2737", "455466"));
            theme.SetColor("font_color", type, new Color("e8dfcb"));
            theme.SetColor("font_disabled_color", type, new Color("a0aebd"));
        }
        theme.SetColor("font_color", "Label", new Color("dfebf6"));
        theme.SetStylebox("panel", "PanelContainer", Panel());
        theme.SetStylebox("normal", "LineEdit", Panel("101a2a", "647388"));
        theme.SetStylebox("background", "ProgressBar", Panel("1b293d", "53647a", 1));
        theme.SetStylebox("fill", "ProgressBar", Panel("398d78", "80cdb5", 1));
        return theme;
    }

    internal static string Compact(BigInteger value) => EndlessCampaign.DisplayNumber(value);

    internal static string WrapWords(string text, int width)
    {
        var lines = new List<string>();
        string current = "";
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (current.Length > 0 && current.Length + word.Length + 1 > width) { lines.Add(current); current = ""; }
            current = current.Length == 0 ? word : current + " " + word;
        }
        if (current.Length > 0) lines.Add(current);
        return string.Join("\n", lines);
    }

    internal static bool LevelMatches(int filter, int level) => filter switch
    {
        1 => level == 1, 2 => level is >= 2 and <= 24, 3 => level is >= 25 and <= 49,
        4 => level is >= 50 and <= 99, 5 => level == 100, _ => true
    };

    internal static bool PrestigeMatches(int filter, BigInteger value) => filter switch
    {
        1 => value.IsZero, 2 => value >= 1 && value < 10, 3 => value >= 10 && value < 100,
        4 => value >= 100, _ => true
    };

    internal static void AddLevelOptions(OptionButton option)
    {
        foreach (string text in new[] { "All levels", "Lv. 1", "Lv. 2–24", "Lv. 25–49", "Lv. 50–99", "Lv. 100" }) option.AddItem(text);
    }

    internal static void AddPrestigeOptions(OptionButton option)
    {
        foreach (string text in new[] { "All prestige", "P0", "P1–9", "P10–99", "P100+" }) option.AddItem(text);
    }

    internal static void Tile(Button button, string border)
    {
        button.AddThemeStyleboxOverride("normal", Panel("152337", border));
        button.AddThemeStyleboxOverride("hover", Panel("283b50", border));
        button.AddThemeStyleboxOverride("pressed", Panel("28534d", border));
        button.AddThemeStyleboxOverride("hover_pressed", Panel("356358", border));
    }

    internal static void Skill(Button button, bool learned, bool available, bool maximum = false)
    {
        button.Modulate = Colors.White;
        button.AddThemeStyleboxOverride("normal", Panel("254238", "c6aa70"));
        button.AddThemeStyleboxOverride("hover", Panel("345b4b", "ffe0a1"));
        button.AddThemeStyleboxOverride("disabled", learned ? Panel(maximum ? "244c4b" : "233e35", maximum ? "e1bf7e" : "70bd92") : Panel("1a2636", "485568"));
        button.AddThemeColorOverride("font_disabled_color", new Color(learned ? "b7e9c6" : "9aabbd"));
        button.Disabled = !available;
    }

    internal static void Connect(VBoxContainer column)
    {
        column.AddChild(new ColorRect { Color = new Color("91754e"), CustomMinimumSize = new Vector2(3, 5),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore });
    }
}
