using Godot;

public partial class Game
{
    private ColorRect _replacementPanel;

    private void CloseReplacement()
    {
        _replacementPanel.Hide();
        _replacementPanel.QueueFree();
        _replacementPanel = null;
        _battle.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
        _shopScreen.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
    }

    private void ShowReplacement(int slot, CardSpell spell, Card target)
    {
        _replacementPanel = new ColorRect
        {
            Name = "Replacement", CustomMinimumSize = new Vector2(960, 540), ZIndex = 10,
            Color = new Color("030b1dd9"), MouseFilter = MouseFilterEnum.Stop
        };
        AddChild(_replacementPanel);
        _battle.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        var slots = target.Enhancements;
        bool rune = spell.Mark != Rune.None;
        bool single = rune || slots.Count == 1;
        var panel = Place(new Panel(), "Choice", 210, single ? 99 : 76, 540, single ? 342 : 388, _replacementPanel);
        var style = CardStyle("0b1b30");
        style.BorderColor = new Color("f5c66b");
        style.SetBorderWidthAll(2);
        panel.AddThemeStyleboxOverride("panel", style);
        ShopText(panel, "Title", rune ? "Replace Rune?" : "Replace Enhancement?", 0, 15, 540, 24, "ffda83");
        ShopText(panel, "Hint", rune ? "Only the Rune changes. Cancel to keep your Spell."
            : single ? "This card has one slot. Cancel to keep your Spell."
            : "Choose a slot. Cancel to keep your Spell.", 0, 53, 540);
        var preview = Place(new Control(), "Preview", 326, 108, 92, 126, panel);
        void Display(Control parent, Card card, int x, int y)
        {
            var paper = Place(new Panel(), "Card", x, y, 92, 126, parent);
            paper.AddThemeStyleboxOverride("panel", CardStyle("ffffff"));
            AddCardFace(paper, card);
        }
        Display(panel, target, 122, 108);
        ShopText(panel, "Before", "CURRENT", 68, 82, 200, 13, "aed1e0");
        ShopText(panel, "After", "PREVIEW", 272, 82, 200, 13, "88efcf");
        ShopText(panel, "Arrow", "→", 245, 148, 50, 30, "ffda83");
        var current = ShopText(panel, "Current", "", 68, 239, 200);
        ShopText(panel, "Incoming", rune ? spell.Mark.Description() : EnhancementSlots.Describe(spell.Effect),
            272, 239, 200, rune ? 14 : 15, "88efcf");
        var buttons = new Button[single ? 0 : slots.Count];
        int chosen = 0;
        void SelectSlot(int index)
        {
            chosen = index;
            current.Text = rune ? target.Rune.Description() : EnhancementSlots.Describe(slots[index]);
            if (rune) current.AddThemeFontSizeOverride("font_size", 14);
            foreach (Node child in preview.GetChildren())
            {
                preview.RemoveChild(child);
                child.QueueFree();
            }
            Display(preview, spell.Transform(target, index).CreateCopy(), 0, 0);
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].Disabled = i == index || slots[i] == spell.Effect;
        }
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            int x = 270 - buttons.Length * 82 + i * 164;
            buttons[i] = ActionButton($"Slot{i}", $"{i + 1} · {slots[i]}", x, 274, 158, 33, "115367", panel);
            buttons[i].Pressed += () => SelectSlot(index);
        }
        int first = 0;
        while (!rune && first < slots.Count - 1 && slots[first] == spell.Effect) first++;
        SelectSlot(first);
        int actionsY = single ? 280 : 326;
        var cancel = ActionButton("Cancel", "Cancel (Esc)", 52, actionsY, 206, 42, "70354a", panel);
        cancel.Pressed += CloseReplacement;
        cancel.GrabFocus(hideFocus: true);
        var confirm = ActionButton("Replace", "Replace", 282, actionsY, 206, 42, "087759", panel);
        confirm.Pressed += () =>
        {
            CloseReplacement();
            if (_selectedCards.Count == 1 && _selectedCards[0] == target &&
                _challenge.TryUse(slot, _hand, _selectedCards, _deck, chosen))
                ShowHand();
        };
    }
}
