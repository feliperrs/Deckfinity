using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class EquipmentInventoryView : Control
{
    public event Action Closed;
    public EquipmentItem Offer { get; set; }
    public EquipmentStone StoneOffer { get; set; }
    internal EquipmentInventory DemoInventory { get; set; }

    private EquipmentInventory _inventory;
    private Control _gearContent;
    private Button _stonesButton, _skillsButton;
    private readonly Button[] _slots = new Button[10];
    private readonly List<Guid> _visibleItems = new();
    private OptionButton _slotFilter, _rarityFilter, _sort;
    private ItemList _list;
    private Label _capacity, _credits, _name, _meta, _experience, _stats, _nextStats, _comparison, _offerText, _message;
    private ProgressBar _experienceBar;
    private Button _equip, _offHand, _unequip, _sell, _buy;
    private ConfirmationDialog _confirmSale;
    private Guid _selectedId, _pendingSale;
    private EquipmentSlot _targetSlot;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(960, 540);
        _gearContent = new Control { Size = new Vector2(960, 540) };
        AddChild(_gearContent);
        Place(new ColorRect { Color = new Color("071427") }, 0, 0, 960, 540);
        Text(DemoInventory == null ? "Equipment" : "Equipment Demo", 20, 13, 300, 41, 29, "ffda85");
        _capacity = Text("", 325, 22, 260, 26, 16);
        _credits = Text("", 615, 22, 207, 26, 16, "ffda85");
        var back = ButtonAt("Back (Esc)", 835, 12, 110, 40);
        back.Pressed += Close;

        PanelAt(12, 65, 278, 431);
        PanelAt(300, 65, 321, 431);
        PanelAt(631, 65, 317, 431);
        Text("Equipped", 25, 72, 250, 24, 18, "93e9dc");
        _skillsButton = ButtonAt("Skills", 106, 69, 70, 27);
        _skillsButton.Pressed += OpenSkillScreen;
        _stonesButton = ButtonAt("Stones", 180, 69, 98, 27);
        _stonesButton.Pressed += OpenStoneScreen;
        foreach (var slot in Enum.GetValues<EquipmentSlot>())
        {
            var button = ButtonAt("", 24, 100 + (int)slot * 38, 254, 34);
            button.Pressed += () => SelectSlot(slot);
            _slots[(int)slot] = button;
        }
        Text("Off-Hand: weapon at 50% or shield at full power.", 24, 480, 254, 16, 10, "aebbc9");

        _slotFilter = Place(new OptionButton(), 310, 76, 148, 32);
        _slotFilter.AddItem("All slots");
        foreach (var slot in Enum.GetValues<EquipmentSlot>()) _slotFilter.AddItem(EquipmentCatalog.SlotName(slot));
        _rarityFilter = Place(new OptionButton(), 463, 76, 148, 32);
        _rarityFilter.AddItem("All rarities");
        foreach (var rarity in Enum.GetValues<EquipmentRarity>()) _rarityFilter.AddItem(rarity.ToString());
        _sort = Place(new OptionButton(), 310, 113, 301, 32);
        foreach (string order in new[] { "Rarity: high to low", "Level: high to low", "Prestige: high to low", "Potency: high to low" })
            _sort.AddItem(order);
        _slotFilter.ItemSelected += _ => Refresh();
        _rarityFilter.ItemSelected += _ => Refresh();
        _sort.ItemSelected += _ => Refresh();
        _list = Place(new ItemList(), 310, 151, 301, 333);
        _list.AddThemeFontSizeOverride("font_size", 14);
        _list.ItemSelected += index => SelectItem(_visibleItems[(int)index]);

        _name = Text("Select an equipment item", 643, 72, 294, 27, 20, "ffda85");
        _meta = Text("", 643, 102, 294, 20, 13, "aebbc9");
        _experience = Text("", 643, 123, 294, 18, 13, "93e9dc");
        _experienceBar = Place(new ProgressBar { ShowPercentage = false, MaxValue = 1 }, 643, 142, 294, 12);
        _experienceBar.AddThemeStyleboxOverride("background", Skin("132439", "38516b"));
        _experienceBar.AddThemeStyleboxOverride("fill", Skin("3db18d", "93e9dc"));
        _stats = Text("", 643, 157, 294, 48, 13, "e2edff");
        _nextStats = Text("", 643, 207, 294, 48, 13, "ffda85");
        _comparison = Text("", 643, 257, 294, 48, 13, "93e9dc");
        foreach (var detail in new[] { _stats, _nextStats, _comparison })
        {
            detail.MaxLinesVisible = 3;
            detail.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            detail.MouseFilter = MouseFilterEnum.Pass;
        }
        _equip = ButtonAt("Equip", 643, 306, 142, 35);
        _offHand = ButtonAt("Equip Off-Hand", 792, 306, 145, 35);
        _equip.Pressed += () => EquipSelected(SelectedItem?.Kind == EquipmentKind.Weapon ? EquipmentSlot.MainWeapon : _targetSlot);
        _offHand.Pressed += () => EquipSelected(EquipmentSlot.OffHand);
        _unequip = ButtonAt("Unequip", 643, 347, 142, 35);
        _unequip.Pressed += () =>
        {
            if (_inventory?.SlotOf(_selectedId) is EquipmentSlot slot)
                Change(inventory => inventory.TryUnequip(slot), "Equipment unequipped.");
        };
        _sell = ButtonAt("Sell", 792, 347, 145, 35);
        _sell.Pressed += ConfirmSale;
        _offerText = Text("", 643, 391, 294, 50, 13, "ffda85");
        _buy = ButtonAt("Buy equipment", 643, 446, 294, 38);
        _buy.Pressed += () =>
        {
            if (Offer != null) Change(inventory => inventory.TryPurchase(Offer), "Equipment purchased.");
        };
        _message = Text("", 20, 506, DemoInventory == null ? 920 : 710, 28, 15, "ffda85");
        if (DemoInventory != null)
            ButtonAt("Test Victory (+200 XP)", 745, 501, 197, 34).Pressed += DemoVictory;
        _confirmSale = new ConfirmationDialog { Title = "Sell Equipment", OkButtonText = "Sell" };
        _confirmSale.Confirmed += () =>
        {
            if (Change(inventory => inventory.TrySell(_pendingSale), "Equipment sold for permanent credits."))
            {
                _selectedId = Guid.Empty;
                Refresh();
            }
        };
        AddChild(_confirmSale);

        try
        {
            _inventory = DemoInventory ?? EquipmentStore.Load();
            Refresh();
            if (DemoInventory != null)
            {
                _message.Text = "Demo inventory · sample items only. Changes reset on exit.";
                if (_inventory.At(EquipmentSlot.MainWeapon) is EquipmentItem weapon)
                    SelectItem(weapon.Id);
                Refresh();
            }
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _message.Text = "Could not load equipment inventory.";
            Refresh();
        }
        back.GrabFocus();
    }

    private EquipmentItem SelectedItem => _inventory?.Find(_selectedId);

    private T Place<T>(T child, int x, int y, int width, int height, Control parent = null) where T : Control
    {
        child.Position = new Vector2(x, y);
        child.Size = new Vector2(width, height);
        (parent ?? _gearContent).AddChild(child);
        return child;
    }

    private static StyleBoxFlat Skin(string fill, string border)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(fill), BorderColor = new Color(border),
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6,
            CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6
        };
        style.SetBorderWidthAll(2);
        return style;
    }

    private void PanelAt(int x, int y, int width, int height, Control parent = null)
    {
        var panel = Place(new Panel(), x, y, width, height, parent);
        panel.AddThemeStyleboxOverride("panel", Skin("0d1d32", "38516b"));
    }

    private Label Text(string value, int x, int y, int width, int height, int fontSize, string color = "e2edff",
        Control parent = null)
    {
        var label = Place(new Label
        {
            Text = value, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore
        }, x, y, width, height, parent);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", new Color(color));
        return label;
    }

    private Button ButtonAt(string text, int x, int y, int width, int height, Control parent = null)
    {
        var button = Place(new Button { Text = text, ClipText = true }, x, y, width, height, parent);
        button.AddThemeFontSizeOverride("font_size", 14);
        button.AddThemeStyleboxOverride("normal", Skin("13374b", "668798"));
        button.AddThemeStyleboxOverride("hover", Skin("1d5365", "ffda85"));
        button.AddThemeStyleboxOverride("pressed", Skin("102c3c", "ffda85"));
        button.AddThemeStyleboxOverride("disabled", Skin("172637", "35495c"));
        return button;
    }

    private void SelectSlot(EquipmentSlot slot)
    {
        _targetSlot = slot;
        _selectedId = _inventory?.At(slot)?.Id ?? Guid.Empty;
        _slotFilter.Select((int)slot + 1);
        Refresh();
    }

    private void SelectItem(Guid id)
    {
        _selectedId = id;
        var item = SelectedItem;
        if (item == null) return;
        if (!EquipmentCatalog.Fits(item.Kind, _targetSlot))
            _targetSlot = item.Kind == EquipmentKind.Weapon ? EquipmentSlot.MainWeapon :
                item.Kind == EquipmentKind.Shield ? EquipmentSlot.OffHand : (EquipmentSlot)item.Kind;
        RenderDetails();
    }

    private void EquipSelected(EquipmentSlot slot)
    {
        if (Change(inventory => inventory.TryEquip(_selectedId, slot), $"Equipped to {EquipmentCatalog.SlotName(slot)}."))
        {
            _targetSlot = slot;
            Refresh();
        }
    }

    private void ConfirmSale()
    {
        var item = SelectedItem;
        if (item == null) return;
        _pendingSale = item.Id;
        _confirmSale.DialogText = $"Sell {EquipmentCatalog.Name(item)} for {EquipmentCatalog.Resale(item.Rarity)} Equipment Credits?";
        int sockets = _inventory.SocketsFor(item.Id).Length;
        if (sockets > 0) _confirmSale.DialogText += $"\nAll {sockets} socketed stones will return to your inventory.";
        _confirmSale.PopupCentered();
    }

    private bool Change(Func<EquipmentInventory, bool> action, string success)
    {
        try
        {
            bool changed;
            if (DemoInventory != null)
                changed = action(DemoInventory);
            else
            {
                changed = EquipmentStore.Update(action, out var inventory);
                _inventory = inventory;
            }
            _message.Text = (DemoInventory != null ? "Demo · " : "") +
                (changed ? success : "Equipment action unavailable.");
            Refresh();
            return changed;
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _message.Text = "Could not save equipment. Your previous inventory was retained.";
            if (_stoneScreen?.Visible == true) _stoneMessage.Text = _message.Text;
            if (_skillScreen?.Visible == true) _skillMessage.Text = _message.Text;
            return false;
        }
    }

    private void Refresh()
    {
        _capacity.Text = $"Inventory  {_inventory?.Items.Count ?? 0} / {EquipmentInventory.Capacity}";
        _credits.Text = $"Equipment Credits  {_inventory?.Credits ?? 0}";
        foreach (var slot in Enum.GetValues<EquipmentSlot>())
        {
            var item = _inventory?.At(slot);
            var button = _slots[(int)slot];
            button.Text = $"{EquipmentCatalog.SlotName(slot)}  ·  {(item == null ? "Empty" : $"{EquipmentCatalog.Name(item)} Lv.{item.Level}")}";
            button.TooltipText = item == null ? "" : $"{EquipmentCatalog.Name(item)} · Level {item.Level}\n" +
                EquipmentCatalog.Describe(EquipmentCatalog.Stats(item, slot, _inventory.SocketsFor(item.Id)));
            button.AddThemeColorOverride("font_color", new Color(item == null ? "aebbc9" : EquipmentCatalog.Color(item.Rarity)));
        }
        _visibleItems.Clear();
        _list.Clear();
        if (_inventory != null)
        {
            IEnumerable<EquipmentItem> items = _inventory.Items;
            if (_slotFilter.Selected > 0) items = items.Where(item => EquipmentCatalog.Fits(item.Kind, (EquipmentSlot)(_slotFilter.Selected - 1)));
            if (_rarityFilter.Selected > 0) items = items.Where(item => (int)item.Rarity == _rarityFilter.Selected - 1);
            var ordered = _sort.Selected switch
            {
                1 => items.OrderByDescending(item => item.Level).ThenByDescending(item => item.Rarity),
                2 => items.OrderByDescending(item => item.Prestige).ThenByDescending(item => item.Rarity),
                3 => items.OrderByDescending(EquipmentCatalog.Potency),
                _ => items.OrderByDescending(item => item.Rarity)
            };
            foreach (var item in ordered.ThenBy(item => item.Kind).ThenBy(item => item.Id))
            {
                string badge = _inventory.SlotOf(item.Id) is EquipmentSlot slot ? $" [{EquipmentCatalog.SlotName(slot)}]" : "";
                int index = _list.AddItem($"{EquipmentCatalog.Name(item)}  Lv.{item.Level}{badge}");
                _list.SetItemCustomFgColor(index, new Color(EquipmentCatalog.Color(item.Rarity)));
                _visibleItems.Add(item.Id);
                if (item.Id == _selectedId) _list.Select(index);
            }
        }
        if (!_visibleItems.Contains(_selectedId)) _selectedId = Guid.Empty;
        RenderDetails();
        if (_stoneScreen?.Visible == true) RefreshStoneScreen();
        if (_skillScreen?.Visible == true) RefreshSkillScreen();
    }

    private void RenderDetails()
    {
        var item = SelectedItem;
        bool valid = item != null;
        _name.Text = valid ? EquipmentCatalog.Name(item) : "Select an equipment item";
        _name.AddThemeColorOverride("font_color", new Color(valid ? EquipmentCatalog.Color(item.Rarity) : "ffda85"));
        _meta.Text = valid ? $"Lv.{item.Level} · P{item.Prestige} · ×{EquipmentCatalog.Potency(item):0.###}" : "";
        int required = valid ? EquipmentProgression.RequiredExperience(item.Level) : 0;
        _experience.Text = !valid ? "" : required == 0 ? "MAX LEVEL · 100" :
            $"XP {item.Experience}/{required} · {required - item.Experience} to next";
        _experienceBar.Visible = valid;
        _experienceBar.MaxValue = Math.Max(1, required);
        _experienceBar.Value = valid ? required == 0 ? 1 : item.Experience : 0;
        var sockets = valid ? _inventory.SocketsFor(item.Id) : Array.Empty<SocketedStone>();
        _stats.Text = valid ? $"Sockets {sockets.Length}/{StoneCatalog.UnlockedSockets(item)} · SP {EquipmentSkillTree.AvailablePoints(item)}\n" +
            EquipmentCatalog.Describe(EquipmentCatalog.Stats(item, _targetSlot, sockets)) : "";
        _nextStats.Text = !valid ? "" : required == 0 ?
            $"Prestige P{item.Prestige + 1} · Lv. 1\n" +
            EquipmentCatalog.Describe(EquipmentCatalog.Stats(EquipmentProgression.Prestige(item), _targetSlot, sockets)) :
            $"Next level ({item.Level + 1})\n" +
            EquipmentCatalog.Describe(EquipmentCatalog.Stats(item with { Level = item.Level + 1, Experience = 0 }, _targetSlot, sockets));
        var current = _inventory?.At(_targetSlot);
        _comparison.Text = valid ? $"{EquipmentCatalog.SlotName(_targetSlot)} · {(current == null ? "Empty" : $"{EquipmentCatalog.Name(current)} Lv.{current.Level}")}" +
            (current == null ? "" : $"\n{EquipmentCatalog.Describe(EquipmentCatalog.Stats(current, _targetSlot, _inventory.SocketsFor(current.Id)))}") : "";
        _stats.TooltipText = _stats.Text;
        _nextStats.TooltipText = _nextStats.Text;
        _comparison.TooltipText = _comparison.Text;
        _equip.Text = valid && item.Kind == EquipmentKind.Weapon ? "Equip Main" : "Equip";
        _equip.Disabled = !valid;
        _offHand.Visible = valid && item.Kind == EquipmentKind.Weapon;
        _offHand.Disabled = !valid;
        _unequip.Disabled = !valid || !_inventory.SlotOf(_selectedId).HasValue;
        _sell.Disabled = !valid;
        _sell.Text = valid ? $"Sell · {EquipmentCatalog.Resale(item.Rarity)} credits" : "Sell";
        _offerText.Visible = Offer != null;
        _buy.Visible = Offer != null;
        if (Offer != null)
        {
            bool sold = _inventory?.Claimed.Contains(Offer.Id) == true;
            int price = EquipmentCatalog.Price(Offer.Rarity);
            var slot = Offer.Kind == EquipmentKind.Weapon ? EquipmentSlot.MainWeapon :
                Offer.Kind == EquipmentKind.Shield ? EquipmentSlot.OffHand : (EquipmentSlot)Offer.Kind;
            string stats = EquipmentCatalog.Describe(EquipmentCatalog.Stats(Offer, slot));
            _offerText.Text = $"Shop · {EquipmentCatalog.Name(Offer)} · {price} credits\n{stats.Replace("\n", " · ")}";
            _buy.Text = sold ? "Purchased" : "Buy equipment";
            _buy.Disabled = _inventory == null || sold || _inventory.Items.Count >= EquipmentInventory.Capacity || _inventory.Credits < price;
            _buy.TooltipText = $"{EquipmentCatalog.Name(Offer)}\n{stats}\nPrice: {price} Equipment Credits";
        }
    }

    private void DemoVictory()
    {
        var receiptId = Guid.NewGuid();
        if (Change(inventory => inventory.TryAwardExperience(receiptId, inventory.Snapshot(), 200), "Test victory recorded."))
        {
            var gains = DemoInventory.ExperienceClaims[receiptId].Gains;
            _message.Text = $"Demo · {gains.Count(gain => gain.AppliedExperience > 0)} items earned XP · " +
                $"{gains.Count(gain => gain.LeveledUp)} items leveled up.";
        }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (Visible && !_confirmSale.Visible && _confirmStoneSale?.Visible != true &&
            _confirmStonePrestige?.Visible != true && _confirmEquipmentPrestige?.Visible != true &&
            _confirmSkillReset?.Visible != true && input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            if (_stoneScreen?.Visible == true) CloseStoneScreen();
            else if (_skillScreen?.Visible == true) CloseSkillScreen();
            else Close();
        }
    }

    private void Close() => Closed?.Invoke();
}
