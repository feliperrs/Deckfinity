using Godot;

public partial class Game
{
    private Panel _shopBag, _battleBag;
    private ConfirmationDialog _sellConsumable;
    private int _saleSlot;

    private void SetupConsumables()
    {
        _sellConsumable = new ConfirmationDialog { Title = "Sell Consumable", OkButtonText = "Sell" };
        AddChild(_sellConsumable);
        _sellConsumable.Confirmed += () =>
        {
            if (CanManageInventory() && _challenge.TrySellConsumable(_saleSlot))
                RefreshInventoryScreen();
        };
        _shopBag = ShopPanel("Consumables", 719, 14, 222, 124, "09182cdd", "659388");
        Box("Consumables", 721, 81, 222, 124, "09182cdd", "659388");
        _battleBag = _battle.GetNode<Panel>("Consumables");
        foreach (var bag in new[] { _shopBag, _battleBag })
        {
            ShopText(bag, "Count", "", 0, 5, 222);
            for (int i = 0; i < ConsumableCatalog.Capacity + 1; i++)
            {
                int slot = i;
                var card = Place(new Panel(), $"Slot{i}", 9 + i * 105, 30, 99, 85, bag);
                card.AddThemeStyleboxOverride("panel", CardStyle("142c40"));
                ShopText(card, "Title", "", 0, 2, 99, 15);
                var use = ActionButton("Use", "Use", 5, 23, 89, 24, "087759", card);
                var sell = ActionButton("Sell", "Sell", 5, 55, 89, 24, "87384a", card);
                use.AddThemeFontSizeOverride("font_size", 13);
                sell.AddThemeFontSizeOverride("font_size", 13);
                use.Size = sell.Size = new Vector2(89, 24);
                use.Pressed += () =>
                {
                    if (!CanManageInventory()) return;
                    var spell = _challenge.Consumables[slot].Spell();
                    if (spell is CardSpell upgrade && _selectedCards.Count == 1 &&
                        upgrade.NeedsReplacement(_selectedCards[0]))
                    {
                        ShowReplacement(slot, upgrade, _selectedCards[0]);
                        return;
                    }
                    if (!_challenge.TryUse(slot, _hand, _selectedCards, _deck)) return;
                    if (spell?.Destroys == true) RefillAfterRemoval();
                    else if (spell != null) ShowHand();
                    else RefreshInventoryScreen();
                };
                sell.Pressed += () =>
                {
                    if (!CanManageInventory()) return;
                    var item = _challenge.Consumables[slot];
                    _saleSlot = slot;
                    _sellConsumable.DialogText = $"Sell {item.DisplayName()} for {item.Info().Resale} coins?";
                    _sellConsumable.PopupCentered();
                };
            }
        }
    }

    private void RefreshConsumables()
    {
        bool shopping = _state == ChallengeState.Shopping;
        var bag = shopping ? _shopBag : _battleBag;
        var items = _challenge.Consumables;
        int capacity = _challenge.ConsumableSlots;
        bag.GetNode<Label>("Count").Text = $"Consumables   {items.Count} / {capacity}";
        for (int i = 0; i < ConsumableCatalog.Capacity + 1; i++)
        {
            var slot = bag.GetNode<Panel>($"Slot{i}");
            slot.Visible = i < capacity;
            if (!slot.Visible) continue;
            var title = slot.GetNode<Label>("Title");
            var use = slot.GetNode<Button>("Use");
            var sell = slot.GetNode<Button>("Sell");
            int step = 210 / capacity;
            slot.Position = new Vector2(9 + i * step, 30);
            slot.Size = new Vector2(step - 6, 85);
            title.AddThemeFontSizeOverride("font_size", capacity == 3 ? 13 : 15);
            title.Size = new Vector2(step - 6, 0);
            use.Size = sell.Size = new Vector2(step - 16, 24);
            use.Visible = sell.Visible = i < items.Count;
            if (i >= items.Count)
            {
                title.Text = "·";
                slot.TooltipText = "";
                continue;
            }
            var item = items[i];
            title.Text = item.DisplayName();
            if (capacity == 3 && title.Text.Length > 8) title.AddThemeFontSizeOverride("font_size", 11);
            slot.TooltipText = item.Info().Description;
            use.Disabled = !_challenge.CanUse(i, _selectedCards);
            use.TooltipText = use.Disabled ? $"Select valid cards in battle.\n{slot.TooltipText}" : slot.TooltipText;
            use.Text = "Use";
            if (!shopping && item.Spell() is CardSpell upgrade &&
                _selectedCards.Count == 1 && upgrade.NeedsReplacement(_selectedCards[0]))
            {
                if (use.Disabled) use.TooltipText = upgrade.Mark != Rune.None
                    ? "This card already has that Rune." : "This card already has that Enhancement.";
                else use.Text = "Swap";
            }
            if (item.IsCreation() && use.Disabled)
                use.TooltipText = $"{_challenge.CreationBlock(item, stored: true)}\n{slot.TooltipText}";
            if (item.IsEconomy())
            {
                if (!use.Disabled)
                {
                    var target = _selectedCards.Count == 1 ? _selectedCards[0] : null;
                    int gain = _challenge.CoinGain(item, target);
                    use.Text = $"Use +{gain}";
                    use.TooltipText += $"\nBalance after use: {_challenge.Coins + gain} coins";
                }
                else if (item.Spell() == null)
                    use.TooltipText = $"No coins to gain yet.\n{slot.TooltipText}";
            }
            use.AddThemeFontSizeOverride("font_size", capacity == 3 && item.IsEconomy() ? 11 : 13);
            sell.Text = $"Sell · {item.Info().Resale}";
        }
    }
}
