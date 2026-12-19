using Godot;

public partial class Game
{
    private ColorRect _replacementPanel;

    private void ShowModifierChoice(int slot, CardSpell spell)
    {
        var first = _selectedCards[0];
        var target = _selectedCards[^1];
        var source = first.Enhancements;
        var slots = target.Enhancements;
        bool copy = spell.Change == CardChange.Replicate;
        bool reroll = spell.Change == CardChange.Reforge;
        bool chooseSlot = reroll || (copy && slots.Full);
        _replacementPanel = new ColorRect
        {
            Name = "ModifierChoice", CustomMinimumSize = new Vector2(960, 540), ZIndex = 10,
            Color = new Color("030b1de8"), MouseFilter = MouseFilterEnum.Stop
        };
        AddChild(_replacementPanel);
        _battle.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        var panel = Place(new Panel(), "Choice", 180, 70, 600, 400, _replacementPanel);
        var style = CardStyle("0b1b30");
        style.BorderColor = new Color("f5c66b");
        style.SetBorderWidthAll(2);
        panel.AddThemeStyleboxOverride("panel", style);
        ShopText(panel, "Title", _challenge.Consumables[slot].DisplayName(), 0, 12, 600, 24, "ffda83");
        string CardName(Card card) => $"{RankLabel(card.Rank)} of {card.Suit}";
        string name = CardName(target);
        string header = reroll ? $"Choose an Enhancement on {name} to reroll"
            : $"Copy from {CardName(first)} to {name}";
        ShopText(panel, "Header", header, 0, 56, 600);
        var status = ShopText(panel, "Status", "", 0, 268, 600, 17, "88efcf");
        var cancel = ActionButton("Cancel", "Cancel (Esc)", 58, 327, 220, 44, "70354a", panel);
        cancel.Pressed += CloseReplacement;
        cancel.GrabFocus(hideFocus: true);
        var confirm = ActionButton("Confirm", reroll ? "Reroll" : "Confirm", 322, 327, 220, 44, "087759", panel);
        int from = 0;
        int? replace = null;
        var sources = new Button[copy ? source.Count : 0];
        var targets = new Button[chooseSlot ? slots.Count : 0];
        var selectedStyle = CardStyle("087759");
        selectedStyle.SetBorderWidthAll(2);
        selectedStyle.BorderColor = new Color("88efcf");
        void MakeChoice(Button button)
        {
            button.ToggleMode = true;
            button.AddThemeStyleboxOverride("pressed", selectedStyle);
            button.AddThemeStyleboxOverride("hover_pressed", selectedStyle);
        }
        void Refresh()
        {
            for (int i = 0; i < sources.Length; i++)
            {
                sources[i].Disabled = !slots.CanReceive(source[i]);
                sources[i].SetPressedNoSignal(i == from);
            }
            for (int i = 0; i < targets.Length; i++)
            {
                targets[i].Disabled = !spell.ValidChoice(_selectedCards, from, i);
                targets[i].SetPressedNoSignal(i == replace);
            }
            confirm.Disabled = !spell.ValidChoice(_selectedCards, from, replace);
            status.Text = spell.Change switch
            {
                CardChange.Engrave => $"Rune   {target.Rune} → {first.Rune}",
                CardChange.Reflection => $"Essence   {target.Essence} → {first.Essence}",
                _ when confirm.Disabled => "Choose a slot to replace.",
                _ when reroll => $"{slots[replace.Value]} → Different random Enhancement",
                _ when replace is int index => $"{slots[index]} → {source[from]}",
                _ => $"Add {source[from]} to an empty slot."
            };
        }
        if (copy)
        {
            while (!slots.CanReceive(source[from])) from++;
            for (int i = 0; i < sources.Length; i++)
            {
                int index = i;
                var button = ActionButton($"Source{i}", source[i].ToString(), 300 - sources.Length * 90 + i * 180,
                    103, 172, 43, "115367", panel);
                sources[i] = button;
                MakeChoice(button);
                button.Pressed += () => { from = index; replace = targets.Length == 1 ? 0 : null; Refresh(); };
            }
        }
        else
        {
            var card = Place(new Panel(), "Target", 254, 89, 92, 126, panel);
            card.AddThemeStyleboxOverride("panel", CardStyle("ffffff"));
            AddCardFace(card, target);
        }
        if (copy && chooseSlot) ShopText(panel, "Replace", $"Replace on {name}", 0, 163, 600);
        for (int i = 0; i < targets.Length; i++)
        {
            int index = i;
            var button = ActionButton($"Target{i}", $"{i + 1} · {slots[i]}", 300 - targets.Length * 90 + i * 180,
                reroll ? 220 : 203, 172, 40, "115367", panel);
            targets[i] = button;
            MakeChoice(button);
            button.Pressed += () => { replace = index; Refresh(); };
        }
        if (targets.Length == 1) replace = 0;
        Refresh();
        confirm.Pressed += () =>
        {
            if (!_challenge.TryUse(slot, _hand, _selectedCards, _deck, replace, from)) return;
            CloseReplacement();
            ReturnFromEmptyPage();
            ShowHand();
        };
    }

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
