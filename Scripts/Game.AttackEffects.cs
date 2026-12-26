using Godot;
using System.Numerics;
using Vector2 = Godot.Vector2;

public partial class Game
{
    private (System.Guid Run, int Battle) _lastBattleEntrance;

    private void AnimateBossEntrance(Enemy enemy)
    {
        var encounter = (_challenge.RunId, _challenge.Number);
        if (_lastBattleEntrance == encounter) return;
        _lastBattleEntrance = encounter;
        if (_reducedEffects || _state != ChallengeState.Playing || enemy.Category != "Boss") return;

        var timeline = CreateTween().SetParallel();
        PulseBattlePanel(timeline, "EnemyPanel", new Color("ffdd9a"), 0);
        var tint = _battle.GetNode<ColorRect>("ArenaTint");
        var baseColor = tint.Color;
        timeline.TweenProperty(tint, "color", baseColor.Lerp(new Color("6c38706b"), 0.24f), 0.18);
        timeline.TweenProperty(tint, "color", baseColor, 0.32).SetDelay(0.18);
    }

    private void PulseArtifactRing(Tween timeline, ArtifactSlot slot, float beat)
    {
        var center = _battle.GetGlobalTransform().AffineInverse() * (slot.GetGlobalTransform() * (slot.Size / 2));
        AttackRing(timeline, center, new Vector2(36, 43), new Color("d9ffbc"), beat, 0.32f);
    }

    private static string PassiveAdjustment(ScorePreview preview, EnemyHit hit)
    {
        if (preview.Multiplier == 0) return null;
        var adjustments = new System.Collections.Generic.List<string>(2);
        if (hit.Multiplier < preview.Multiplier)
            adjustments.Add($"Mult ×{CompactNumber(preview.Multiplier)} → ×{CompactNumber(hit.Multiplier)}");
        if (hit.CardPoints < preview.CardPoints)
            adjustments.Add($"Points {CompactNumber(preview.CardPoints)} → {CompactNumber(hit.CardPoints)}");
        if (hit.HandBonus < preview.HandBonus)
            adjustments.Add($"Hand {CompactNumber(preview.HandBonus)} → {CompactNumber(hit.HandBonus)}");
        if (hit.PassiveDamageFactor < 1)
            adjustments.Add($"Damage −{CompactNumber((1 - hit.PassiveDamageFactor) * 100)}%");
        return adjustments.Count > 0 ? string.Join(" · ", adjustments) : null;
    }

    private bool AnimateResolvedPassive(Tween timeline, Enemy enemy, ScorePreview preview, EnemyHit hit, float beat)
    {
        string adjustment = PassiveAdjustment(preview, hit);
        if (adjustment == null) return false;
        string passive = BestiaryCatalog.PassiveName(enemy.Ability);
        if (!_reducedEffects)
            PulseBattlePanel(timeline, "Trait", new Color("df9dff"), beat);
        timeline.TweenCallback(Callable.From(() =>
        {
            SetCaption("AttackZoneTitle", passive);
            SetCaption("PassiveForecast", adjustment);
            SetScoreComponent("Multiplier", preview.Multiplier, "×");
        })).SetDelay(beat);
        return true;
    }

    private void AnimatePhaseChange(Tween timeline, Enemy enemy, BigInteger before, BigInteger after, float beat)
    {
        string phase = EnemyPhase(enemy, after);
        if (after <= 0 || phase == EnemyPhase(enemy, before)) return;
        timeline.TweenCallback(Callable.From(() =>
            SetCaption("AttackZoneTitle", phase))).SetDelay(beat);
        if (!_reducedEffects)
            PulseBattlePanel(timeline, "EnemyPanel", new Color("df9dff"), beat);
    }

    private void PulseBattlePanel(Tween timeline, string panelName, Color accent, float beat)
    {
        var panel = _battle.GetNode<Panel>(panelName);
        if (panel.GetThemeStylebox("panel") is not StyleBoxFlat style) return;
        var border = style.BorderColor;
        timeline.TweenProperty(style, "border_color", accent, 0.12).SetDelay(beat);
        timeline.TweenProperty(style, "border_color", border, 0.28).SetDelay(beat + 0.2f);
    }

    private void AnimateEnemyImpact(Tween timeline, Enemy enemy, BigInteger hp, BigInteger damage, float beat)
    {
        var center = _enemyPortrait.Position + _enemyPortrait.Size / 2;
        AttackRing(timeline, center, new Vector2(55, 31),
            new Color(damage == hp ? "ffdb8d" : "ff9e87"), beat, 0.4f);
        Vector2 position = _enemyPortrait.Position;
        timeline.TweenProperty(_enemyPortrait, "position", position + new Vector2(5, -2), 0.06).SetDelay(beat);
        timeline.TweenProperty(_enemyPortrait, "position", position, 0.18).SetDelay(beat + 0.06f);

        var lostHealth = new ColorRect
        {
            Position = new Vector2(HealthLeft, HealthTop),
            Size = new Vector2(HealthWidth * (float)(hp * 10000 / enemy.Health) / 10000f, 18),
            Color = new Color("ffd081"),
            Modulate = Colors.Transparent,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _battle.AddChild(lostHealth);
        _battle.MoveChild(lostHealth, _health.GetIndex());
        timeline.TweenProperty(lostHealth, "modulate:a", 1f, 0.06).SetDelay(beat);
        timeline.TweenProperty(lostHealth, "modulate:a", 0f, 0.32).SetDelay(beat + 0.27f);
        timeline.Finished += lostHealth.QueueFree;
    }

    private void AttackRing(Tween timeline, Vector2 center, Vector2 radius, Color color, float beat, float duration)
    {
        var points = new Vector2[40];
        for (int i = 0; i < points.Length; i++)
        {
            float angle = Mathf.Tau * i / points.Length;
            points[i] = new Vector2(Mathf.Cos(angle) * radius.X, Mathf.Sin(angle) * radius.Y);
        }
        var ring = new Line2D
        {
            Points = points, Closed = true, Antialiased = true, Position = center, Width = 2.5f,
            DefaultColor = color, Modulate = Colors.Transparent, Scale = Vector2.One * 0.78f, ZIndex = 2
        };
        _battle.AddChild(ring);
        timeline.TweenProperty(ring, "modulate:a", 0.88f, 0.07).SetDelay(beat);
        timeline.TweenProperty(ring, "scale", Vector2.One * 1.25f, duration).SetDelay(beat);
        timeline.TweenProperty(ring, "modulate:a", 0f, duration - 0.07f).SetDelay(beat + 0.07f);
        timeline.Finished += ring.QueueFree;
    }
}
