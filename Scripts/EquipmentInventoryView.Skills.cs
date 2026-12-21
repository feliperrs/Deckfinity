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
    private readonly Label[] _skillDescriptions = new Label[3];
    private Button _skillBack, _equipmentPrestige, _resetSkills;
    private Label _skillCredits, _skillMeta, _skillPoints, _skillBenefits, _skillMessage;
    private ConfirmationDialog _confirmEquipmentPrestige, _confirmSkillReset;
    private Guid _skillEquipmentId, _pendingEquipmentPrestige, _pendingSkillReset;

    private void OpenSkillScreen()
    {
        if (_skillScreen == null) SetupSkillScreen();
        _skillEquipmentId = SelectedItem?.Id ?? Guid.Empty;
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

        PanelAt(12, 65, 294, 431, _skillScreen);
        Text("Equipment", 24, 73, 270, 24, 18, "93e9dc", _skillScreen);
        _skillEquipment = Place(new OptionButton { FitToLongestItem = false, ClipText = true }, 24, 104, 270, 36, _skillScreen);
        _skillEquipment.AddThemeFontSizeOverride("font_size", 13);
        _skillEquipment.ItemSelected += index =>
        {
            if (index < 0 || index >= _skillEquipmentChoices.Count) return;
            _skillEquipmentId = _skillEquipmentChoices[(int)index];
            RenderSkillTree();
        };
        _skillMeta = Text("", 24, 151, 270, 70, 14, "e2edff", _skillScreen);
        _skillPoints = Text("", 24, 226, 270, 74, 14, "ffda85", _skillScreen);
        foreach (var label in new[] { _skillMeta, _skillPoints })
        {
            label.MaxLinesVisible = 4;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            label.MouseFilter = MouseFilterEnum.Pass;
        }
        _skillBenefits = Text("", 24, 305, 270, 47, 13, "93e9dc", _skillScreen);
        _equipmentPrestige = ButtonAt("Prestige", 24, 361, 270, 38, _skillScreen);
        _equipmentPrestige.Pressed += ConfirmEquipmentPrestige;
        _resetSkills = ButtonAt("Reset skills · 5 credits", 24, 407, 270, 38, _skillScreen);
        _resetSkills.Pressed += ConfirmSkillReset;
        Text("1 skill point every 5 levels. Spent points and unlocked sockets survive prestige.",
            24, 452, 270, 40, 12, "aebbc9", _skillScreen);

        foreach (var branch in Enum.GetValues<EquipmentSkillBranch>())
        {
            int column = (int)branch;
            int x = 316 + column * 211;
            PanelAt(x, 65, 205, 431, _skillScreen);
            _skillHeadings[column] = Text(EquipmentSkillTree.BranchName(branch), x + 12, 74, 181, 28, 18, "ffda85", _skillScreen);
            _skillDescriptions[column] = Text("", x + 12, 105, 181, 46, 13, "aebbc9", _skillScreen);
            for (int rank = 1; rank <= EquipmentSkillTree.MaxRank; rank++)
            {
                if (rank > 1) Place(new ColorRect { Color = new Color("91754e"), MouseFilter = MouseFilterEnum.Ignore },
                    x + 101, 153 + (rank - 1) * 66 - 8, 3, 8, _skillScreen);
                int nodeRank = rank;
                var button = ButtonAt("", x + 12, 153 + (rank - 1) * 66, 181, 58, _skillScreen);
                button.Pressed += () => LearnSkill(branch, nodeRank);
                _skillNodes[column, rank - 1] = button;
            }
        }

        _skillMessage = Text("", 20, 506, DemoInventory == null ? 920 : 710, 28, 15, "ffda85", _skillScreen);
        if (DemoInventory != null)
            ButtonAt("Test Equipped Lv.100", 745, 501, 197, 34, _skillScreen).Pressed += DemoSkillLevels;
        _confirmSkillReset = new ConfirmationDialog { Title = "Reset Equipment Skills", OkButtonText = "Reset" };
        _confirmSkillReset.Confirmed += () =>
            Change(inventory => inventory.TryResetEquipmentSkills(_pendingSkillReset), "Skill points returned.");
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
            $"Level {item.Level}/100 · Prestige {item.Prestige}\nPotency ×{EquipmentCatalog.Potency(item):0.###}\nSockets {StoneCatalog.UnlockedSockets(item)}/{StoneCatalog.MaximumSockets(item.Rarity)}";
        _skillPoints.Text = item == null ? "" :
            $"Skill points\nEarned: {EquipmentSkillTree.EarnedPoints(item)} · Spent: {item.Skills.Spent}\nAvailable: {available}";
        _skillMeta.TooltipText = _skillMeta.Text;
        _skillPoints.TooltipText = _skillPoints.Text;
        _skillBenefits.Text = item == null ? "" :
            $"Power: +{item.Skills.Power * 4}% potency\nStone Mastery: +{item.Skills.StoneMastery * 5}%";
        _equipmentPrestige.Disabled = item == null || item.Level != EquipmentProgression.MaxLevel;
        _equipmentPrestige.Text = item == null ? "Prestige" : $"Prestige to P{item.Prestige + 1}";
        _resetSkills.Disabled = item == null || item.Skills.Spent == 0 || _inventory.Credits < EquipmentSkillTree.ResetPrice;
        foreach (var branch in Enum.GetValues<EquipmentSkillBranch>())
        {
            int column = (int)branch;
            int current = item?.Skills.Rank(branch) ?? 0;
            _skillHeadings[column].Text = $"{EquipmentSkillTree.BranchName(branch)}  {current}/5";
            string effect = item == null ? "Select equipment" : EquipmentSkillTree.EffectPerRank(item.Kind, branch);
            _skillDescriptions[column].Text = effect + " per rank";
            for (int rank = 1; rank <= EquipmentSkillTree.MaxRank; rank++)
            {
                var button = _skillNodes[column, rank - 1];
                bool bought = rank <= current;
                bool next = item != null && rank == current + 1;
                bool canBuy = next && available >= rank;
                string state = bought ? rank == EquipmentSkillTree.MaxRank ? "Mastered" : "Learned" : canBuy ? "Learn" : next ? "Not enough points" : "Locked";
                button.Text = $"Rank {rank} · {rank} {(rank == 1 ? "point" : "points")}\n{state}";
                button.Disabled = !canBuy;
                button.TooltipText = $"{effect}. Requires previous rank.";
                ProgressionUi.Skill(button, bought, canBuy, bought && rank == EquipmentSkillTree.MaxRank);
            }
        }
    }

    private void LearnSkill(EquipmentSkillBranch branch, int rank)
    {
        var item = _inventory?.Find(_skillEquipmentId);
        if (item == null || rank != item.Skills.Rank(branch) + 1) return;
        Change(inventory => inventory.TryLearnEquipmentSkill(_skillEquipmentId, branch),
            $"{EquipmentSkillTree.BranchName(branch)} rank {rank} learned.");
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
