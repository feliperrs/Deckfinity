using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Game
{
    private readonly List<Card> _playedCards = new();
    private readonly List<Card> _discardedCards = new();
    private VBoxContainer _viewer;
    private Button _viewDeckButton;

    private void SetupDeckViewer()
    {
        _viewer = GetNode<VBoxContainer>("DeckViewer");
        _viewDeckButton = GetNode<Button>("Layout/Actions/ViewDeck");
        _viewDeckButton.Pressed += OpenDeckViewer;
        _viewer.GetNode<Button>("Close").Pressed += CloseDeckViewer;
    }

    private void OpenDeckViewer()
    {
        var grid = _viewer.GetNode<GridContainer>("Grid");
        foreach (Node cell in grid.GetChildren())
        {
            grid.RemoveChild(cell);
            cell.QueueFree();
        }

        // Rebuild the table in fixed rank order, never in dealing order.
        var ranks = Enum.GetValues<Rank>().Reverse().ToArray();
        var remaining = _deck.Cards.Select(card => (card.Rank, card.Suit)).ToHashSet();
        AddCell(grid, "Suit");
        foreach (Rank rank in ranks)
            AddCell(grid, RankLabel(rank));
        AddCell(grid, "Left");

        bool hasLegacyCards = false;
        foreach (Suit suit in Enum.GetValues<Suit>())
        {
            AddCell(grid, suit.ToString());
            foreach (Rank rank in ranks)
            {
                bool Matches(Card card) => card.Rank == rank && card.Suit == suit;
                string status = remaining.Contains((rank, suit)) ? "In deck"
                    : _hand.Any(Matches) ? "Hand"
                    : _playedCards.Any(Matches) ? "Played"
                    : _discardedCards.Any(Matches) ? "Discarded" : "Used";
                hasLegacyCards |= status == "Used";
                string marker = status == "In deck" ? "●" : status[..1];
                AddCell(grid, marker, $"{rank} of {suit} — {status}");
            }
            AddCell(grid, _deck.CountBySuit(suit).ToString());
        }

        AddCell(grid, "Left");
        foreach (Rank rank in ranks)
            AddCell(grid, remaining.Count(card => card.Rank == rank).ToString());
        AddCell(grid, _deck.Cards.Count.ToString());
        _viewer.GetNode<Label>("Title").Text = $"Remaining Deck · {_deck.Cards.Count} cards";
        _viewer.GetNode<Label>("Legend").Text =
            $"● In deck     H Hand ({_hand.Count})     P Played ({_playedCards.Count})     D Discarded ({_discardedCards.Count})"
            + (hasLegacyCards ? "     U Used (older save)" : "");
        _layout.Hide();
        _viewer.Show();
        _viewer.GetNode<Button>("Close").GrabFocus();
    }

    private static void AddCell(GridContainer grid, string text, string tooltip = "")
    {
        var cell = new Label
        {
            Text = text,
            TooltipText = tooltip,
            MouseFilter = Control.MouseFilterEnum.Stop,
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(42, 32),
            VerticalAlignment = VerticalAlignment.Center
        };
        cell.Modulate = text switch
        {
            "●" => new Color("76e4bd"),
            "H" => new Color("8bcaff"),
            "P" => new Color("ffda83"),
            "D" => new Color("ffa7a7"),
            _ => Colors.White
        };
        grid.AddChild(cell);
    }

    private void CloseDeckViewer()
    {
        _viewer.Hide();
        _layout.Show();
        _viewDeckButton.GrabFocus();
    }
}
