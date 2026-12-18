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
    private Label _deckDetails;
    private string DeckHint => _fullDeck ? "Full deck counts include all cards. Hover for details." : "Hover over a card for details. Counts show cards left in the deck.";
    private bool _fullDeck;
    private Button _remainingTab, _fullTab;
    private readonly Dictionary<(Rank, Suit), Panel> _deckTiles = new();
    private readonly Dictionary<Suit, Label> _suitCounts = new();
    private readonly Dictionary<Rank, Label> _rankCounts = new();
    private Label _aces, _faces, _numbers;
    private readonly Dictionary<string, Label> _legend = new();

    private void SetupDeckViewer()
    {
        _viewer = GetNode<VBoxContainer>("DeckViewer");
        _deckDetails = _viewer.GetNode<Label>("Footer/Details");
        _viewDeckButton = GetNode<Button>("Layout/Battle/ViewDeck");
        _viewDeckButton.Pressed += OpenDeckViewer;
        var close = _viewer.GetNode<Button>("Footer/Close");
        close.Pressed += CloseDeckViewer;
        close.AddThemeStyleboxOverride("normal", CardStyle("115367"));
        var background = CardStyle("0b1529");
        background.SetBorderWidthAll(2);
        background.BorderColor = new Color("315572");
        _viewer.Draw += () => _viewer.DrawStyleBox(background, new Rect2(Vector2.Zero, _viewer.Size).Grow(12));

        var title = _viewer.GetNode<Label>("Header/Title");
        title.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        title.CustomMinimumSize = new Vector2(184, 0);
        var group = new ButtonGroup();
        Button Tab(string name, string text, bool full)
        {
            var tab = new Button { Name = name, Text = text, ToggleMode = true, ButtonGroup = group,
                CustomMinimumSize = new Vector2(128, 40) };
            tab.AddThemeStyleboxOverride("normal", CardStyle("203653"));
            tab.AddThemeStyleboxOverride("hover", CardStyle("305075"));
            foreach (string style in new[] { "pressed", "hover_pressed" })
            {
                var active = CardStyle("10685f");
                active.BorderColor = new Color("ffda87");
                active.SetBorderWidthAll(2);
                tab.AddThemeStyleboxOverride(style, active);
            }
            tab.Pressed += () => RefreshDeckViewer(full);
            _viewer.GetNode<HBoxContainer>("Header").AddChild(tab);
            return tab;
        }
        _remainingTab = Tab("Remaining", "Remaining", false);
        _fullTab = Tab("FullDeck", "Full Deck", true);

        _viewer.GetNode<HBoxContainer>("Header").AddSpacer(false);
        foreach (string state in new[] { "Hand", "Played", "Discarded", "Used" })
        {
            var label = DeckLabel();
            label.Modulate = StatusColor(state);
            _viewer.GetNode<HBoxContainer>("Header").AddChild(label);
            _legend[state] = label;
        }
    }

    private static Color StatusColor(string state) => new(state switch
    {
        "Hand" => "87d7ff", "Played" => "ffd078", "Discarded" => "ff998c",
        "Used" => "d3baff", _ => "88efce"
    });

    private static Label DeckLabel() => new()
    {
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        MouseFilter = MouseFilterEnum.Ignore
    };

    // Only build the faces once. The layout never depends on the shuffled order.
    private void BuildDeckGrid()
    {
        var grid = _viewer.GetNode<GridContainer>("Body/Grid");
        var ranks = Enum.GetValues<Rank>().Reverse().ToArray();
        BuildDeckSummary(ranks);
        foreach (Suit suit in Enum.GetValues<Suit>())
        {
            foreach (Rank rank in ranks)
            {
                var tile = new Panel { Name = $"{suit}{rank}", CustomMinimumSize = new Vector2(52, 72) };
                tile.AddThemeStyleboxOverride("panel", CardStyle("ffffff"));
                grid.AddChild(tile);
                var art = new Control { Name = "Art", Size = new Vector2(92, 126),
                    Scale = Vector2.One * (52f / 92), MouseFilter = MouseFilterEnum.Ignore };
                tile.AddChild(art);
                var card = new Card(rank, suit);
                AddCardFace(art, card);
                var badge = DeckLabel();
                badge.Name = "Badge";
                badge.Position = new Vector2(0, 25);
                badge.Size = new Vector2(52, 22);
                badge.AddThemeFontSizeOverride("font_size", 10);
                badge.AddThemeStyleboxOverride("normal", CardStyle("0b1529"));
                tile.AddChild(badge);
                tile.MouseEntered += () =>
                {
                    tile.SelfModulate = art.Modulate = Colors.White;
                    tile.ZIndex = 2;
                    tile.PivotOffset = tile.Size / 2;
                    tile.Scale = Vector2.One * 1.2f;
                    string status = _fullDeck ? "Full deck" : badge.Visible ? badge.Text : "In deck";
                    _deckDetails.Text = $"{rank} of {suit}    ·    {card.BasePoints} points    ·    {status}";
                };
                tile.MouseExited += () =>
                {
                    tile.Scale = Vector2.One;
                    tile.ZIndex = 0;
                    SetDeckBrightness(tile, badge.Visible);
                    _deckDetails.Text = DeckHint;
                };
                _deckTiles[(rank, suit)] = tile;
            }
        }
    }

    private void BuildDeckSummary(Rank[] ranks)
    {
        var panel = _viewer.GetNode<Panel>("Body/Summary");
        panel.AddThemeStyleboxOverride("panel", CardStyle("142842"));

        Label Add(string name, string text, int x, int y, int width, int size, string color)
        {
            var label = DeckLabel();
            label.Name = name;
            label.Text = text;
            label.Position = new Vector2(x, y);
            label.AddThemeFontSizeOverride("font_size", size);
            label.Size = new Vector2(width, 24);
            label.Modulate = new Color(color);
            panel.AddChild(label);
            return label;
        }

        Add("Types", "CARD TYPES", 0, 10, 122, 13, "ffda87");
        Label Category(string name, string symbol, int x, string hint)
        {
            var icon = Add(name + "Icon", symbol, x, 47, 32, 20, "ffffff");
            icon.CustomMinimumSize = new Vector2(32, 34);
            icon.AddThemeStyleboxOverride("normal", CardStyle("304969"));
            icon.MouseFilter = MouseFilterEnum.Stop;
            icon.TooltipText = hint;
            return Add(name, "", x, 86, 32, 18, "ffffff");
        }
        _aces = Category("Aces", "A", 7, "Aces");
        _faces = Category("Faces", "", 45, "Face cards (J, Q, K)");
        _numbers = Category("Numbers", "#", 83, "Number cards (2–10)");
        var crown = panel.GetNode<Label>("FacesIcon");
        crown.Draw += () =>
        {
            var gold = new Color("ffce65");
            crown.DrawColoredPolygon(new Vector2[] { new(4, 10), new(11, 15), new(16, 6),
                new(21, 15), new(28, 10), new(25, 22), new(7, 22) }, gold);
            crown.DrawRect(new Rect2(7, 24, 18, 3), gold);
        };
        Add("Suits", "SUITS", 0, 139, 122, 13, "ffda87");
        int index = 0;
        foreach (Suit suit in new[] { Suit.Spades, Suit.Hearts, Suit.Clubs, Suit.Diamonds })
        {
            int x = 34 + index % 2 * 54;
            int y = 197 + index / 2 * 86;
            index++;
            var icon = CardImage(panel, _suitArt[suit], new Vector2(x, y), 32, false);
            icon.Modulate = new Color(suit is Suit.Hearts or Suit.Diamonds ? "ff7782" : "d3e8ff");
            _suitCounts[suit] = Add(suit.ToString(), "", x - 20, y + 21, 40, 19, "ffffff");
        }
        for (int i = 0; i < ranks.Length; i++)
        {
            var rank = ranks[i];
            int y = 6 + 27 * i;
            var key = Add(rank + "Key", RankLabel(rank), 121, y, 32, 15, "94e5d5");
            key.AddThemeStyleboxOverride("normal", CardStyle("0b1529"));
            _rankCounts[rank] = Add(rank.ToString(), "", 153, y, 35, 16, "ffffff");
        }
    }

    private static void SetDeckBrightness(Panel tile, bool unavailable)
    {
        var tint = unavailable ? new Color("949fb1") : Colors.White;
        tile.SelfModulate = tint;
        tile.GetNode<Control>("Art").Modulate = tint;
    }

    private void OpenDeckViewer()
    {
        if (_deckTiles.Count == 0) BuildDeckGrid();
        RefreshDeckViewer(false);
        _layout.Hide();
        _viewer.Show();
        _viewer.GetNode<Button>("Footer/Close").GrabFocus(hideFocus: true);
    }

    private void RefreshDeckViewer(bool full)
    {
        _fullDeck = full;
        _remainingTab.SetPressedNoSignal(!full);
        _fullTab.SetPressedNoSignal(full);
        var cards = full ? new Deck().Cards : _deck.Cards;
        var states = new Dictionary<(Rank, Suit), string>();
        void Mark(IEnumerable<Card> cards, string state)
        {
            // A temporary suit change must not hide another card with the same rank.
            foreach (var card in cards) states[(card.Rank, card.OriginalSuit ?? card.Suit)] = state;
        }
        Mark(_deck.Cards, "In deck");
        Mark(_hand, "Hand");
        Mark(_playedCards, "Played");
        Mark(_discardedCards, "Discarded");
        foreach (var (key, tile) in _deckTiles)
        {
            string state = states.GetValueOrDefault(key, "Used");
            var badge = tile.GetNode<Label>("Badge");
            badge.Visible = !full && state != "In deck";
            badge.Text = state;
            badge.AddThemeColorOverride("font_color", StatusColor(state));
            SetDeckBrightness(tile, badge.Visible);
            tile.Scale = Vector2.One;
            tile.ZIndex = 0;
        }
        foreach (var (suit, label) in _suitCounts)
            label.Text = cards.Count(c => c.Suit == suit).ToString();
        foreach (var (rank, label) in _rankCounts)
            label.Text = cards.Count(c => c.Rank == rank).ToString();
        _aces.Text = _rankCounts[Rank.Ace].Text;
        _faces.Text = cards.Count(c => c.Rank is Rank.Jack or Rank.Queen or Rank.King).ToString();
        _numbers.Text = cards.Count(c => c.Rank <= Rank.Ten).ToString();
        foreach (var (state, label) in _legend)
        {
            int count = state == "Used" ? _deckTiles.Count - states.Count : states.Values.Count(s => s == state);
            label.Text = $"{state}  {count}";
            label.Visible = !full && (state != "Used" || count > 0);
        }
        _viewer.GetNode<Label>("Header/Title").Text = $"Deck    {cards.Count} / 52";
        _deckDetails.Text = DeckHint;
    }

    private void CloseDeckViewer()
    {
        _viewer.Hide();
        _layout.Show();
        _viewDeckButton.GrabFocus(hideFocus: true);
    }
}
