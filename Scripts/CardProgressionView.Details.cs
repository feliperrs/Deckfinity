using Godot;
using System.Numerics;

public partial class CardProgressionView
{
    private CardIdentity? _selectedCard;
    private CardProgress _prestigeBefore, _prestigeAfter;
    private Label _cardName, _cardExperience, _cardPoints, _comparisonTitle, _beforeCaption, _projection;
    private ProgressBar _cardExperienceBar;
    private Button _cardPrestige;
    private readonly Label[] _before = new Label[7];
    private readonly Label[] _after = new Label[7];

    private void SetupCardDetails(Control parent)
    {
        var details = AddCardPanel(parent, 0);
        _cardName = CardLine(details, "CardDetailName", "", 22, "ffda85");
        _cardName.AddThemeFontOverride("font", UiTypography.Display);
        _cardExperience = CardLine(details, "CardDetailExperience", "", 13, "c4d2e1");
        _cardExperienceBar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Godot.Vector2(0, 10) };
        details.AddChild(_cardExperienceBar);
        _cardPoints = CardLine(details, "CardCurrentPoints", "", 13, "e2edff");
        _cardPoints.ClipText = true;
        _cardPoints.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _cardPoints.MouseFilter = MouseFilterEnum.Pass;
        details.AddChild(new HSeparator());
        _comparisonTitle = CardLine(details, "CardComparisonTitle", "", 15, "ffda85");
        var comparison = new GridContainer { Columns = 3 };
        comparison.AddThemeConstantOverride("h_separation", 12);
        comparison.AddThemeConstantOverride("v_separation", 2);
        details.AddChild(comparison);
        CardLine(comparison, "MetricHeading", "", 12, "aebbc9");
        _beforeCaption = CardLine(comparison, "CardBeforeCaption", "BEFORE", 12, "aebbc9");
        CardLine(comparison, "AfterHeading", "AFTER", 12, "ffda85");
        string[] captions = { "Level", "Prestige", "XP", "Base Card Points", "Level bonus", "Permanent bonus", "Total per scoring activation" };
        for (int index = 0; index < captions.Length; index++)
        {
            CardLine(comparison, $"CardMetric{index}", captions[index], 13, "d3e0ed").SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _before[index] = CardLine(comparison, $"CardBefore{index}", "", 13, "e2edff");
            _after[index] = CardLine(comparison, $"CardAfter{index}", "", 13, "f4d89f");
            foreach (var cell in new[] { _before[index], _after[index] })
            {
                cell.ClipText = true;
                cell.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                cell.CustomMinimumSize = new Godot.Vector2(100, 0);
                cell.MouseFilter = MouseFilterEnum.Pass;
            }
        }
        details.AddChild(new HSeparator());
        _projection = CardLine(details, "CardPrestigeProjection", "", 13, "c1d6e6");
        _cardPrestige = new Button { Name = "ConfirmCardPrestige", Text = "Prestige", CustomMinimumSize = new Godot.Vector2(0, 29) };
        _cardPrestige.Pressed += () =>
        {
            if (_selectedCard is CardIdentity identity) ConfirmPrestige(_profile?.CardAt(identity));
        };
        details.AddChild(_cardPrestige);
    }

    private void RenderCardDetails(CardProgress card)
    {
        _cardPrestige.Disabled = card?.Level != CardProgression.MaxLevel;
        _cardName.Text = card == null ? "No matching cards" : $"{card.Identity.Rank} of {card.Identity.Suit}";
        _cardExperience.Text = _cardPoints.Text = _comparisonTitle.Text = _projection.Text = "";
        _cardExperienceBar.Hide();
        if (card == null)
        {
            foreach (var cell in _before) cell.Text = cell.TooltipText = "";
            foreach (var cell in _after) cell.Text = cell.TooltipText = "";
            _beforeCaption.Text = "BEFORE";
            return;
        }
        int required = CardProgression.RequiredExperience(card.Level);
        _cardExperience.Text = required == 0 ? "Level 100 · Prestige available" :
            $"Level {card.Level} · {card.Experience} / {required} XP · {required - card.Experience} to next";
        _cardExperienceBar.Visible = required != 0;
        _cardPoints.Text = $"Current points  {ProgressionUi.Compact(BasePoints(card) + card.PointBonus)} · " +
            $"{BasePoints(card)} base + {card.LevelPointBonus} level + {ProgressionUi.Compact(card.PermanentPointBonus)} permanent";
        _cardPoints.TooltipText = $"{BasePoints(card) + card.PointBonus} points per scoring activation, of which {card.PermanentPointBonus} are permanent.";
        if (required != 0)
        {
            _cardExperienceBar.MaxValue = required;
            _cardExperienceBar.Value = card.Experience;
        }
        bool applied = required != 0 && _prestigeAfter?.Identity == card.Identity && _prestigeAfter.Prestige == card.Prestige;
        var before = applied ? _prestigeBefore : card with { Level = CardProgression.MaxLevel, Experience = 0 };
        var after = applied ? _prestigeAfter : CardProgression.Prestige(before);
        _comparisonTitle.Text = applied ? "Prestige Applied" : "Prestige Preview";
        _beforeCaption.Text = applied || required == 0 ? "BEFORE" : "AT LEVEL 100";
        for (int index = 0; index < _before.Length; index++)
        {
            SetValue(_before[index], before, index);
            SetValue(_after[index], after, index);
        }
        var projected = BasePoints(after) + (after with { Level = CardProgression.MaxLevel }).PointBonus;
        _projection.Text = required != 0 && !applied
            ? $"Prestige unlocks at level 100 · +1 Card Point at level {(card.Level / 5 + 1) * 5}"
            : $"At level 100 · {ProgressionUi.Compact(projected)} points per scoring activation";
    }

    private static void SetValue(Label label, CardProgress card, int metric)
    {
        if (card == null)
        {
            label.Text = "—";
            label.TooltipText = "";
            return;
        }
        BigInteger value = metric switch
        {
            0 => card.Level, 1 => card.Prestige, 2 => card.Experience, 3 => BasePoints(card),
            4 => card.LevelPointBonus, 5 => card.PermanentPointBonus, _ => BasePoints(card) + card.PointBonus
        };
        string prefix = metric is 4 or 5 ? "+" : "";
        string suffix = metric == 2 ? " XP" : "";
        label.Text = $"{prefix}{ProgressionUi.Compact(value)}{suffix}";
        label.TooltipText = $"{prefix}{value}{suffix}";
    }

    private static int BasePoints(CardProgress card) => new Card(card.Identity.Rank, card.Identity.Suit).BasePoints;

    private static VBoxContainer AddCardPanel(Control parent, int width)
    {
        var frame = new PanelContainer { CustomMinimumSize = new Godot.Vector2(width, 0), SizeFlagsHorizontal = width == 0 ? SizeFlags.ExpandFill : SizeFlags.Fill };
        var style = ProgressionUi.Panel("192638", "46596a");
        style.ContentMarginLeft = style.ContentMarginRight = 12;
        style.ContentMarginTop = style.ContentMarginBottom = 9;
        frame.AddThemeStyleboxOverride("panel", style);
        parent.AddChild(frame);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 5);
        frame.AddChild(box);
        return box;
    }

    private static Label CardLine(Control parent, string name, string text, int size, string color)
    {
        var label = new Label { Name = name, Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        parent.AddChild(label);
        return label;
    }
}
