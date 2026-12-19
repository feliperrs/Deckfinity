using Godot;

public partial class Game
{
    private Control _rankChoice;

    private bool ShowChameleonChoice()
    {
        if (!_challenge.NeedsRankChoice) return false;
        if (_rankChoice != null) return true;

        _layout.Hide();
        _rankChoice = new ColorRect
        {
            Name = "RankChoice", CustomMinimumSize = new Vector2(960, 540),
            Color = new Color("071427")
        };
        AddChild(_rankChoice);
        var panel = Place(new Panel(), "Panel", 86, 64, 788, 412, _rankChoice);
        panel.AddThemeStyleboxOverride("panel", CardStyle("102f41"));
        ShopText(panel, "Title", "Chameleon", 0, 28, 788, 32, "ffda85");
        ShopText(panel, "Effect", "Choose a rank to match all four suits.", 0, 83, 788, 20);
        ShopText(panel, "Hint", "Your choice stays fixed until you sell Chameleon.",
            0, 350, 788, 16, "93e9dc");
        for (int i = 0; i < 13; i++)
        {
            var rank = (Rank)((int)Rank.Ace - i);
            int x = (i < 7 ? 51 : 101) + i % 7 * 100;
            var button = ActionButton(rank.ToString(), RankLabel(rank), x, i < 7 ? 142 : 242,
                86, 84, "146259", panel);
            button.AddThemeFontSizeOverride("font_size", 28);
            button.Pressed += () =>
            {
                if (!_challenge.ChooseChameleonRank(rank)) return;
                _rankChoice.Hide();
                _rankChoice.QueueFree();
                _rankChoice = null;
                _layout.Show();
                if (_state == ChallengeState.Shopping) ShowShop();
                else ShowHand();
            };
            if (i == 0) button.GrabFocus(hideFocus: true);
        }
        return true;
    }
}
