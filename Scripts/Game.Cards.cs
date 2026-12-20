using System.Linq;
using Godot;

public partial class Game
{
    private static readonly Vector2 HandCardSize = new(92, 126);

    private static Rect2 InventoryCardBounds(Control panel, int capacity, int index)
    {
        const float gap = 6, header = 30, padding = 8;
        int rows = capacity > 8 ? 2 : 1;
        int columns = (capacity + rows - 1) / rows;
        float width = (panel.Size.X - padding * 2 - gap * (columns - 1)) / columns;
        float height = (panel.Size.Y - header - padding - gap * (rows - 1)) / rows;
        var size = HandCardSize * Mathf.Min(1f, Mathf.Min(width / HandCardSize.X, height / HandCardSize.Y));
        var cell = new Vector2(panel.Size.X / columns, height + gap);
        float x = cell.X * (index % columns + 0.5f) - size.X / 2;
        float y = header + (height - size.Y) / 2 + cell.Y * (index / columns);
        return new Rect2(new Vector2(x, y).Round(), size);
    }
    private Card _hoveredCard;
    private System.Collections.Generic.HashSet<Card> _scoring = new();

    private HandCardButton _hoveredButton;
    private Panel _cardTip;
    private Label _tipTitle, _tipPoints, _tipStatus, _tipEffects;

    private void SetupCardTip()
    {
        Box("CardTip", 0, 0, 156, 66, "122039", "f7d587");
        _cardTip = _battle.GetNode<Panel>("CardTip");
        _cardTip.MouseFilter = MouseFilterEnum.Ignore;
        _cardTip.ZIndex = 5;
        _cardTip.Hide();

        Label Line(string name, int y, int height, int size, string color)
        {
            var label = new Label
            {
                Name = name, Position = new Vector2(5, y), Size = new Vector2(146, height),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore
            };
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", new Color(color));
            if (name != "Status")
                label.AddThemeStyleboxOverride("normal", CardStyle("fffdf7"));
            _cardTip.AddChild(label);
            return label;
        }
        _tipTitle = Line("Title", 5, 24, 14, "122039");
        _tipPoints = Line("Points", 32, 29, 17, "006baf");
        _tipStatus = Line("Status", 62, 21, 13, "fff1cd");
        _tipEffects = Line("Effects", 63, 20, 13, "14467b");
    }

    private void ShowCardInfo()
    {
        string hint = _selectedCards.Count > 0 && _challenge.Artifacts.Contains(Artifact.ChaosOrb)
            ? "   ·   Damage shown before Chaos Orb" : "";
        if (_selectedCards.Count > PlayCardLimit) hint = "   -   Discard only";
        var spells = _challenge.BattleSpells;
        if (spells.Points > 0) hint += $"   +{spells.Points} pts";
        if (spells.Mult > 0) hint += $"   +{spells.Mult} Mult";
        if (spells.Factor > 1) hint += $"   ×{spells.Factor} Mult";
        SetCaption("Selection", $"Selected   {_selectedCards.Count}/{SelectionLimit}{hint}");
        _cardTip.Visible = _hoveredCard != null;
        if (_hoveredCard == null)
        {
            SetTraitBounds(370, 246, 436, 34);

            return;
        }

        var card = _hoveredCard;
        string rank = card.Rank <= Rank.Ten ? RankLabel(card.Rank) : card.Rank.ToString();
        _tipTitle.Text = $"{rank} of {card.Suit}";
        _tipTitle.AddThemeColorOverride("font_color",
            new Color(card.Suit is Suit.Hearts or Suit.Diamonds ? "bb1636" : "122039"));
        var progress = _challenge.ProgressOf(card);
        _tipPoints.Text = $"{card.BasePoints} + {progress.PointBonus} pts · Lv.{progress.Level}";
        _tipPoints.ClipText = true;
        _tipPoints.TooltipText = $"{card.BasePoints} base + {progress.LevelPointBonus} level + {progress.PermanentPointBonus} prestige · P{progress.Prestige}";
        _tipPoints.AddThemeFontSizeOverride("font_size", 12);
        var slots = card.Enhancements;
        _tipEffects.Visible = slots.Count > 0 || card.Rune != Rune.None || card.Essence != Essence.None;
        _tipEffects.Text = string.Join("\n", Enumerable.Range(0, slots.Count)
            .Select(i => slots[i] switch
            {
                Enhancement.Crystal => "Crystal  ×2 mult\n25% break on score",
                Enhancement.Lucky => "Lucky  20% +20 mult\n5% +20 coins",
                _ => EnhancementSlots.Describe(slots[i])
            }));
        _tipEffects.AddThemeColorOverride("font_color", new Color(slots.First switch
        {
            Enhancement.Arcane => "7326a6",
            Enhancement.Golden => "94520b",
            Enhancement.Steel => "334c66",
            Enhancement.Crystal => "075d78",
            Enhancement.Lucky => "11683a",
            Enhancement.Wild => "62369c",
            _ => "00679f"
        }));
        int lines = slots.Count + slots.Copies(Enhancement.Crystal) + slots.Copies(Enhancement.Lucky);
        if (card.Rune != Rune.None)
        {
            if (lines > 0) _tipEffects.Text += "\n";
            _tipEffects.Text += card.Rune switch
            {
                Rune.Wealth => "Wealth · +3 on score",
                Rune.Wisdom => "Wisdom · Hold to win\n+1 Constellation",
                Rune.Echo => "Echo · Score twice",
                _ => "Mystic · On discard\n+1 random Spell"
            };
            lines += card.Rune is Rune.Wealth or Rune.Echo ? 1 : 2;
        }
        if (card.Essence != Essence.None)
        {
            if (lines > 0) _tipEffects.Text += "\n";
            _tipEffects.Text += card.Essence switch
            {
                Essence.Radiant => "Radiant  +50 pts",
                Essence.Ethereal => "Ethereal  +10 mult",
                _ => "Iridescent  ×1.5 mult"
            };
            lines++;
        }
        _tipEffects.Size = new Vector2(146, lines * 21);
        int extra = lines == 0 ? 0 : lines * 21 + 3;
        _tipStatus.Position = new Vector2(5, 62 + extra);
        _tipStatus.Visible = _selectedCards.Contains(card);
        _tipStatus.Text = _scoring.Contains(card) ? "Scores" : "Does not score";
        if (card.Rune == Rune.Wisdom || slots.Copies(Enhancement.Golden) + slots.Copies(Enhancement.Steel) > 0)
        {
            _tipStatus.Visible = true;
            _tipStatus.Text = _selectedCards.Contains(card) ? "Hold bonus inactive" : "Hold bonus active";
        }
        _cardTip.Size = new Vector2(156, (_tipStatus.Visible ? 86 : 66) + extra);
        PositionCardTip();
    }

