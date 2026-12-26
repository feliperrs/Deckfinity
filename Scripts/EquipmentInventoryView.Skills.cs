using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class EquipmentInventoryView
{
    private Control _skillScreen;
    private OptionButton _skillEquipment;
    private readonly List<Guid> _skillEquipmentChoices = new();
    private readonly Button[,] _skillNodes = new Button[3, EquipmentSkillTree.MaxRank];
    private readonly Label[] _skillHeadings = new Label[3];
    private Button _skillBack, _equipmentPrestige, _resetSkills;
    private Label _skillCredits, _skillMeta, _skillPoints, _skillMessage;
    private ConfirmationDialog _confirmEquipmentPrestige, _confirmSkillReset;
    private Guid _skillEquipmentId, _pendingEquipmentPrestige, _pendingSkillReset;

    private void OpenSkillScreen()
    {
        if (_skillScreen == null) SetupSkillScreen();
        _skillEquipmentId = SelectedItem?.Id ?? Guid.Empty;
        SelectEquipmentSkill(EquipmentSkillBranch.StoneMastery, 1);
        _gearContent.Hide();
        _skillScreen.Show();
        RefreshSkillScreen();
        _skillBack.GrabFocus();
    }

    private void CloseSkillScreen()
    {
        _skillScreen.Hide();
        _gearContent.Show();
        if (_inventory?.Find(_skillEquipmentId) != null)
        {
            _slotFilter.Select(0);
            _rarityFilter.Select(0);
            _levelFilter.Select(0);
            _prestigeFilter.Select(0);
            _search.Text = "";
            SelectItem(_skillEquipmentId);
        }
        Refresh(revealSelected: true);
        _skillsButton.GrabFocus();
    }

    private void SetupSkillScreen()
    {
        _skillScreen = new Control { Size = new Vector2(960, 540), Visible = false };
        AddChild(_skillScreen);
        Place(new ColorRect { Color = new Color("071427") }, 0, 0, 960, 540, _skillScreen);
        Text("Equipment Skills", 20, 13, 330, 41, 27, "ffda85", _skillScreen);
        _skillCredits = Text("", 563, 22, 235, 26, 15, "ffda85", _skillScreen);
        _skillBack = ButtonAt("Back to Equipment", 801, 12, 144, 40, _skillScreen);
        _skillBack.Pressed += CloseSkillScreen;

        PanelAt(12, 65, 572, 431, _skillScreen);
        PanelAt(594, 65, 354, 431, _skillScreen);
        _skillEquipment = Place(new OptionButton { Name = "SkillEquipment", FitToLongestItem = false, ClipText = true }, 25, 79, 303, 36, _skillScreen);
        _skillEquipment.AddThemeFontSizeOverride("font_size", 14);
        _skillEquipment.ItemSelected += index =>
        {
            if (index < 0 || index >= _skillEquipmentChoices.Count) return;
            _skillEquipmentId = _skillEquipmentChoices[(int)index];
            _skillReceipt = null;
            RenderSkillTree();
        };
        _skillPoints = Text("", 344, 83, 226, 33, 16, "ffda85", _skillScreen);
        _skillPoints.Name = "EquipmentSkillPoints";
        _skillMeta = Text("", 25, 122, 545, 24, 13, "aec2d5", _skillScreen);
        foreach (var label in new[] { _skillMeta, _skillPoints })
        {
            label.ClipText = true;
            label.MouseFilter = MouseFilterEnum.Pass;
        }

        var branches = new[] { EquipmentSkillBranch.Power, EquipmentSkillBranch.StoneMastery, EquipmentSkillBranch.Specialization };
        for (int row = 0; row < branches.Length; row++)
        {
            var branch = branches[row];
            int y = 156 + row * 94;
            _skillHeadings[(int)branch] = Text(EquipmentSkillTree.BranchName(branch), 25, y, 545, 22, 15, "e2edff", _skillScreen);
            for (int rank = 1; rank <= EquipmentSkillTree.MaxRank; rank++)
            {
                int x = 25 + (rank - 1) * 110;
                if (rank > 1)
                    Place(new ColorRect { Color = new Color("526278"), MouseFilter = MouseFilterEnum.Ignore },
                        x - 8, y + 48, 8, 2, _skillScreen);
                int nodeRank = rank;
                var button = ButtonAt("", x, y + 25, 102, 49, _skillScreen);
                button.Name = $"{branch}Rank{rank}";
                button.AddThemeFontSizeOverride("font_size", 12);
                button.Pressed += () => SelectEquipmentSkill(branch, nodeRank);
                _skillNodes[(int)branch, rank - 1] = button;
            }
        }

        _equipmentPrestige = ButtonAt("Prestige", 25, 446, 205, 34, _skillScreen);
        _equipmentPrestige.Pressed += ConfirmEquipmentPrestige;
        _resetSkills = ButtonAt($"Reset · {EquipmentSkillTree.ResetPrice} credits", 239, 446, 205, 34, _skillScreen);
        _resetSkills.Pressed += ConfirmSkillReset;
        SetupEquipmentSkillDetails();

        _skillMessage = Text("", 20, 506, DemoInventory == null ? 920 : 710, 28, 15, "ffda85", _skillScreen);
        if (DemoInventory != null)
            ButtonAt("Test Equipped Lv.100", 745, 501, 197, 34, _skillScreen).Pressed += DemoSkillLevels;
        _confirmSkillReset = new ConfirmationDialog { Title = "Reset Equipment Skills", OkButtonText = "Reset" };
        _confirmSkillReset.Confirmed += () =>
        {
            _skillReceipt = null;
            Change(inventory => inventory.TryResetEquipmentSkills(_pendingSkillReset), "Skill points returned.");
        };
        AddChild(_confirmSkillReset);
    }

    private void SetupEquipmentPrestigeDialog()
    {
        _confirmEquipmentPrestige = new ConfirmationDialog { Title = "Prestige Equipment", OkButtonText = "Prestige" };
        _confirmEquipmentPrestige.Confirmed += () =>
            Change(inventory => inventory.TryPrestigeEquipment(_pendingEquipmentPrestige), "Equipment prestiged. Skills and sockets retained.");
        AddChild(_confirmEquipmentPrestige);
    }

    private void RefreshSkillScreen()
    {
        _skillCredits.Text = $"Equipment Credits  {_inventory?.Credits ?? 0}";
        _skillMessage.Text = _message.Text;
        _skillEquipment.Clear();
        _skillEquipmentChoices.Clear();
        if (_inventory != null)
            foreach (var item in _inventory.Items.OrderByDescending(item => _inventory.SlotOf(item.Id).HasValue)
                .ThenByDescending(item => item.Rarity).ThenBy(item => item.Kind).ThenBy(item => item.Id))
            {
                _skillEquipmentChoices.Add(item.Id);
                _skillEquipment.AddItem($"{EquipmentCatalog.Name(item)} Lv.{item.Level} P{item.Prestige}");
            }
        if (!_skillEquipmentChoices.Contains(_skillEquipmentId)) _skillEquipmentId = _skillEquipmentChoices.FirstOrDefault();
        int index = _skillEquipmentChoices.IndexOf(_skillEquipmentId);
        _skillEquipment.Disabled = index < 0;
        if (index >= 0) _skillEquipment.Select(index);
        RenderSkillTree();
    }

    private void RenderSkillTree()
    {
        var item = _inventory?.Find(_skillEquipmentId);
        var available = item == null ? System.Numerics.BigInteger.Zero : EquipmentSkillTree.AvailablePoints(item);
        _skillMeta.Text = item == null ? "No equipment available" :
            $"Level {item.Level}/100  ·  Prestige {ProgressionUi.Compact(item.Prestige)}  ·  Potency ×{EquipmentCatalog.Potency(item):0.###}";
        _skillPoints.Text = item == null ? "" : $"{ProgressionUi.Compact(available)} skill points available";
        _skillMeta.TooltipText = _skillMeta.Text;
        _skillPoints.TooltipText = item == null ? "" :
            $"Earned: {EquipmentSkillTree.EarnedPoints(item)} · Spent: {item.Skills.Spent} · Available: {available}. Earn 1 point every 5 levels.";
        _equipmentPrestige.Disabled = item == null || item.Level != EquipmentProgression.MaxLevel;
        _equipmentPrestige.Text = item == null ? "Prestige" : $"Prestige to P{item.Prestige + 1}";
        _resetSkills.Disabled = item == null || item.Skills.Spent == 0 || _inventory.Credits < EquipmentSkillTree.ResetPrice;
        foreach (var branch in Enum.GetValues<EquipmentSkillBranch>())
        {
            int column = (int)branch;
            int current = item?.Skills.Rank(branch) ?? 0;
            _skillHeadings[column].Text = $"{EquipmentSkillTree.BranchName(branch)}  {current}/5";
            for (int rank = 1; rank <= EquipmentSkillTree.MaxRank; rank++)
            {
                var button = _skillNodes[column, rank - 1];
                bool bought = rank <= current;
                bool canBuy = item != null && rank == current + 1 && available >= rank;
                button.Text = $"{RankLabel(rank)}\n{(bought ? "Learned" : canBuy ? "Available" : "Locked")}";
                button.Disabled = item == null;
                button.TooltipText = item == null ? "Select equipment" : $"{EquipmentSkillTree.BranchName(branch)} {RankLabel(rank)}";
                bool selected = _focusedSkillBranch == branch && _focusedSkillRank == rank;
                string fill = selected ? "293e51" : bought ? "233e35" : canBuy ? "254238" : "1a2636";
                string border = selected ? "dcb67e" : bought || canBuy ? "70a796" : "485568";
                button.AddThemeStyleboxOverride("normal", Skin(fill, border));
                button.AddThemeColorOverride("font_color", new Color(selected ? "ffdfac" : bought || canBuy ? "bae4d1" : "aab9ca"));
            }
        }
        RenderEquipmentSkillDetails(item);
    }

    private void ConfirmEquipmentPrestige()
    {
        var item = _inventory?.Find(_skillEquipmentId);
        if (item == null || item.Level != EquipmentProgression.MaxLevel) return;
        _pendingEquipmentPrestige = item.Id;
        _confirmEquipmentPrestige.DialogText = $"Prestige {EquipmentCatalog.Name(item)} to P{item.Prestige + 1}?\n" +
            "Level and XP reset to 1 and 0. Gain 10% permanent base potency. Skills, points, stones and unlocked sockets remain.";
        _confirmEquipmentPrestige.PopupCentered();
    }

    private void ConfirmSkillReset()
    {
        var item = _inventory?.Find(_skillEquipmentId);
        if (item == null || item.Skills.Spent == 0) return;
        _pendingSkillReset = item.Id;
        _confirmSkillReset.DialogText = $"Return all {item.Skills.Spent} skill points for {EquipmentSkillTree.ResetPrice} Equipment Credits?";
        _confirmSkillReset.PopupCentered();
    }

    private void DemoSkillLevels()
    {
        var receiptId = Guid.NewGuid();
        Change(inventory => inventory.TryAwardExperience(receiptId, inventory.Snapshot(), 29205),
            "Demo gear reached maximum level.");
    }
}
