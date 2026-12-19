using Godot;
using System.Linq;
using static Rank;
using static Suit;

public partial class Game
{
    private VBoxContainer _pokerHands;
    private Button _pokerHandsButton;

    private void SetupPokerHands()
    {
        _pokerHands = GetNode<VBoxContainer>("PokerHands");
        _pokerHandsButton = GetNode<Button>("Layout/Battle/PokerHands");
        _pokerHandsButton.Pressed += () =>
        {
            RefreshPokerGuide();
            _layout.Hide();
            _pokerHands.Show();
            _pokerHands.GetNode<Button>("Close").GrabFocus();
        };
        _pokerHands.GetNode<Button>("Close").Pressed += ClosePokerHands;
    }

    private void RefreshPokerGuide()
    {
        var grid = _pokerHands.GetNode<GridContainer>("Grid");
        foreach (Node cell in grid.GetChildren())
        {
            grid.RemoveChild(cell);
            cell.QueueFree();
        }
        foreach (string heading in new[] { "Combination", "Example", "Level", "Card points", "Base bonus", "Multiplier", "Total" })
            AddGuideCell(grid, heading, "8bcaff");

        // Keep one example per hand even when active Artifacts change its classification.
        void AddExample(params Card[] cards)
        {
            var score = _challenge.BaseHandScore(cards, default, out _, out _);
            AddGuideCell(grid, score.Combination);
            AddGuideCell(grid, string.Join("  ", cards.Select(GetCardText)));
            AddGuideCell(grid, _challenge.HandLevel(score.Combination).ToString(), "81ffcf");
            AddGuideCell(grid, score.CardPoints.ToString());
            AddGuideCell(grid, $"+{score.HandBonus}", "ffda83");
            AddGuideCell(grid, $"×{score.Multiplier}", "ffda83");
            AddGuideCell(grid, score.Total.ToString(), "76e4bd");
        }

        AddExample(new Card(Ace, Spades));
        AddExample(new(Seven, Hearts), new(Seven, Clubs));
        AddExample(new(King, Hearts), new(King, Clubs), new(Four, Spades), new(Four, Diamonds));
        AddExample(new(Eight, Hearts), new(Eight, Clubs), new(Eight, Spades));
        AddExample(new(Nine, Clubs), new(Eight, Hearts), new(Seven, Diamonds), new(Six, Clubs), new(Five, Spades));
        AddExample(new(Ace, Hearts), new(Jack, Hearts), new(Nine, Hearts), new(Six, Hearts), new(Two, Hearts));
        AddExample(new(Queen, Hearts), new(Queen, Clubs), new(Queen, Spades), new(Five, Hearts), new(Five, Diamonds));
        AddExample(new(Ten, Spades), new(Ten, Hearts), new(Ten, Clubs), new(Ten, Diamonds));
        AddExample(new(Nine, Clubs), new(Eight, Clubs), new(Seven, Clubs), new(Six, Clubs), new(Five, Clubs));
        AddExample(new(Ace, Spades), new(King, Spades), new(Queen, Spades), new(Jack, Spades), new(Ten, Spades));
    }

    private static void AddGuideCell(GridContainer grid, string text, string color = "ffffff")
    {
        grid.AddChild(new Label
        {
            Text = text,
            Modulate = new Color(color),
            HorizontalAlignment = grid.GetChildCount() % grid.Columns < 2
                ? HorizontalAlignment.Left : HorizontalAlignment.Center
        });
    }

    private void ClosePokerHands()
    {
        _pokerHands.Hide();
        _layout.Show();
        _pokerHandsButton.GrabFocus();
    }
}
