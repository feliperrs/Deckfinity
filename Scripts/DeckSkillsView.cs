using System;
using Godot;

public partial class DeckSkillsView : VBoxContainer
{
    public DeckKind Kind { get; set; }
    public bool Demo { get; set; }
    public event Action Closed;

    private EquipmentInventory _profile;
    private Label _summary, _status;
    private Button _reset;
    private ConfirmationDialog _confirmation;
    private readonly Button[,] _nodes = new Button[5, DeckSkillTree.MaxRank];

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(920, 0);
        AddThemeConstantOverride("separation", 8);
        var heading = new Label { Text = Demo ? "Deck Skills Demo (Test)" : "Deck Skills", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 28);
        AddChild(heading);
        _summary = new Label { HorizontalAlignment = HorizontalAlignment.Center, ClipText = true };
        AddChild(_summary);

        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 8);
        AddChild(columns);
        foreach (var branch in Enum.GetValues<DeckSkillBranch>())
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            column.AddThemeConstantOverride("separation", 4);
            columns.AddChild(column);
            var title = new Label { Text = branch.ToString(), HorizontalAlignment = HorizontalAlignment.Center };
            title.AddThemeFontSizeOverride("font_size", 18);
            column.AddChild(title);
            for (int rank = 1; rank <= DeckSkillTree.MaxRank; rank++)
            {
                int selectedRank = rank;
                var button = new Button { CustomMinimumSize = new Vector2(0, 50), ClipText = true };
                button.AddThemeFontSizeOverride("font_size", 12);
                button.Pressed += () => Learn(branch, selectedRank);
                _nodes[(int)branch, rank - 1] = button;
                column.AddChild(button);
            }
        }

        _status = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        AddChild(_status);
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(actions);
        _reset = new Button { Text = "Reset Skills · 5 Credits", CustomMinimumSize = new Vector2(220, 40) };
        _reset.Pressed += () => _confirmation.PopupCentered();
        actions.AddChild(_reset);
        var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(130, 40) };
        back.Pressed += () => Closed?.Invoke();
        actions.AddChild(back);
        _confirmation = new ConfirmationDialog { Title = "Reset Deck Skills", DialogText = "Spend 5 Equipment Credits and return all invested skill points?" };
        _confirmation.Confirmed += () => Change(profile => profile.TryResetDeckSkills(Kind), "All skill points returned.");
        AddChild(_confirmation);

        try
        {
            _profile = Demo ? CreateDemoProfile() : EquipmentStore.Load();
            Refresh();
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not load deck skills. Return and try again.";
            _reset.Disabled = true;
            foreach (var button in _nodes) button.Disabled = true;
        }
        back.GrabFocus();
    }

    public static EquipmentInventory CreateDemoProfile()
    {
        var profile = new EquipmentInventory();
        profile.TryAwardDeckExperience(Guid.NewGuid(), DeckKind.Standard, 58410);
        for (int i = 0; i < 5; i++)
        {
            var stone = new EquipmentStone(Guid.NewGuid(), StoneKind.Quartz);
            profile.TryGrantStone(stone);
            profile.TrySellStone(stone.Id);
        }
        return profile;
    }

    private void Learn(DeckSkillBranch branch, int rank)
    {
        Change(profile => profile.DeckAt(Kind).Skills.Rank(branch) == rank - 1 &&
            profile.TryLearnDeckSkill(Kind, branch), $"{branch} {rank} learned.");
    }

    private void Change(Func<EquipmentInventory, bool> change, string success)
    {
        try
        {
            bool changed = Demo ? change(_profile) : EquipmentStore.Update(change, out _profile);
            Refresh();
            _status.Text = changed ? success : "Requirements are no longer met.";
        }
        catch (Exception error)
        {
            GD.PushError(error.Message);
            _status.Text = "Could not save deck skills. Try again.";
        }
    }

    private void Refresh()
    {
        var deck = _profile.DeckAt(Kind);
        _summary.Text = $"{deck.Name} · Lv. {deck.Level} · P{deck.Prestige} · Points: {deck.AvailableSkillPoints} available / {deck.Skills.Spent} invested · Credits: {_profile.Credits}";
        _summary.TooltipText = _summary.Text;
        _status.Text = Demo ? "Isolated test profile. Changes are discarded on exit." : "Learned skills apply at the next encounter. Redistribute between runs.";
        foreach (var branch in Enum.GetValues<DeckSkillBranch>())
        {
            int learned = deck.Skills.Rank(branch);
            for (int rank = 1; rank <= DeckSkillTree.MaxRank; rank++)
            {
                var button = _nodes[(int)branch, rank - 1];
                bool acquired = rank <= learned;
                bool available = rank == learned + 1 && DeckSkillTree.CanLearn(deck, branch);
                string effect = DeckSkillTree.Effect(branch, rank);
                string status = acquired ? "Learned" : available ? $"Learn · {rank} pt" : $"Locked · {rank} pt";
                string displayEffect = effect.Replace(" after discard", "\nafter discard");
                button.Text = $"{rank}. {displayEffect}\n{status}";
                button.TooltipText = $"{branch} {rank}: {effect}\n{status}" + (rank > 1 ? $"\nRequires {branch} {rank - 1}" : "");
                button.Disabled = !available;
                button.Modulate = acquired ? new Color("9be5bd") : Colors.White;
            }
        }
        _reset.Disabled = deck.Skills.Spent == 0 || _profile.Credits < DeckSkillTree.ResetPrice;
    }
}
