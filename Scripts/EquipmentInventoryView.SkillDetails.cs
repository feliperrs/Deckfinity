using Godot;
using System;
using System.Numerics;

public partial class EquipmentInventoryView
{
    private sealed record SkillReceipt(Guid Item, EquipmentSkillBranch Branch, int Rank, BigInteger Before, BigInteger After);

    private EquipmentSkillBranch _focusedSkillBranch;
    private int _focusedSkillRank;
    private SkillReceipt _skillReceipt;
    private Label _skillDetailTitle, _skillDetailStatus, _skillDetailBonus, _skillDetailRequirement, _skillDetailCost;
    private Button _upgradeEquipmentSkill;

    private void SetupEquipmentSkillDetails()
    {
        _skillDetailTitle = Text("", 608, 80, 326, 32, 21, "ffda85", _skillScreen);
        _skillDetailTitle.Name = "EquipmentSkillTitle";
        _skillDetailTitle.AddThemeFontOverride("font", UiTypography.Display);
        _skillDetailStatus = Text("", 608, 119, 326, 24, 14, "e2edff", _skillScreen);
        _skillDetailStatus.Name = "EquipmentSkillStatus";
        PanelAt(608, 156, 326, 112, _skillScreen);
        Text("Bonus", 622, 167, 296, 22, 14, "ffda85", _skillScreen);
        _skillDetailBonus = Text("", 622, 190, 297, 70, 15, "e2edff", _skillScreen);
        _skillDetailBonus.Name = "EquipmentSkillBonus";
        Text("Requirements", 608, 278, 326, 22, 14, "ffda85", _skillScreen);
        _skillDetailRequirement = Text("", 608, 303, 326, 54, 14, "e2edff", _skillScreen);
        _skillDetailRequirement.Name = "EquipmentSkillRequirement";
        _skillDetailCost = Text("", 608, 366, 326, 66, 14, "e2edff", _skillScreen);
        _skillDetailCost.Name = "EquipmentSkillCost";
        _upgradeEquipmentSkill = ButtonAt("Upgrade", 608, 446, 326, 34, _skillScreen);
        _upgradeEquipmentSkill.Name = "UpgradeEquipmentSkill";
        _upgradeEquipmentSkill.Pressed += UpgradeEquipmentSkill;
    }

    private static string RankLabel(int rank) => rank switch
    {
        1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V", _ => ""
    };

    private void SelectEquipmentSkill(EquipmentSkillBranch branch, int rank)
    {
        _focusedSkillBranch = branch;
        _focusedSkillRank = rank;
        _skillReceipt = null;
        RenderSkillTree();
    }

    private void UpgradeEquipmentSkill()
    {
        var item = _inventory?.Find(_skillEquipmentId);
        var branch = _focusedSkillBranch;
        int rank = _focusedSkillRank;
        if (item == null || rank != item.Skills.Rank(branch) + 1) return;
        var before = EquipmentSkillTree.AvailablePoints(item);
        if (before < rank) return;
        if (Change(inventory => inventory.Find(item.Id) == item && inventory.TryLearnEquipmentSkill(item.Id, branch), ""))
        {
            _skillReceipt = new SkillReceipt(item.Id, branch, rank, before,
                EquipmentSkillTree.AvailablePoints(_inventory.Find(item.Id)));
            RenderSkillTree();
            _skillNodes[(int)branch, rank - 1].GrabFocus();
        }
    }

