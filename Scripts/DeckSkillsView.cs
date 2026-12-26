using System;
using System.Numerics;
using Godot;

public partial class DeckSkillsView : VBoxContainer
{
    public DeckKind Kind { get; set; }
    public bool Demo { get; set; }
    public bool AllowDeckSelection { get; set; }
    public event Action Closed;

    private EquipmentInventory _profile;
    private Label _summary, _status, _bonuses;
    private Label _xp;
    private ProgressBar _xpBar;
    private OptionButton _deckSelector;
    private Button _reset, _prestige, _testExperience;
    private ConfirmationDialog _confirmation, _prestigeConfirmation;
    private DeckProgress _pendingPrestige;
    private readonly Button[,] _nodes = new Button[5, DeckSkillTree.MaxRank];

    private readonly Label[] _branchLabels = new Label[5];
    private DeckSkillBranch _selectedBranch;
    private int _selectedRank = 1;
    private Label _detailTitle, _detailStatus, _detailBonus, _detailRequirements, _detailCost;
    private Button _upgrade;
    private (DeckKind Kind, DeckSkillBranch Branch, int Rank, BigInteger Before, BigInteger After)? _purchase;

    public override void _Ready()
    {
        CustomMinimumSize = new Godot.Vector2(920, 0);
        Theme = ProgressionUi.Theme();
        AddThemeConstantOverride("separation", 8);
        var heading = new Label { Text = Demo ? "Deck Skills Demo (Test)" : "Deck Skills", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 28);
        heading.AddThemeFontOverride("font", UiTypography.Display);
        AddChild(heading);
        if (AllowDeckSelection)
        {
            _deckSelector = new OptionButton { CustomMinimumSize = new Godot.Vector2(270, 30), SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
            foreach (var kind in DeckCatalog.Kinds) _deckSelector.AddItem(DeckCatalog.Info(kind).Name, (int)kind);
            _deckSelector.Select((int)Kind);
            _deckSelector.ItemSelected += index => { Kind = (DeckKind)_deckSelector.GetItemId((int)index); _purchase = null; if (_profile != null) Refresh(); };
            AddChild(_deckSelector);
        }
        _summary = new Label { HorizontalAlignment = HorizontalAlignment.Center, ClipText = true };
        AddChild(_summary);
        _bonuses = new Label { HorizontalAlignment = HorizontalAlignment.Center, ClipText = true };
        AddChild(_bonuses);
        _xp = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        AddChild(_xp);
        _xpBar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Godot.Vector2(0, 12) };
        AddChild(_xpBar);

        var content = new HBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        AddChild(content);
        var tree = AddSkillPanel(content, 574);
        foreach (var branch in Enum.GetValues<DeckSkillBranch>())
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 5);
            tree.AddChild(row);
            var title = new Label { CustomMinimumSize = new Godot.Vector2(106, 0), VerticalAlignment = VerticalAlignment.Center };
            title.AddThemeFontSizeOverride("font_size", 13);
            _branchLabels[(int)branch] = title;
            row.AddChild(title);
            for (int rank = 1; rank <= DeckSkillTree.MaxRank; rank++)
            {
                int selectedRank = rank;
                var button = new Button
                {
                    Name = $"{branch}Rank{rank}", CustomMinimumSize = new Godot.Vector2(0, 44),
                    SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true
                };
                button.AddThemeFontSizeOverride("font_size", 12);
                button.Pressed += () => SelectRank(branch, selectedRank);
                _nodes[(int)branch, rank - 1] = button;
                row.AddChild(button);
            }
        }
        var detail = AddSkillPanel(content, 328);
        _detailTitle = DetailLabel(detail, "DeckSkillTitle", 21, "ffda85");
        _detailTitle.AddThemeFontOverride("font", UiTypography.Display);
        _detailStatus = DetailLabel(detail, "DeckSkillState", 13, "b9c8d6");
        detail.AddChild(new HSeparator());
        _detailBonus = DetailLabel(detail, "DeckSkillBonus", 15, "e2edff");
        _detailBonus.CustomMinimumSize = new Godot.Vector2(0, 62);
        _detailRequirements = DetailLabel(detail, "DeckSkillRequirements", 13, "c1d1df");
        _detailRequirements.CustomMinimumSize = new Godot.Vector2(0, 42);
        _detailCost = DetailLabel(detail, "DeckSkillCost", 13, "ffda85");
        _detailCost.CustomMinimumSize = new Godot.Vector2(0, 41);
        _upgrade = new Button { Name = "UpgradeDeckSkill", Text = "Upgrade", Disabled = true };
        _upgrade.Pressed += UpgradeRank;
        detail.AddChild(_upgrade);

        _status = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        AddChild(_status);
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(actions);
        _reset = new Button { Text = "Reset Skills · 5 Credits", CustomMinimumSize = new Godot.Vector2(220, 40) };
        _reset.Pressed += () => _confirmation.PopupCentered();
        actions.AddChild(_reset);
        _prestige = new Button { Text = "Prestige", CustomMinimumSize = new Godot.Vector2(140, 40) };
        _prestige.Pressed += ConfirmPrestige;
        actions.AddChild(_prestige);
        if (Demo)
        {
            _testExperience = new Button { Text = "Test Level 100", CustomMinimumSize = new Godot.Vector2(180, 40) };
            _testExperience.Pressed += () => Change(profile => profile.TryAwardDeckExperience(Guid.NewGuid(), Kind, 58410), "Test deck reached level 100.");
            actions.AddChild(_testExperience);
        }
        var back = new Button { Text = "Back", CustomMinimumSize = new Godot.Vector2(130, 40) };
        back.Pressed += () => Closed?.Invoke();
        actions.AddChild(back);
        _confirmation = new ConfirmationDialog { Title = "Reset Deck Skills", DialogText = "Spend 5 Equipment Credits and return all invested skill points?" };
        _confirmation.Confirmed += () => { _purchase = null; Change(profile => profile.TryResetDeckSkills(Kind), "All skill points returned."); };
        AddChild(_confirmation);
        _prestigeConfirmation = new ConfirmationDialog { Title = "Prestige Deck", DialogAutowrap = true };
        _prestigeConfirmation.Confirmed += () => Change(profile => profile.DeckAt(Kind) == _pendingPrestige &&
            profile.TryPrestigeDeck(Kind), "Deck prestiged. Skills and points retained.");
        AddChild(_prestigeConfirmation);

        try
        {
            _profile = Demo ? CreateDemoProfile(Kind) : EquipmentStore.Load();
            Refresh();
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not load deck skills. Return and try again.";
            _reset.Disabled = true;
            _prestige.Disabled = true;
            if (_testExperience != null) _testExperience.Disabled = true;
            foreach (var button in _nodes) button.Disabled = true;
        }
        back.GrabFocus();
    }

    public static EquipmentInventory CreateDemoProfile() => CreateDemoProfile(DeckKind.Standard);

    public static EquipmentInventory CreateDemoProfile(DeckKind kind)
    {
        var profile = new EquipmentInventory();
        profile.UnlockedDecks.Add(kind);
        profile.TryAwardDeckExperience(Guid.NewGuid(), kind, 58410);
        for (int i = 0; i < 5; i++)
        {
            var stone = new EquipmentStone(Guid.NewGuid(), StoneKind.Quartz);
            profile.TryGrantStone(stone);
            profile.TrySellStone(stone.Id);
        }
        return profile;
    }

    private static VBoxContainer AddSkillPanel(Control parent, int width)
    {
        var panel = new PanelContainer { CustomMinimumSize = new Godot.Vector2(width, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var skin = ProgressionUi.Panel("192638", "46596a");
        skin.ContentMarginLeft = skin.ContentMarginRight = 10;
        skin.ContentMarginTop = skin.ContentMarginBottom = 8;
        panel.AddThemeStyleboxOverride("panel", skin);
        parent.AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 4);
        panel.AddChild(column);
        return column;
    }

    private static Label DetailLabel(Control parent, string name, int size, string color)
    {
        var label = new Label { Name = name, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        parent.AddChild(label);
        return label;
    }

    private static string Roman(int rank) => rank switch
    {
        1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V", _ => ""
    };

    private void SelectRank(DeckSkillBranch branch, int rank)
    {
        if (_selectedRank != rank || _selectedBranch != branch) _purchase = null;
        _selectedBranch = branch;
        _selectedRank = rank;
        Refresh();
    }

    private void UpgradeRank()
    {
        DeckKind kind = Kind;
        var deck = _profile.DeckAt(kind);
        var branch = _selectedBranch;
        int rank = _selectedRank;
        if (!_profile.IsDeckUnlocked(kind) || rank != DeckSkillTree.NextCost(deck, branch) ||
            !DeckSkillTree.CanLearn(deck, branch)) return;
        if (Change(profile => profile.DeckAt(kind) == deck && profile.TryLearnDeckSkill(kind, branch), ""))
        {
            _purchase = (kind, branch, rank, deck.AvailableSkillPoints, _profile.DeckAt(kind).AvailableSkillPoints);
            RenderRankDetails(_profile.DeckAt(kind), unlocked: true);
            _nodes[(int)branch, rank - 1].GrabFocus();
        }
    }

    private void RenderRankDetails(DeckProgress deck, bool unlocked)
    {
        var branch = _selectedBranch;
        int rank = _selectedRank;
        int current = deck.Skills.Rank(branch);
        var points = deck.AvailableSkillPoints;
        bool acquired = rank <= current;
        bool prerequisite = current >= rank - 1;
        bool available = unlocked && !acquired && prerequisite && points >= rank;
        bool purchased = acquired && _purchase is { } purchase && purchase.Kind == Kind && purchase.Branch == branch && purchase.Rank == rank;
        _detailTitle.Text = $"{branch} {Roman(rank)}";
        _detailStatus.Text = acquired ? (purchased ? "Upgrade applied" : "Learned") : available ? "Available" : "Locked";
        _detailStatus.AddThemeColorOverride("font_color", new Color(acquired || available ? "a4ddba" : "ffb6a5"));
        _detailBonus.Text = BonusPreview(deck.Skills, branch, rank);
        _detailRequirements.Text = !unlocked ? DeckCatalog.Info(Kind).Requirement : rank == 1 ? "No earlier rank required." :
            $"Requires {branch} {Roman(rank - 1)} · {(prerequisite ? "Learned" : "Missing")}";
        if (unlocked && !acquired && points < rank)
            _detailRequirements.Text += $"\nNeed {rank - points} more skill {(rank - points == 1 ? "point" : "points")}.";
        string balance = purchased ? $"{_purchase.Value.Before} → {_purchase.Value.After}" :
            available ? $"{points} → {points - rank}" : $"{points} available";
        _detailCost.Text = $"Cost  {rank} skill {(rank == 1 ? "point" : "points")}\nBalance  {balance}";
        _upgrade.Text = acquired ? "Learned" : "Upgrade";
        _upgrade.Disabled = !available;
    }

    private static string BonusPreview(DeckSkillRanks ranks, DeckSkillBranch branch, int rank)
    {
        var before = ranks.WithRank(branch, rank - 1);
        var after = ranks.WithRank(branch, rank);
        string Compare(string label, Func<DeckSkillRanks, decimal> get, string unit = "", string condition = "")
        {
            string values = $"+{get(before):0.##}{unit} → +{get(after):0.##}{unit}";
            return $"{label}\n{values}" + (condition.Length == 0 ? "" : $"\n{condition}");
        }

        return (branch, rank) switch
        {
            (DeckSkillBranch.Power, 1) => Compare("Card Points", skills => DeckSkillTree.CardPoints(skills, discarded: false)),
            (DeckSkillBranch.Power, 2) => Compare("Hand Bonus", skills => DeckSkillTree.HandBonus(skills)),
            (DeckSkillBranch.Power, 3) => Compare("Multiplier", DeckSkillTree.Multiplier),
            (DeckSkillBranch.Power, _) => Compare("Damage bonus", skills => DeckSkillTree.DamageBonus(skills, discarded: false) * 100, "%"),
            (DeckSkillBranch.Endurance, 1 or 2) => Compare("Enemy penalty resistance", skills => DeckSkillTree.Resistance(skills) * 100, "%"),
            (DeckSkillBranch.Endurance, 3) => Compare("Hand size", skills => DeckSkillTree.HandSize(skills)),
            (DeckSkillBranch.Endurance, _) => Compare("Plays", skills => DeckSkillTree.Plays(skills)),
            (DeckSkillBranch.Mastery, 1 or 3) => Compare("Discards", skills => DeckSkillTree.Discards(skills)),
            (DeckSkillBranch.Mastery, 2) => Compare("Card Points", skills => DeckSkillTree.CardPoints(skills, discarded: true),
                condition: "After a discard"),
            (DeckSkillBranch.Mastery, 4) => Compare("Hand size", skills => DeckSkillTree.HandSize(skills)),
            (DeckSkillBranch.Mastery, _) => Compare("Damage bonus", skills => DeckSkillTree.DamageBonus(skills, discarded: true) * 100,
                "%", "After a discard"),
            (DeckSkillBranch.Fortune, <= 3) => Compare(
                rank == 1 ? "Coins per victory" : rank == 2 ? "Coins per elite victory" : "Coins per boss victory",
                skills => DeckSkillTree.VictoryCoins(skills, rank == 1 ? "Normal" : rank == 2 ? "Elite" : "Boss")),
            (DeckSkillBranch.Fortune, 4) => Compare("Reroll discount in coins", skills => DeckSkillTree.RerollDiscount(skills),
                condition: "Price cannot go below zero."),
            (DeckSkillBranch.Fortune, _) => Compare("Victory coins", skills => DeckSkillTree.VictoryCoinBonus(skills, 100), "%",
                "Applied to the victory reward."),
            (DeckSkillBranch.Progression, 2) => Compare("Equipment XP", skills => DeckSkillTree.EquipmentExperience(skills, 100) - 100, "%"),
            (DeckSkillBranch.Progression, 3) => Compare("Stone XP", skills => DeckSkillTree.StoneExperience(skills, 100) - 100, "%"),
            _ => Compare("Deck XP", skills => DeckSkillTree.DeckExperience(skills, 100) - 100, "%")
        };
    }

    private void ConfirmPrestige()
    {
        _pendingPrestige = _profile.DeckAt(Kind);
        if (_pendingPrestige.Level != DeckProgression.MaxLevel) return;
        _prestigeConfirmation.DialogText = DeckProgression.PrestigePreview(_pendingPrestige);
        _prestigeConfirmation.PopupCentered(new Vector2I(620, 250));
    }

    private bool Change(Func<EquipmentInventory, bool> change, string success)
    {
        try
        {
            bool changed = Demo ? change(_profile) : EquipmentStore.Update(change, out _profile);
            Refresh();
            if (!changed) _status.Text = "Requirements are no longer met.";
            else if (success.Length > 0) _status.Text = success;
            return changed;
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not save deck progression. Try again.";
            return false;
        }
    }

    private void Refresh()
    {
        var deck = _profile.DeckAt(Kind);
        bool unlocked = _profile.IsDeckUnlocked(Kind);
        if (_deckSelector != null)
            foreach (var kind in DeckCatalog.Kinds)
            {
                int index = _deckSelector.GetItemIndex((int)kind);
                _deckSelector.SetItemText(index, DeckCatalog.Info(kind).Name + (_profile.IsDeckUnlocked(kind) ? "" : " · Locked"));
                _deckSelector.SetItemTooltip(index, DeckCatalog.Info(kind).Requirement);
            }
        int required = DeckProgression.RequiredExperience(deck.Level);
        _xp.Text = required == 0 ? "Max level · Prestige available" : $"XP {deck.Experience}/{required} · {required - deck.Experience} to next";
        _xpBar.MaxValue = Math.Max(1, required);
        _xpBar.Value = required == 0 ? 1 : deck.Experience;
        _summary.Text = $"{deck.Name} · Lv. {deck.Level} · P{deck.Prestige} · Points: {deck.AvailableSkillPoints} available / {deck.Skills.Spent} invested · Credits: {_profile.Credits}";
        _summary.TooltipText = _summary.Text;
        _bonuses.Text = $"Score bonus {deck.ScoreBonusDisplay} · Permanent {deck.PrestigeBonusDisplay} · Next prestige {deck.NextPrestigeBonusDisplay}";
        _bonuses.TooltipText = _bonuses.Text;
        _status.Text = Demo ? "Isolated test profile. Changes are discarded on exit." : !unlocked ? $"Locked · {DeckCatalog.Info(Kind).Requirement}" : "Learned skills apply at the next encounter. Redistribute between runs.";
        foreach (var branch in Enum.GetValues<DeckSkillBranch>())
        {
            int learned = deck.Skills.Rank(branch);
            for (int rank = 1; rank <= DeckSkillTree.MaxRank; rank++)
            {
                var button = _nodes[(int)branch, rank - 1];
                bool acquired = rank <= learned;
                bool available = unlocked && rank == learned + 1 && DeckSkillTree.CanLearn(deck, branch);
                bool selected = branch == _selectedBranch && rank == _selectedRank;
                button.Text = $"{Roman(rank)}\n{(acquired ? "Learned" : available ? "Available" : "Locked")}";
                button.TooltipText = $"{branch} {Roman(rank)} · {DeckSkillTree.Effect(branch, rank)}";
                button.AddThemeStyleboxOverride("normal", ProgressionUi.Panel(selected ? "293e51" :
                    acquired ? "233e35" : available ? "254238" : "1a2636",
                    selected ? "dcb67e" : acquired || available ? "70a796" : "485568"));
                button.AddThemeColorOverride("font_color", new Color(selected ? "ffdfac" : acquired || available ? "bae4d1" : "aab9ca"));
            }
            _branchLabels[(int)branch].Text = $"{branch} {learned}/5";
        }
        RenderRankDetails(deck, unlocked);
        _reset.Disabled = !unlocked || deck.Skills.Spent == 0 || _profile.Credits < DeckSkillTree.ResetPrice;
        _prestige.Disabled = !unlocked || deck.Level != DeckProgression.MaxLevel;
        _prestige.TooltipText = DeckProgression.PrestigePreview(deck) + (_prestige.Disabled ? "\nRequires level 100." : "");
        if (_testExperience != null) _testExperience.Disabled = deck.Level == DeckProgression.MaxLevel;
    }
}
