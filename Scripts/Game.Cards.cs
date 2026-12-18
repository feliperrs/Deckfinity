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
            var skin = CardStyle(state == "disabled" ? "c8ced7" : state == "hover" ? "eaf7ff" : "ffffff");
            bool selected = state.Contains("pressed");
            skin.SetBorderWidthAll(selected ? 3 : 1);
            skin.BorderColor = new Color(selected ? "ffc21b" : "8994a7");
            skin.ShadowSize = 3;
            skin.ShadowOffset = new Vector2(1, 4);
            button.AddThemeStyleboxOverride(state, skin);
        }
        AddCardFace(button, card);
        button.Toggled += selected => OnCardToggled(card, selected);
        _cards.AddChild(button);
    }

    private void ArrangeCards()
    {
        int count = _cards.GetChildCount();
        float scale = Mathf.Min(1f, 8f / Mathf.Max(1, count));
        float gap = Mathf.Min(77, (_cards.Size.X - 92 * scale) / Mathf.Max(1, count - 1));
        for (int i = 0; i < count; i++)
        {
            var button = _cards.GetChild<Button>(i);
            float offset = i - (count - 1) / 2f;
            float tilt = offset / Mathf.Max(1, (count - 1) / 2f);
            button.Disabled = _selectedCards.Count >= SelectionLimit && !button.ButtonPressed;
            button.Scale = Vector2.One * scale;
            button.RotationDegrees = tilt * 7;
            button.Position = new Vector2((_cards.Size.X - 92) / 2 + gap * offset,
                6 + tilt * tilt * 11 - (button.ButtonPressed ? 22 : 0));
        }
    }
}