    private void RenderEquipmentSkillDetails(EquipmentItem item)
    {
        var branch = _focusedSkillBranch;
        int rank = _focusedSkillRank;
        string name = EquipmentSkillTree.BranchName(branch);
        _skillDetailTitle.Text = item == null ? "Select Equipment" : $"{name} {RankLabel(rank)}";
        _upgradeEquipmentSkill.Disabled = true;
        _skillDetailStatus.Text = _skillDetailBonus.Text = _skillDetailRequirement.Text = _skillDetailCost.Text = "";
        if (item == null) return;

        int current = item.Skills.Rank(branch);
        var available = EquipmentSkillTree.AvailablePoints(item);
        bool learned = current >= rank;
        bool prerequisiteMet = current >= rank - 1;
        bool canLearn = !learned && prerequisiteMet && available >= rank;
        var receipt = _skillReceipt;
        bool purchased = learned && receipt?.Item == item.Id && receipt.Branch == branch && receipt.Rank == rank;
        _skillDetailStatus.Text = learned ? (purchased ? "Upgrade applied" : "Learned") : canLearn ? "Available" : "Locked";
        _skillDetailStatus.AddThemeColorOverride("font_color", new Color(learned || canLearn ? "a5e3bd" : "ffaba0"));
        var before = item with { Skills = item.Skills.WithRank(branch, rank - 1) };
        var after = item with { Skills = item.Skills.WithRank(branch, rank) };
        _skillDetailBonus.Text = branch switch
        {
            EquipmentSkillBranch.Power => $"Base equipment potency\n{Percent(EquipmentSkillTree.PowerFactor(before))} → {Percent(EquipmentSkillTree.PowerFactor(after))}",
            EquipmentSkillBranch.StoneMastery => $"Socketed stone potency\n{Percent(EquipmentSkillTree.StoneFactor(before))} → {Percent(EquipmentSkillTree.StoneFactor(after))}",
            _ => DescribeSpecializationUpgrade(before, after)
        };
        _skillDetailRequirement.Text = rank == 1 ? "No earlier rank required." :
            $"{name} {RankLabel(rank - 1)} · {(prerequisiteMet ? "Learned" : "Required")}";
        if (!learned && available < rank) _skillDetailRequirement.Text += $"\nNeed {rank - available} more skill point{(rank - available == 1 ? "" : "s")}.";
        string points = rank == 1 ? "skill point" : "skill points";
        _skillDetailCost.Text = purchased ? $"Cost  {rank} {points}\nBalance  {receipt.Before} → {receipt.After}" :
            learned ? $"Rank cost  {rank} {points}\nAvailable  {available}" :
            $"Cost  {rank} {points}\n" + (canLearn ? $"Balance  {available} → {available - rank}" : $"Available  {available}");
        _upgradeEquipmentSkill.Text = learned ? "Learned" : "Upgrade";
        _upgradeEquipmentSkill.Disabled = !canLearn;
    }

    private string DescribeSpecializationUpgrade(EquipmentItem before, EquipmentItem after)
    {
        var slot = _inventory.SlotOf(after.Id) ??
            (after.Kind == EquipmentKind.Weapon ? EquipmentSlot.MainWeapon : (EquipmentSlot)after.Kind);
        var context = new BattleContext(0, DiscardsRemaining: 1, PreviousPlays: 0, PreviousCombination: null,
            PlaysRemaining: 1, HasDiscarded: true);
        var previous = EquipmentSkillTree.AttackSpecialization(before, slot, context, playedCount: 5, scoringCount: 1);
        var next = EquipmentSkillTree.AttackSpecialization(after, slot, context, playedCount: 5, scoringCount: 1);

        static string Show(string bonus, decimal from, decimal to, string when) =>
            $"{bonus}\n{from:0.####} → {to:0.####}\n{when}";

        return after.Kind switch
        {
            EquipmentKind.Head => Show("Hand bonus", previous.HandBonus, next.HandBonus, "On the first attack"),
            EquipmentKind.Eyewear => Show("Card points", previous.CardPoints, next.CardPoints, "Per scoring card"),
            EquipmentKind.RightHand => Show("Multiplier", previous.Multiplier, next.Multiplier, "On five-card plays"),
            EquipmentKind.LeftHand => Show("Hand bonus", previous.HandBonus, next.HandBonus, "After a discard"),
            EquipmentKind.Chest => Show("Hand bonus", previous.HandBonus, next.HandBonus, "On the last play"),
            EquipmentKind.Legs => Show("Card points", previous.CardPoints, next.CardPoints, "With a discard remaining"),
            EquipmentKind.RightFoot => Show("Card points", previous.CardPoints, next.CardPoints, "On five-card plays"),
            EquipmentKind.LeftFoot => Show("Coins", EquipmentSkillTree.VictorySpecialization(before, "Elite"), EquipmentSkillTree.VictorySpecialization(after, "Elite"),
                "On elite or boss victory"),
            EquipmentKind.Weapon => $"Damage bonus\n{previous.DamageBonus * 100:0.###}% → {next.DamageBonus * 100:0.###}%\n" +
                (slot == EquipmentSlot.OffHand ? "First attack · Off-hand at half power" : "On the first attack · Main weapon"),
            EquipmentKind.Shield => $"Shield resistance\n{Percent(EquipmentSkillTree.ShieldSpecialization(before))} → {Percent(EquipmentSkillTree.ShieldSpecialization(after))}\nWhile equipped",
            _ => ""
        };
    }
}
