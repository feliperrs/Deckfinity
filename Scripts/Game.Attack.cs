using Godot;
using System;

public partial class Game
{
    private void AnimateAttack()
    {
        var kept = BeginHandAnimation();
        var preview = _challenge.ScoreHand(_selectedCards, _hand);
        var enemy = _challenge.Opponent;
        var hit = enemy.Resolve(preview);
        int hp = enemy.MaxHp - _damageDealt;

        _battle.GetNode<Control>("Trait").Hide();
        _battle.GetNode<Control>("Passive").Hide();
        SetCaption("Selection", preview.Combination);
        SetCaption("Breakdown", "Card points   0");
        SetCaption("Score", "Hand Bonus   —");
        SetCaption("Damage", "Damage   —");

        var timeline = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        int slot = 0, points = 0;
        float beat = 0.26f;
        for (int i = 0; i < _hand.Count; i++)
        {
            var card = _hand[i];
            if (!_selectedCards.Contains(card)) continue;
            var button = _cards.GetChild<HandCardButton>(i);
            button.ZIndex = 3;
            float x = 588 + (slot++ - (_selectedCards.Count - 1) / 2f) * 72;
            var target = new Vector2(x, 245) - _cards.Position - button.PivotOffset;
            timeline.TweenProperty(button, "position", target, 0.23);
            timeline.TweenProperty(button, "rotation_degrees", 0f, 0.23);
            timeline.TweenProperty(button, "scale", Vector2.One * 0.68f, 0.23);

            if (_scoring.Contains(card))
            {
                points += card.ScoringPoints;
                int subtotal = points;
                timeline.TweenCallback(Callable.From(() => SetCaption("Breakdown", $"Card points   {subtotal}"))).SetDelay(beat);
                timeline.TweenProperty(button, "scale", Vector2.One * 0.78f, 0.09).SetDelay(beat);
                timeline.TweenProperty(button, "scale", Vector2.One * 0.68f, 0.1).SetDelay(beat + 0.09);
                FloatText(timeline, $"+{card.ScoringPoints}", x, 180, 20, "ffdc69", beat, 0.43);
                if (card.BonusMultiplier > 0)
                    FloatText(timeline, $"+{card.BonusMultiplier} mult", x, 158, 15, "e5baff", beat, 0.43);
                beat += 0.18f;
            }
            else
                timeline.TweenProperty(button, "modulate:a", 0.55f, 0.2);
        }

        timeline.TweenCallback(Callable.From(() =>
        {
            SetCaption("Score", $"Hand Bonus   +{preview.HandBonus}");
            SetCaption("Breakdown", $"({preview.CardPoints} + {preview.HandBonus}) × {hit.Multiplier:0.####}");
        })).SetDelay(beat);
        float impact = beat + 0.38f;
        timeline.TweenCallback(Callable.From(() =>
        {
            SetCaption("Score", $"Base Score   {preview.Total}");
            SetCaption("Damage", $"Damage   {hit.Damage}");
            SetCaption("Selection", enemy.Description);
        })).SetDelay(impact);
        FloatText(timeline, $"-{hit.Damage}", 588, 113, 36, "ff7969", impact, 0.58);
        var origin = _portrait.Position;
        int[] offsets = { -7, 6, -4, 3, 0 };
        for (int i = 0; i < offsets.Length; i++)
            timeline.TweenProperty(_portrait, "position", origin + new Vector2(offsets[i], 0), 0.045)
                .SetDelay(impact + i * 0.045);
        timeline.TweenMethod(Callable.From<float>(value =>
        {
            _health.Size = new Vector2(346f * value / enemy.MaxHp, 19);
            SetCaption("HP", $"{Mathf.RoundToInt(value)} / {enemy.MaxHp} HP");
        }), (float)hp, (float)Math.Max(0, hp - hit.Damage), 0.4).SetDelay(impact);

        foreach (HandCardButton button in _cards.GetChildren())
            if (button.ButtonPressed)
                timeline.TweenProperty(button, "modulate:a", 0f, 0.17).SetDelay(impact + 0.4);

        // Commit once after the hit, including a winning final play.
        timeline.Finished += () =>
        {
            _battleHands.Add(new BattleHand(preview.Combination, hit.Damage));
            _damageDealt += hit.Damage;
            _playedCards.AddRange(_selectedCards);
            _playsRemaining--;
            ReplaceAndAnimate(kept);
        };
    }

    private void FloatText(Tween timeline, string text, float x, float y, int size, string color, float delay, double duration)
    {
        var label = new Label
        {
            Text = text, Position = new Vector2(x - 80, y), Size = new Vector2(160, 0),
            HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore,
            ZIndex = 6, Modulate = Colors.Transparent
        };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        label.AddThemeColorOverride("font_outline_color", new Color("071427"));
        label.AddThemeConstantOverride("outline_size", 6);
        _battle.AddChild(label);
        timeline.TweenProperty(label, "modulate", Colors.White, 0.05).SetDelay(delay);
        timeline.TweenProperty(label, "position:y", y - 26, duration).SetDelay(delay);
        timeline.TweenProperty(label, "modulate:a", 0f, 0.12).SetDelay(delay + duration - 0.12);
        timeline.Finished += label.QueueFree;
    }
}
