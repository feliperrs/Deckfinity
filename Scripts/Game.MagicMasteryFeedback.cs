using Godot;
using System.Collections.Generic;

public partial class Game
{
    private readonly Queue<MagicMasteryGain> _magicMasteryFeedback = new();
    private Label _magicMasteryLabel;

    private void ShowMagicMasteryGains(List<MagicMasteryGain> gains)
    {
        if (gains.Count == 0) return;
        foreach (var gain in gains)
            _magicMasteryFeedback.Enqueue(gain);
        if (_magicMasteryLabel == null) ShowNextMagicMasteryGain();
    }

    private void ShowNextMagicMasteryGain()
    {
        if (!_magicMasteryFeedback.TryDequeue(out var gain)) return;

        var layer = new CanvasLayer { Name = "MagicMasteryFeedback", Layer = 5 };
        AddChild(layer);
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        layer.AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        panel.OffsetLeft = -158;
        panel.OffsetRight = 174;
        panel.OffsetTop = 205;
        panel.OffsetBottom = 205;
        var style = new StyleBoxFlat { BgColor = new Color("19263b"), BorderColor = new Color("cbb889") };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(6);
        style.SetContentMarginAll(8);
        panel.AddThemeStyleboxOverride("panel", style);

        string message = $"{gain.After.Identity.Name} · +{gain.AppliedExperience} Mastery XP";
        if (gain.After.Level > gain.Before.Level)
            message += $"\nLevel {gain.Before.Level} → {gain.After.Level}";
        if (gain.After.BonusSteps > gain.Before.BonusSteps)
            message += $" · {gain.After.BonusDisplay()}";

        _magicMasteryLabel = new Label
        {
            Text = message,
            MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        panel.AddChild(_magicMasteryLabel);

        var timer = CreateTween();
        timer.TweenInterval(3.5);
        timer.TweenCallback(Callable.From(() =>
        {
            RemoveChild(layer);
            layer.QueueFree();
            _magicMasteryLabel = null;
            ShowNextMagicMasteryGain();
        }));
    }
}