    private void PositionCardTip()
    {
        if (_hoveredButton == null || !_cardTip.Visible) return;
        // Transform the tilted card into hand coordinates so the tip stays level.
        var bounds = _hoveredButton.GetTransform() * new Rect2(Vector2.Zero, _hoveredButton.Size);
        float x = _cards.Position.X + bounds.GetCenter().X - _cardTip.Size.X / 2;
        float y = _cards.Position.Y + bounds.Position.Y - _cardTip.Size.Y - 8;
        _cardTip.Position = new Vector2(Mathf.Clamp(x, 220, _battle.Size.X - _cardTip.Size.X - 4), y).Round();
        // Use the wider side of the arena while inspecting a card.
        float left = _cardTip.Position.X - 216;
        float right = _battle.Size.X - _cardTip.GetRect().End.X;
        float width = Mathf.Min(436, Mathf.Max(left, right) - 16);
        float start = left > right ? 224 : _battle.Size.X - width - 8;
        float height = width < 436 ? 52 : 34;
        SetTraitBounds(start, 280 - height, width, height);
    }

    private void SetTraitBounds(float x, float y, float width, float height)
    {
        var trait = _battle.GetNode<Control>("Trait");
        var passive = _battle.GetNode<Label>("Passive");
        trait.Position = new Vector2(x, y);
        trait.Size = new Vector2(width, height);
        passive.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        passive.VerticalAlignment = VerticalAlignment.Center;
        passive.Position = trait.Position + new Vector2(6, 0);
        passive.Size = trait.Size - new Vector2(12, 0);
    }

    private void AddPlayingCard(Card card)
    {
        var button = new HandCardButton
        {
            ToggleMode = true, ButtonPressed = _selectedCards.Contains(card),
            Size = HandCardSize, PivotOffset = HandCardSize / 2,
            MouseDefaultCursorShape = CursorShape.PointingHand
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
        button.ItemRectChanged += () =>
        {
            if (_hoveredButton == button) PositionCardTip();
        };
        button.MouseEntered += () =>
        {
            if (_animatingHand) return;
            _hoveredButton = button;
            _hoveredCard = card;
            button.Hover(true);
            ShowCardInfo();
        };
        button.MouseExited += () =>
        {
            if (_animatingHand) return;
            button.Hover(false);
            if (_hoveredCard == card)
            {
                _hoveredButton = null;
                _hoveredCard = null;
                ShowCardInfo();
            }
        };
        _cards.AddChild(button);
    }

    private void ArrangeCards()
    {
        ShowCardInfo();
        int count = _cards.GetChildCount();
        float scale = Mathf.Min(1f, 8f / Mathf.Max(1, count));
        float gap = Mathf.Min(77, (_cards.Size.X - 92 * scale) / Mathf.Max(1, count - 1));
        for (int i = 0; i < count; i++)
        {
            var button = _cards.GetChild<HandCardButton>(i);
            float offset = i - (count - 1) / 2f;
            float tilt = offset / Mathf.Max(1, (count - 1) / 2f);
            button.Disabled = _selectedCards.Count >= SelectionLimit && !button.ButtonPressed;

            button.RotationDegrees = tilt * 7;
            button.Arrange(new Vector2((_cards.Size.X - 92) / 2 + gap * offset,
                6 + tilt * tilt * 11), scale, _scoring.Contains(_hand[i]));
        }
    }
}
