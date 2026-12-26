using Godot;

public partial class Game
{
    private Panel _shopBag, _battleBag;
    private ConfirmationDialog _sellConsumable;
    private int _saleSlot;
    private int _bagPage;
    private const int BagPageSize = 3;

    private void TurnBag(int direction)
    {
        ClearShopSelection();
        int pages = (_challenge.ConsumableSlots + BagPageSize - 1) / BagPageSize;
        _bagPage = (_bagPage + direction + pages) % pages;
        RefreshConsumables();
    }

    private void ReturnFromEmptyPage()
    {
        if (_bagPage > 0 && _bagPage * BagPageSize >= _challenge.Consumables.Count) _bagPage--;
    }

    private void SetupConsumables()
    {
        _sellConsumable = new ConfirmationDialog { Title = "Sell Consumable", OkButtonText = "Sell" };
        AddChild(_sellConsumable);
        _sellConsumable.Confirmed += () =>
        {
            if (CanManageInventory() && _challenge.TrySellConsumable(_saleSlot))
            {
                ReturnFromEmptyPage();
                RefreshInventoryScreen();
            }
        };
        _shopBag = ShopPanel("Consumables", 719, 6, 222, 140, "09182cdd", "659388");
        Box("Consumables", 458, 50, 248, 140, "111d2fec", "756b9b");
        _battleBag = _battle.GetNode<Panel>("Consumables");
        foreach (var bag in new[] { _shopBag, _battleBag })
        {
            ShopText(bag, "Count", "", 0, 5, (int)bag.Size.X);
            var previous = ActionButton("Previous", "‹", 4, 2, 26, 24, "125766", bag);
            var next = ActionButton("Next", "›", (int)bag.Size.X - 30, 2, 26, 24, "125766", bag);
            previous.AddThemeFontSizeOverride("font_size", 14);
            next.AddThemeFontSizeOverride("font_size", 14);
            previous.Pressed += () => TurnBag(-1);
            next.Pressed += () => TurnBag(1);
            for (int i = 0; i < BagPageSize; i++)
            {
                int local = i;
                int SlotIndex() => _bagPage * BagPageSize + local;
                var card = Place(new Panel(), $"Slot{i}", 9 + i * 105, 30, 99, 85, bag);
                card.AddThemeStyleboxOverride("panel", CardStyle("142c40"));
                ShopText(card, "Title", "", 0, 2, 99, 15);
                var use = ActionButton("Use", "Use", 5, 23, 89, 24, "087759", card);
                var sell = ActionButton("Sell", "Sell", 5, 55, 89, 24, "87384a", card);
                use.AddThemeFontSizeOverride("font_size", 13);
                sell.AddThemeFontSizeOverride("font_size", 13);
                use.Size = sell.Size = new Vector2(89, 24);
                if (bag == _shopBag)
                    EnableShopSelection(card, () =>
                    {
                        if (SlotIndex() < _challenge.Consumables.Count) ToggleShopCard(card, use, sell);
                    });
                use.Pressed += () =>
                {
                    int slot = SlotIndex();
                    if (!CanManageInventory() || slot >= _challenge.Consumables.Count) return;
                    if (_challenge.Consumables[slot].IsEssenceSpell())
                    {
                        ShowEssenceTargets(_challenge.Consumables[slot], slot);
                        return;
                    }
                    var item = _challenge.Consumables[slot];
                    if (item.RequiresChoice())
                    {
                        ShowSpellChoice(item, slot);
                        return;
                    }
                    if (item.IsBattleSpell())
                    {
                        CastBattleSpell(slot);
                        return;
                    }
                    var spell = item.Spell();
                    if (spell is CardSpell modifier && modifier.IsModifier)
                    {
                        if (!_challenge.CanUse(slot, _selectedCards)) return;
                        if (modifier.UsesSource || modifier.Change == CardChange.Reforge)
                        {
                            ShowModifierChoice(slot, modifier);
                            return;
                        }
                    }
                    if (spell is CardSpell upgrade && _selectedCards.Count == 1 &&
                        upgrade.NeedsReplacement(_selectedCards[0]))
                    {
                        ShowReplacement(slot, upgrade, _selectedCards[0]);
                        return;
                    }
                    var previousPlays = _challenge.PlayLimit;
                    var previousDiscards = _challenge.Opponent.DiscardLimit(_challenge.DiscardLimit);
                    if (!_challenge.TryUse(slot, _hand, _selectedCards, _deck)) return;
                    ReturnFromEmptyPage();
                    if (_state == ChallengeState.Playing && item == Consumable.Summon)
                    {
                        RecycleIfEmpty();
                        RefreshArtifactLimits(previousPlays, previousDiscards);
                        return;
                    }
                    if (spell?.Destroys == true) RefillAfterRemoval();
                    else if (spell != null) ShowHand();
                    else RefreshInventoryScreen();
                };
                sell.Pressed += () =>
                {
                    int slot = SlotIndex();
                    if (!CanManageInventory() || slot >= _challenge.Consumables.Count) return;
                    var item = _challenge.Consumables[slot];
                    _saleSlot = slot;
                    _sellConsumable.DialogText = $"Sell {item.DisplayName()} for {_challenge.SalePrice(item.Info().Resale)} coins?";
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
        int pages = (capacity + BagPageSize - 1) / BagPageSize;
        _bagPage = System.Math.Min(_bagPage, pages - 1);
        int start = _bagPage * BagPageSize;
        int visible = System.Math.Min(capacity - start, BagPageSize);
        bag.GetNode<Button>("Previous").Visible = bag.GetNode<Button>("Next").Visible = pages > 1;
        var header = bag.GetNode<Label>("Count");
        header.AddThemeFontSizeOverride("font_size", pages > 1 ? 12 : 15);
        header.Text = $"Consumables   {items.Count} / {capacity}" + (pages > 1 ? $"   ·   {_bagPage + 1}/{pages}" : "");
        for (int i = 0; i < BagPageSize; i++)
        {
            var slot = bag.GetNode<Panel>($"Slot{i}");
            slot.Visible = i < visible;
            if (!slot.Visible) continue;
            var title = slot.GetNode<Label>("Title");
            var use = slot.GetNode<Button>("Use");
            var sell = slot.GetNode<Button>("Sell");
            var bounds = InventoryCardBounds(bag, visible, i);
            slot.Position = bounds.Position;
            slot.Size = bounds.Size;
            title.ClipText = true;
            title.AddThemeFontSizeOverride("font_size", slot.Size.X < 80 ? 13 : 15);
            title.Size = new Vector2(slot.Size.X, 0);
            title.Position = new Vector2(0, (slot.Size.Y - 78) / 2);
            use.Position = new Vector2(5, slot.Size.Y - 60);
            sell.Position = new Vector2(5, slot.Size.Y - 30);
            use.Size = sell.Size = new Vector2(slot.Size.X - 10, 24);
            use.Visible = sell.Visible = !shopping && start + i < items.Count;
            title.Show();
            if (start + i >= items.Count)
            {
                ArtifactCardFace.SetConsumablePreview(slot, null);
                title.Text = "·";
                slot.TooltipText = "";
                continue;
            }
            var item = items[start + i];
            title.Text = item.DisplayName();
            var previewSize = new Vector2((slot.Size.Y - 26) * 0.75f, slot.Size.Y - 26);
            var consumableFace = ArtifactCardFace.SetConsumablePreview(slot, item, _challenge.ConsumableDescription(item),
                bounds: new Rect2(new Vector2((slot.Size.X - previewSize.X) / 2, 0), previewSize),
                progress: _challenge.MagicProgressAt(MagicCardIdentity.Of(item)));
            if (consumableFace != null)
            {
                title.Hide();
                var buttonWidth = (slot.Size.X - 4) / 2;
                use.Size = sell.Size = new Vector2(buttonWidth, 23);
                use.Position = new Vector2(1, slot.Size.Y - 24);
                sell.Position = new Vector2(buttonWidth + 3, slot.Size.Y - 24);
                use.MoveToFront(); sell.MoveToFront();
            }
            var font = title.GetThemeFont("font");
            int size = title.GetThemeFontSize("font_size");
            while (size > 10 && font.GetStringSize(title.Text, fontSize: size).X > slot.Size.X - 2) size--;
            title.AddThemeFontSizeOverride("font_size", size);
            slot.TooltipText = $"{item.DisplayName()}\n{CardRarityCatalog.Label(CardRarityCatalog.Info(item))}\n{_challenge.ConsumableDescription(item)}\n" +
                _challenge.MagicProgressTip(MagicCardIdentity.Of(item));
            use.Disabled = !_challenge.CanUse(start + i, _selectedCards);
            use.TooltipText = use.Disabled ? $"Select valid cards in battle.\n{slot.TooltipText}" : slot.TooltipText;
            use.Text = "Use";
            if (item.IsBattleSpell())
            {
                string block = BattleSpellBlock(item);
                use.Disabled = block != null;
                use.TooltipText = block ?? slot.TooltipText;
            }
            if (item.IsEssenceSpell())
                use.TooltipText = _challenge.EssenceUseBlock(item) ?? item.Info().Description;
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
                    int gain = _challenge.CoinGain(item, target, count: _selectedCards.Count) + _challenge.MerchantCoins();
                    use.Text = $"Use +{gain}";
                    use.TooltipText += $"\nBalance after use: {ScoreMath.ClampCoins((long)_challenge.Coins + gain)} coins";
                }
                else if (item.Spell() == null)
                    use.TooltipText = $"No coins to gain yet.\n{slot.TooltipText}";
            }
            use.AddThemeFontSizeOverride("font_size", visible == 3 && item.IsEconomy() ? 11 : 13);
            sell.Text = $"Sell · {_challenge.SalePrice(item.Info().Resale)}";
            sell.TooltipText = $"Sell {item.DisplayName()} for {_challenge.SalePrice(item.Info().Resale)} coins";
            if (consumableFace != null)
            {
                use.AddThemeFontSizeOverride("font_size", 10);
                sell.AddThemeFontSizeOverride("font_size", 10);
                if (use.GetThemeFont("font").GetStringSize(use.Text, fontSize: 10).X > use.Size.X - 4)
                    use.Text = use.Text.StartsWith("Swap") ? "Swap" : "Use";
                if (sell.GetThemeFont("font").GetStringSize(sell.Text, fontSize: 10).X > sell.Size.X - 4)
                    sell.Text = "Sell";
            }
            else sell.AddThemeFontSizeOverride("font_size", 13);
        }
    }
}
