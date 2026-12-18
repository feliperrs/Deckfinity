using Godot;

public partial class Game
{
    private void AddPlayingCard(Card card)
    {
        var button = new Button
        {
            ToggleMode = true, ButtonPressed = _selectedCards.Contains(card),
            Size = new Vector2(92, 126), PivotOffset = new Vector2(46, 63),
            TooltipText = $"{card.Rank} of {card.Suit} · {card.BasePoints} points"
        };
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
        {
            var skin = CardStyle(state == "disabled" ? "a1acb6" : state == "hover" ? "ffffff" : "fff2d9");
            bool selected = state.Contains("pressed");
            skin.SetBorderWidthAll(selected ? 4 : 2);
            skin.BorderColor = new Color(selected ? "ffc21b" : "412c36");
            skin.ShadowSize = 3;
            skin.ShadowOffset = new Vector2(1, 4);
            button.AddThemeStyleboxOverride(state, skin);
        }
        var ink = new Color(card.Suit is Suit.Hearts or Suit.Diamonds ? "bc203d" : "122039");
        void PrintSymbol(string text, int x, int y, int size, int width)
        {
            var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore,
                Position = new Vector2(x, y), Size = new Vector2(width, 0),
                HorizontalAlignment = HorizontalAlignment.Center };
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", ink);
            button.AddChild(label);
        }
        string suit = GetCardText(card)[^1].ToString();
        PrintSymbol(RankLabel(card.Rank), 4, 2, 22, 32);
        PrintSymbol(suit, 4, 29, 19, 32);
        PrintSymbol(suit, 0, 46, 40, 84);

        button.Toggled += selected => OnCardToggled(card, selected);
        _cards.AddChild(button);
    }

    private void ArrangeCards()
    {
        int count = _cards.GetChildCount();
        float gap = Mathf.Min(77, (_cards.Size.X - 92) / Mathf.Max(1, count - 1));
        for (int i = 0; i < count; i++)
        {
            var button = _cards.GetChild<Button>(i);
            float offset = i - (count - 1) / 2f;
            float tilt = offset / Mathf.Max(1, (count - 1) / 2f);
            button.Disabled = _selectedCards.Count >= SelectionLimit && !button.ButtonPressed;
            button.RotationDegrees = tilt * 7;
            button.Position = new Vector2((_cards.Size.X - 92) / 2 + gap * offset,
                6 + tilt * tilt * 11 - (button.ButtonPressed ? 22 : 0));
        }
    }
}
