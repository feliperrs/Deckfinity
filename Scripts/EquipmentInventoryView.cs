using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class EquipmentInventoryView : Control
{
    public event Action Closed;
    public EquipmentItem Offer { get; set; }
    public EquipmentStone StoneOffer { get; set; }
    public bool InitialStones { get; set; }
    public event Action<bool> StoneScreenChanged;
    internal EquipmentInventory DemoInventory { get; set; }

    private EquipmentInventory _inventory;
    private Control _gearContent;
    private Button _stonesButton, _skillsButton;
    private readonly Button[] _slots = new Button[10];
    private readonly List<Guid> _visibleItems = new();
    private OptionButton _slotFilter, _rarityFilter, _sort, _levelFilter, _prestigeFilter;
    private LineEdit _search;
    private GridContainer _list;
    private Label _totals;
    private ButtonGroup _itemGroup;
    private const int InventoryPageSize = 6;
    private int _equipmentPage;
    private Label _equipmentPageLabel;
    private Button _equipmentPrevious, _equipmentNext, _prestigeEquipment;
    private Label _capacity, _credits, _name, _meta, _experience, _stats, _nextStats, _comparison, _offerText, _message;
    private ProgressBar _experienceBar;
    private Button _equip, _offHand, _unequip, _sell, _buy;
    private ConfirmationDialog _confirmSale;
    private Guid _selectedId, _pendingSale;
    private EquipmentSlot _targetSlot;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(960, 540);
        Theme = ProgressionUi.Theme();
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
        Text("Loadout", 25, 72, 85, 24, 18, "93e9dc");
        _skillsButton = ButtonAt("Skills", 106, 69, 70, 27);
        _skillsButton.Pressed += OpenSkillScreen;
        _stonesButton = ButtonAt("Stones", 180, 69, 98, 27);
        _stonesButton.Pressed += OpenStoneScreen;
        var mannequin = Place(new Control { MouseFilter = MouseFilterEnum.Ignore }, 116, 100, 70, 274);
        mannequin.Draw += () =>
        {
            var color = new Color("536174");
            var rim = new Color("ac9270");
            mannequin.DrawCircle(new Vector2(35, 24), 16, color);
            mannequin.DrawArc(new Vector2(35, 24), 16, 0, Mathf.Tau, 32, rim, 1.5f, true);
            mannequin.DrawColoredPolygon(new Vector2[] { new(17, 46), new(53, 46), new(61, 79), new(50, 130), new(20, 130), new(9, 79) }, color);
            mannequin.DrawLine(new Vector2(15, 53), new Vector2(4, 117), rim, 5, true);
            mannequin.DrawLine(new Vector2(55, 53), new Vector2(66, 117), rim, 5, true);
            mannequin.DrawLine(new Vector2(25, 132), new Vector2(19, 219), color, 14, true);
            mannequin.DrawLine(new Vector2(45, 132), new Vector2(51, 219), color, 14, true);
            mannequin.DrawLine(new Vector2(19, 219), new Vector2(10, 230), rim, 7, true);
            mannequin.DrawLine(new Vector2(51, 219), new Vector2(60, 230), rim, 7, true);
        };
        var left = new[] { EquipmentSlot.Head, EquipmentSlot.LeftHand, EquipmentSlot.Chest, EquipmentSlot.LeftFoot, EquipmentSlot.MainWeapon };
        var right = new[] { EquipmentSlot.Eyewear, EquipmentSlot.RightHand, EquipmentSlot.Legs, EquipmentSlot.RightFoot, EquipmentSlot.OffHand };
        foreach (var side in new[] { left, right })
        for (int row = 0; row < side.Length; row++)
        {
            var slot = side[row];
            var button = ButtonAt("", side == left ? 22 : 184, 102 + row * 54, 95, 49);
            button.AddThemeFontSizeOverride("font_size", 10);
            button.Pressed += () => SelectSlot(slot);
            _slots[(int)slot] = button;
        }
        Text("Total equipment bonuses", 24, 375, 254, 22, 14, "ffda85");
        _totals = Text("", 24, 400, 254, 67, 12, "c0d8e7");
        _totals.MouseFilter = MouseFilterEnum.Stop;
        _totals.MaxLinesVisible = 4;
        _totals.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        Text("Off-Hand: ½ weapon or full shield", 24, 475, 254, 16, 11, "aebbc9");

        _slotFilter = Place(new OptionButton(), 310, 76, 148, 32);
        _slotFilter.AddItem("All slots");
        foreach (var slot in Enum.GetValues<EquipmentSlot>()) _slotFilter.AddItem(EquipmentCatalog.SlotName(slot));
        _rarityFilter = Place(new OptionButton(), 463, 76, 148, 32);
        _rarityFilter.AddItem("All rarities");
        foreach (var rarity in Enum.GetValues<EquipmentRarity>()) _rarityFilter.AddItem(rarity.ToString());
        _search = Place(new LineEdit { Name = "EquipmentSearch", PlaceholderText = "Search equipment", ClearButtonEnabled = true }, 310, 112, 301, 30);
        _levelFilter = Place(new OptionButton { FitToLongestItem = false }, 310, 146, 148, 29);
        _prestigeFilter = Place(new OptionButton { FitToLongestItem = false }, 463, 146, 148, 29);
        ProgressionUi.AddLevelOptions(_levelFilter);
        ProgressionUi.AddPrestigeOptions(_prestigeFilter);
        _sort = Place(new OptionButton(), 310, 179, 301, 30);
        foreach (string order in new[] { "Rarity: high to low", "Level: high to low", "Prestige: high to low", "Potency: high to low", "Value: high to low" })
            _sort.AddItem(order);
        void Filter() { _equipmentPage = 0; Refresh(); }
        _slotFilter.ItemSelected += _ => Filter();
        _rarityFilter.ItemSelected += _ => Filter();
        _levelFilter.ItemSelected += _ => Filter();
        _prestigeFilter.ItemSelected += _ => Filter();
        _search.TextChanged += _ => Filter();
        _sort.ItemSelected += _ => Filter();
        _list = BuildInventoryGrid(310, 214, 301, 246, _gearContent);
        _list.Name = "EquipmentTiles";
        _equipmentPrevious = ButtonAt("‹", 310, 465, 44, 24);
        _equipmentNext = ButtonAt("›", 567, 465, 44, 24);
        _equipmentPrevious.Name = "EquipmentPreviousPage";
        _equipmentNext.Name = "EquipmentNextPage";
        _equipmentPageLabel = Text("", 357, 468, 207, 20, 12, "aebbc9");
        _equipmentPageLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _equipmentPrevious.Pressed += () => { _equipmentPage--; _selectedId = Guid.Empty; Refresh(); };
        _equipmentNext.Pressed += () => { _equipmentPage++; _selectedId = Guid.Empty; Refresh(); };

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
        _prestigeEquipment = ButtonAt("Prestige", 643, 386, 294, 32);
        _prestigeEquipment.Pressed += () => { _skillEquipmentId = _selectedId; ConfirmEquipmentPrestige(); };
        _offerText = Text("", 643, 422, 294, 32, 12, "ffda85");
        _offerText.MaxLinesVisible = 2;
        _offerText.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _buy = ButtonAt("Buy equipment", 643, 457, 294, 28);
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
        SetupEquipmentPrestigeDialog();

        try
        {
            _inventory = DemoInventory ?? EquipmentStore.Load();
            Refresh(revealSelected: true);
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
        if (InitialStones) OpenStoneScreen();
    }

    private GridContainer BuildInventoryGrid(int x, int y, int width, int height, Control parent)
    {
        var scroll = Place(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }, x, y, width, height, parent);
        var grid = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 5);
        grid.AddThemeConstantOverride("v_separation", 5);
        scroll.AddChild(grid);
        return grid;
    }

    private static void ClearGrid(GridContainer grid)
    {
        foreach (Node child in grid.GetChildren()) { grid.RemoveChild(child); child.QueueFree(); }
    }

    private static Button InventoryTile(GridContainer grid, ButtonGroup group, string text, string tooltip, string color,
        bool selected, Action pressed, int experience, int required)
    {
        var button = new Button { Text = text, TooltipText = tooltip, ButtonGroup = group, ToggleMode = true,
            ClipText = true, CustomMinimumSize = new Vector2(0, 78), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        button.AddThemeFontSizeOverride("font_size", 11);
        ProgressionUi.Tile(button, color);
        button.Pressed += pressed;
        grid.AddChild(button);
        button.SetPressedNoSignal(selected);
        var xp = new ProgressBar { ShowPercentage = false, MouseFilter = MouseFilterEnum.Ignore,
            MaxValue = Math.Max(1, required), Value = required == 0 ? 1 : experience,
            AnchorLeft = 0, AnchorRight = 1, AnchorTop = 1, AnchorBottom = 1,
            OffsetLeft = 7, OffsetRight = -7, OffsetTop = -7, OffsetBottom = -3 };
        xp.AddThemeStyleboxOverride("background", ProgressionUi.Panel("101827", "465467", 0));
        xp.AddThemeStyleboxOverride("fill", ProgressionUi.Panel("398d78", "80cdb5", 0));
        button.AddChild(xp);
        return button;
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
        _rarityFilter.Select(0);
        _levelFilter.Select(0);
        _prestigeFilter.Select(0);
        _search.Text = "";
        Refresh(revealSelected: true);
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
            Refresh(revealSelected: true);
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

    private void Refresh(bool revealSelected = false)
    {
        _capacity.Text = $"Inventory  {_inventory?.Items.Count ?? 0} / {EquipmentInventory.Capacity}";
        _credits.Text = $"Equipment Credits  {_inventory?.Credits ?? 0}";
        foreach (var slot in Enum.GetValues<EquipmentSlot>())
        {
            var item = _inventory?.At(slot);
            var button = _slots[(int)slot];
            button.Text = $"{EquipmentCatalog.SlotName(slot)}\n{(item == null ? "Empty" : $"{item.Rarity}\nLv.{item.Level} · P{ProgressionUi.Compact(item.Prestige)}")}";
            button.TooltipText = item == null ? "Empty · Select to filter inventory" : $"{EquipmentCatalog.Name(item)} · Level {item.Level} · Prestige {item.Prestige}\n" +
                EquipmentCatalog.Describe(EquipmentCatalog.Stats(item, slot, _inventory.SocketsFor(item.Id)));
            button.AddThemeColorOverride("font_color", new Color(item == null ? "aebbc9" : EquipmentCatalog.Color(item.Rarity)));
            ProgressionUi.Tile(button, item == null ? "596577" : EquipmentCatalog.Color(item.Rarity));
        }
        var total = _inventory?.Snapshot().Stats ?? default;
        _totals.Text = $"Points +{total.CardPoints:0.##} · Hand +{total.HandBonus:0.##}\nMult +{total.Multiplier:0.##} · Damage +{total.DamageBonus:P0}\nPlays +{total.Plays} · Discards +{total.Discards}\nResistance +{total.ShieldResistance:P0} · Hand size +{total.HandSize}";
        _totals.TooltipText = EquipmentCatalog.Describe(total);
        _visibleItems.Clear();
        ClearGrid(_list);
        _itemGroup = new ButtonGroup();
        if (_inventory != null)
        {
            IEnumerable<EquipmentItem> items = _inventory.Items;
            if (_slotFilter.Selected > 0) items = items.Where(item => EquipmentCatalog.Fits(item.Kind, (EquipmentSlot)(_slotFilter.Selected - 1)));
            if (_rarityFilter.Selected > 0) items = items.Where(item => (int)item.Rarity == _rarityFilter.Selected - 1);
            items = items.Where(item => ProgressionUi.LevelMatches(_levelFilter.Selected, item.Level) && ProgressionUi.PrestigeMatches(_prestigeFilter.Selected, item.Prestige) &&
                EquipmentCatalog.Name(item).Contains(_search.Text.Trim(), StringComparison.OrdinalIgnoreCase));
            var ordered = _sort.Selected switch
            {
                1 => items.OrderByDescending(item => item.Level).ThenByDescending(item => item.Rarity),
                2 => items.OrderByDescending(item => item.Prestige).ThenByDescending(item => item.Rarity),
                3 => items.OrderByDescending(EquipmentCatalog.Potency),
                4 => items.OrderByDescending(item => EquipmentCatalog.Resale(item.Rarity)),
                _ => items.OrderByDescending(item => item.Rarity)
            };
            var entries = ordered.ThenBy(item => item.Kind).ThenBy(item => item.Id).ToArray();
            _visibleItems.AddRange(entries.Select(item => item.Id));
            int pages = Math.Max(1, (entries.Length + InventoryPageSize - 1) / InventoryPageSize);
            if (revealSelected && _visibleItems.Contains(_selectedId)) _equipmentPage = _visibleItems.IndexOf(_selectedId) / InventoryPageSize;
            _equipmentPage = Math.Clamp(_equipmentPage, 0, pages - 1);
            foreach (var item in entries.Skip(_equipmentPage * InventoryPageSize).Take(InventoryPageSize))
            {
                string badge = _inventory.SlotOf(item.Id) is EquipmentSlot slot ? $" [{EquipmentCatalog.SlotName(slot)}]" : "";
                string socketCount = $"Stones {_inventory.SocketsFor(item.Id).Length}/{StoneCatalog.UnlockedSockets(item)}";
                string kindName = EquipmentCatalog.Name(item)[(item.Rarity.ToString().Length + 1)..];
                InventoryTile(_list, _itemGroup, $"{item.Rarity}\n{kindName}\nLv.{item.Level} · P{ProgressionUi.Compact(item.Prestige)}\n{socketCount}{(_inventory.SlotOf(item.Id).HasValue ? " · Equipped" : "")}",
                    $"{EquipmentCatalog.Name(item)} · Lv.{item.Level} · Prestige {item.Prestige}{badge}\n{socketCount}", EquipmentCatalog.Color(item.Rarity), item.Id == _selectedId, () => SelectItem(item.Id),
                    item.Experience, EquipmentProgression.RequiredExperience(item.Level));
            }
        }
        int pageCount = Math.Max(1, (_visibleItems.Count + InventoryPageSize - 1) / InventoryPageSize);
        _equipmentPageLabel.Text = $"{_visibleItems.Count} items · Page {_equipmentPage + 1}/{pageCount}";
        _equipmentPrevious.Disabled = _equipmentPage == 0;
        _equipmentNext.Disabled = _equipmentPage >= pageCount - 1;
        if (_visibleItems.Count == 0) _list.AddChild(new Label { Text = "No matching equipment", SizeFlagsHorizontal = SizeFlags.ExpandFill });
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
        _meta.Text = valid ? $"Lv.{item.Level} · P{ProgressionUi.Compact(item.Prestige)} · ×{EquipmentCatalog.Potency(item):0.###}" : "";
        _meta.ClipText = true;
        _meta.MouseFilter = MouseFilterEnum.Stop;
        _meta.TooltipText = valid ? $"Level {item.Level} · Prestige {item.Prestige} · ×{EquipmentCatalog.Potency(item):0.###}" : "";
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
        if (valid)
        {
            var previous = current == null ? default : EquipmentCatalog.Stats(current, _targetSlot, _inventory.SocketsFor(current.Id));
            var proposed = EquipmentCatalog.Stats(item, _targetSlot, sockets);
            string difference = DescribeStatChange(previous, proposed);
            _comparison.Text = $"{EquipmentCatalog.SlotName(_targetSlot)} · {difference}";
            _comparison.TooltipText += $"\nAfter: {EquipmentCatalog.Describe(proposed)}\nChange: {difference}";
            if (item.Kind == EquipmentKind.Weapon)
            {
                var main = _inventory.At(EquipmentSlot.MainWeapon);
                var off = _inventory.At(EquipmentSlot.OffHand);
                var mainBefore = main == null ? default : EquipmentCatalog.Stats(main, EquipmentSlot.MainWeapon, _inventory.SocketsFor(main.Id));
                var offBefore = off == null ? default : EquipmentCatalog.Stats(off, EquipmentSlot.OffHand, _inventory.SocketsFor(off.Id));
                string mainChange = DescribeStatChange(mainBefore, EquipmentCatalog.Stats(item, EquipmentSlot.MainWeapon, sockets));
                string offChange = DescribeStatChange(offBefore, EquipmentCatalog.Stats(item, EquipmentSlot.OffHand, sockets));
                _comparison.Text = $"Main: {mainChange}\nOff-Hand: {offChange}";
                _comparison.TooltipText += $"\nMain Weapon: {mainChange}\nOff-Hand: {offChange}";
            }
        }
        _equip.Text = valid && item.Kind == EquipmentKind.Weapon ? "Equip Main" : "Equip";
        _equip.Disabled = !valid;
        _offHand.Visible = valid && item.Kind == EquipmentKind.Weapon;
        _offHand.Disabled = !valid;
        _unequip.Disabled = !valid || !_inventory.SlotOf(_selectedId).HasValue;
        _sell.Disabled = !valid;
        _sell.Text = valid ? $"Sell · {EquipmentCatalog.Resale(item.Rarity)} credits" : "Sell";
        _prestigeEquipment.Disabled = !valid || item.Level != EquipmentProgression.MaxLevel;
        _prestigeEquipment.Text = valid ? $"Prestige to P{ProgressionUi.Compact(item.Prestige + 1)}" : "Prestige";
        _prestigeEquipment.TooltipText = valid ? $"Level 100 required. Next prestige: {item.Prestige + 1}. Skills and sockets retained." : "Select equipment.";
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

    private static string DescribeStatChange(EquipmentStats before, EquipmentStats after)
    {
        var values = new List<string>();
        void Add(decimal from, decimal to, string label, bool percentage = false)
        {
            decimal change = to - from;
            if (change != 0) values.Add($"{(change > 0 ? "+" : "")}{(percentage ? change.ToString("P2") : change.ToString("0.##"))} {label}");
        }
        Add(before.CardPoints, after.CardPoints, "points"); Add(before.HandBonus, after.HandBonus, "hand bonus");
        Add(before.Multiplier, after.Multiplier, "mult"); Add(before.DiscardBonus, after.DiscardBonus, "discard bonus");
        Add(before.Plays, after.Plays, "plays"); Add(before.Discards, after.Discards, "discards");
        Add(before.HandSize, after.HandSize, "hand size"); Add(before.VictoryCoins, after.VictoryCoins, "coins");
        Add(before.DamageBonus, after.DamageBonus, "damage", true); Add(before.ShieldResistance, after.ShieldResistance, "resistance", true);
        return values.Count == 0 ? "No attribute change" : string.Join(" · ", values);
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
