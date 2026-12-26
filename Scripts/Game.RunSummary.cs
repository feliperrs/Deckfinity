using Godot;
using System;
using System.Linq;
using System.Numerics;

public partial class Game
{
    private Control _runSummary;
    private Label _summaryTitle, _summaryContext, _summaryOpponent, _summaryOutcome;
    private Label _summaryMetrics, _summaryProgress, _summaryStatus;
    private TextureRect _summaryPortrait;
    private Button _summaryContinue, _summaryMenu, _summaryExperience, _summaryGear, _summaryCoins;
    private StatisticsView _summaryHistory;
    private Guid? _summaryRecordRun;

    private void SetupRunSummary()
    {
        _runSummary = new Control { Name = "RunSummary", Visible = false, CustomMinimumSize = new Godot.Vector2(960, 540) };
        _layout.AddChild(_runSummary);
        Place(new ColorRect { Color = new Color("101722"), MouseFilter = MouseFilterEnum.Ignore },
            "Backdrop", 0, 0, 960, 540, _runSummary);
        void Surface(string name, int x, int width)
        {
            var panel = Place(new Panel(), name, x, 126, width, 310, _runSummary);
            var frame = CardStyle("192638");
            frame.SetBorderWidthAll(1);
            frame.BorderColor = new Color("46596a");
            panel.AddThemeStyleboxOverride("panel", frame);
        }
        Label Text(string name, string text, int x, int y, int width, int size, string color)
        {
            var label = Place(new Label { Text = text }, name, x, y, width, 0, _runSummary);
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", new Color(color));
            return label;
        }
        _summaryTitle = Text("Result", "", 36, 24, 888, 46, "f4d89f");
        _summaryTitle.AddThemeFontOverride("font", UiTypography.Display);
        _summaryContext = Text("Context", "", 38, 86, 884, 17, "b8cadc");
        Surface("EncounterPanel", 36, 328);
        Surface("MetricsPanel", 380, 544);
        _summaryPortrait = Place(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore },
            "Portrait", 52, 142, 296, 166, _runSummary);
        _summaryOpponent = Text("Opponent", "", 52, 319, 296, 21, "f4d89f");
        _summaryOpponent.ClipText = true;
        _summaryOutcome = Text("Outcome", "", 52, 351, 296, 15, "e2eaf3");
        _summaryOutcome.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Text("MetricsHeading", "Run progress", 399, 145, 506, 18, "f4d89f");
        _summaryMetrics = Text("Metrics", "", 399, 176, 506, 16, "e2eaf3");
        Text("DetailsHeading", "", 399, 263, 506, 18, "f4d89f");
        _summaryProgress = Text("Progression", "", 399, 296, 506, 16, "e2eaf3");
        _summaryProgress.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _summaryExperience = ActionButton("SummaryExperience", "XP Details", 399, 388, 146, 32, "274866", _runSummary);
        _summaryExperience.Pressed += ShowEquipmentExperience;
        _summaryCoins = ActionButton("SummaryCoins", "Rewards", 557, 388, 162, 32, "274866", _runSummary);
        _summaryCoins.Pressed += () => _coinDetailsDialog.PopupCentered();
        _summaryGear = ActionButton("SummaryGear", "Equipment", 731, 388, 174, 32, "274866", _runSummary);
        _summaryGear.Pressed += OpenEquipment;
        _summaryStatus = Text("SummaryStatus", "", 37, 439, 886, 14, "ffc4a8");
        _summaryMenu = ActionButton("SummaryMenu", "Return to Menu", 36, 473, 280, 44, "274866", _runSummary);
        _summaryMenu.Pressed += () =>
        {
            if (_state != ChallengeState.Victory || EnsureEquipmentExperience()) OnBackPressed();
        };
        ActionButton("ViewRun", "View Run", 324, 473, 220, 44, "274866", _runSummary).Pressed += OpenSummaryHistory;
        _summaryContinue = ActionButton("SummaryContinue", "", 552, 473, 372, 44, "087759", _runSummary);
        _summaryContinue.Pressed += () =>
        {
            if (_state == ChallengeState.GameOver || EnsureEquipmentExperience()) OnResetPressed();
        };
    }

    private void ShowRunSummary(bool won)
    {
        _battle.Hide();
        _runSummary.Show();
        _summaryStatus.Text = "";
        var enemy = _challenge.Opponent;
        var stats = _challenge.Statistics;
        BigInteger remaining = BigInteger.Max(0, enemy.Health - _damageDealt);
        string Number(BigInteger value) => EndlessCampaign.DisplayNumber(value);
        string Metric(string name) => stats?.General.Values.ContainsKey(name) == true
            ? Number(stats.General.Get(name)) : "Not recorded";
        _summaryTitle.Text = won ? (_state == ChallengeState.Victory ? "Campaign Victory" : "Battle Won") : "Defeat";
        _summaryTitle.AddThemeColorOverride("font_color", new Color(won ? "f4d89f" : "ffaaa1"));
        _summaryContext.Text = $"{_challenge.Mode}  ·  {_challenge.ActiveDeck.Name}  ·  Difficulty {CampaignDifficulty.Name(_challenge.Difficulty)}";
        _summaryPortrait.Texture = EnemyPortrait(_challenge.Number);
        _summaryOpponent.Text = enemy.Name;
        _summaryOutcome.Text = won
            ? "Enemy defeated" + (_challenge.PhoenixHeartUsed ? "\nPhoenix Heart consumed" : "")
            : $"HP remaining  {Number(remaining)} / {Number(enemy.Health)}";
        if (_state == ChallengeState.Victory && _playerExperienceReceipt != null)
            _summaryOutcome.Text += _challenge.Difficulty < CampaignDifficulty.MaxLevel
                ? $"\nDifficulty {CampaignDifficulty.Name(_challenge.Difficulty + 1)} available"
                : "\nMaximum difficulty cleared";
        long seconds = stats?.Seconds ?? 0;
        _summaryMetrics.Text = $"{_challenge.WorldDisplay(_challenge.WorldNumber)}  ·  Battle {_challenge.BattleDisplay}\n" +
            $"Battles won  {Metric("Battles won")}  ·  Best hit  {Metric("Best damage")}" +
            (stats == null ? "" : $"\nTracked time  {seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}" +
                (stats.Partial ? "  ·  Partial run record" : "")) +
            (_summaryRecordRun == _challenge.RunId ? "\nNew Endless personal best" : "");
        _runSummary.GetNode<Label>("DetailsHeading").Text = won ? "Battle progression" : "Final battle";
        _summaryProgress.Text = won
            ? (_playerExperienceReceipt == null || _deckExperienceReceipt == null ? "XP save pending. Open XP Details to retry."
                : $"Player  +{_playerExperienceReceipt.AppliedExperience} XP  ·  Lv. {_playerExperienceReceipt.Before.Level} → {_playerExperienceReceipt.After.Level}\n" +
                  $"Deck  +{_deckExperienceReceipt.AppliedExperience} XP  ·  Lv. {_deckExperienceReceipt.Before.Level} → {_deckExperienceReceipt.After.Level}\n" +
                  $"Coins earned  +{_challenge.Reward.Total}")
            : $"Last hand  {_battleHands.LastOrDefault()?.Combination ?? "Not recorded"}\n" +
              $"Damage dealt  {Number(_damageDealt)}\n" +
              $"Cards played  {_recycledPlayed + _playedCards.Count}  ·  Discarded  {_recycledDiscarded + _discardedCards.Count}\n" +
              (_playsRemaining == 0 ? "No plays left" : "No cards left");
        _summaryExperience.Visible = _summaryGear.Visible = _summaryCoins.Visible = won;
        _summaryMenu.Visible = RunEnded;
        _summaryContinue.Text = !won ? "Try Again" : RunEnded ? "Play Again" : "Choose Path";
        _summaryContinue.GrabFocus(hideFocus: true);
    }

    private void OpenSummaryHistory()
    {
        if (_summaryHistory != null) return;
        if (_challenge.Statistics == null || (_state == ChallengeState.Victory && !EnsureEquipmentExperience()) || !FlushStatistics(true))
        {
            _summaryStatus.Text = "Could not save the run record. Try View Run again.";
            return;
        }
        _summaryHistory = new StatisticsView { InitialRunId = _challenge.RunId, Name = "SummaryHistory" };
        _summaryHistory.Closed += () =>
        {
            _summaryHistory.Hide();
            _summaryHistory.QueueFree();
            _summaryHistory = null;
            _layout.Show();
            _runSummary.GetNode<Button>("ViewRun").GrabFocus();
        };
        _layout.Hide();
        AddChild(_summaryHistory);
    }
}
