using Godot;
using System.Collections.Generic;

public partial class Game : CenterContainer
{
    private const int StartingHandSize = 8;
    private Deck _deck;
    private List<Card> _hand;

    public override void _Ready()
    {
        var resetButton = GetNode<Button>("Layout/ResetButton");
        var backButton = GetNode<Button>("Layout/BackButton");
        resetButton.Pressed += ResetDeck;
        backButton.Pressed += OnBackPressed;
        resetButton.GrabFocus();
        ResetDeck();
    }

    private void ResetDeck()
    {
        _deck = new Deck();
        _deck.Shuffle();
        _hand = _deck.Deal(StartingHandSize);
        ShowHand();
    }

    private void ShowHand()
    {
        GetNode<Label>("Layout/Total").Text = $"Cards Remaining: {_deck.Cards.Count}";
        GetNode<Label>("Layout/HandSize").Text = $"Hand Size: {_hand.Count}";
        var row = GetNode<HBoxContainer>("Layout/Hand");
        foreach (Node child in row.GetChildren())
            child.QueueFree();

        foreach (Card card in _hand)
        {
            var label = new Label();
            label.Text = GetCardText(card);
            label.CustomMinimumSize = new Vector2(72, 94);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.AddThemeFontSizeOverride("font_size", 27);
            bool red = card.Suit is Suit.Hearts or Suit.Diamonds;
            label.AddThemeColorOverride("font_color", red ? new Color("b42138") : new Color("192231"));
            label.AddThemeStyleboxOverride("normal", new StyleBoxFlat
            {
                BgColor = new Color("faf7ed"),
                CornerRadiusTopLeft = 7, CornerRadiusTopRight = 7,
                CornerRadiusBottomLeft = 7, CornerRadiusBottomRight = 7
            });
            row.AddChild(label);
        }
    }

    private static string GetCardText(Card card)
    {
        string rank = card.Rank switch
        {
            Rank.Ace => "A",
            Rank.King => "K",
            Rank.Queen => "Q",
            Rank.Jack => "J",
            _ => ((int)card.Rank).ToString()
        };
        string suit = card.Suit switch
        {
            Suit.Spades => "♠",
            Suit.Hearts => "♥",
            Suit.Diamonds => "♦",
            Suit.Clubs => "♣",
            _ => throw new System.ArgumentOutOfRangeException()
        };
        return rank + suit;
    }

    private void OnBackPressed()
    {
        GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
    }
}
