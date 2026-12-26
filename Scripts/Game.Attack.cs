using Godot;
using System;
using System.Linq;

public partial class Game
{
    private void AnimateAttack(Func<int, int> roll = null)
    {
        var kept = BeginHandAnimation();
        roll ??= Random.Shared.Next;
        var scoring = _hand.Where(_scoring.Contains).ToArray();
        var plan = new ActivationPlan(scoring, _selectedCards.Count, _challenge, roll);
        var effects = new PlayEffects(scoring, roll, _challenge, plan);
        var battle = CurrentBattle;
        var statisticEffects = new System.Collections.Generic.List<ArtifactEffectStatistic>();
        var activeArtifacts = new System.Collections.Generic.HashSet<int>();
        var preview = _challenge.ScoreHand(_selectedCards, out var scoringCards, _hand, effects.Multiplier,
            _playsRemaining, plan, battle, effects, statisticEffects, activeArtifacts);
        var enemy = _challenge.Opponent;
        var hit = _challenge.ResolveHit(preview, battle, _selectedCards.Count, scoringCards.Length);
        var hp = System.Numerics.BigInteger.Max(0, enemy.Health - _damageDealt);
        var damage = System.Numerics.BigInteger.Max(0, hit.DamageAmount);
        var appliedDamage = System.Numerics.BigInteger.Min(hp, damage);
        bool fullEffects = !_reducedEffects;

        HighlightBattleArtifacts(new System.Collections.Generic.HashSet<int>());
        SetCaption("Selection", preview.Combination);
        SetCaption("AttackZoneTitle", "Resolving attack");
        SetCaption("Breakdown", "Scoring cards");
        SetScoreComponent("CardPoints", 0);
        SetScoreComponent("HandBonus", 0);
        SetScoreComponent("Multiplier", 0, "×");
        SetCaption("Score", "Base Score   —");
        SetCaption("Damage", "—");
        SetCaption("DamageState", "Resolving…");
        SetCaption("PassiveForecast", "");

        var timeline = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        int activations = scoring.Sum(plan.Count);
        timeline.SetSpeedScale(Math.Clamp(activations / 6f, 1f, 2f) * (fullEffects ? 1f : 1.45f));
        int slot = 0;
        decimal points = 0;
        var alreadyPulsed = new System.Collections.Generic.HashSet<int>();
        float SlotX(int index) => AttackCenterX + (index - (_selectedCards.Count - 1) / 2f) * 76;
        float beat = 0.26f;
        for (int i = 0; i < _hand.Count; i++)
        {
            var card = _hand[i];
            if (!_selectedCards.Contains(card)) continue;
            var button = _cards.GetChild<HandCardButton>(i);
            button.ZIndex = 3;
            float x = SlotX(slot++);
            var target = new Vector2(x, AttackCenterY) - _cards.Position - button.PivotOffset;
            double moveDuration = fullEffects ? 0.23 : 0;
            timeline.TweenProperty(button, "position", target, moveDuration);
            timeline.TweenProperty(button, "rotation_degrees", 0f, moveDuration);
            timeline.TweenProperty(button, "scale", Vector2.One * 0.68f, moveDuration);

            if (!_scoring.Contains(card))
            {
                timeline.TweenProperty(button, "modulate:a", 0.55f, 0.2);
                continue;
            }
            for (int activation = 0; activation < plan.Count(card); activation++)
            {
                if (activation > 0)
                {
                    beat += 0.3f;
                    string source = plan.Source(card, activation);
                    FloatText(timeline, $"×{activation + 1}  {source}", x, 236, 15, "ff9ba6", beat, 0.46);
                    if (plan.ArtifactSlotSource(card, activation) is int repeatSlot && repeatSlot >= 0)
                    {
                        PulseArtifact(timeline, repeatSlot, beat);
                        alreadyPulsed.Add(repeatSlot);
                    }
                    beat += 0.23f;
                }
                decimal cardPoints = _challenge.ScoringPointsOf(card);
                points = ScoreMath.Add(points, cardPoints);
                decimal subtotal = points;
                timeline.TweenCallback(Callable.From(() => SetScoreComponent("CardPoints", subtotal))).SetDelay(beat);
                if (fullEffects)
                {
                    timeline.TweenProperty(button, "scale", Vector2.One * 0.78f, 0.09).SetDelay(beat);
                    timeline.TweenProperty(button, "scale", Vector2.One * 0.68f, 0.1).SetDelay(beat + 0.09);
                }
                FloatText(timeline, $"+{CompactNumber(cardPoints)}", x, 218, 20, "8bd9ef", beat, 0.43);
                if (card.BonusMultiplier > 0)
                    FloatText(timeline, $"+{card.BonusMultiplier} mult", x, 236, 15, "e5baff", beat, 0.43);
                if (card.Essence == Essence.Iridescent)
                    FloatText(timeline, "×1.5 mult", x, 250, 16, "ffc0ef", beat, 0.43);
                var outcome = effects.Activation(card, activation);
                if (card.Enhancements.Copies(Enhancement.Crystal) > 0)
                {
                    FloatText(timeline, "×2 mult", x, 256, 16, "8defff", beat, 0.58);
                    beat += 0.14f;
                }
                if (outcome.Multiplier > 0 || outcome.Coins > 0)
                {
                    beat += 0.24f;
                    if (outcome.Multiplier > 0)
                        FloatText(timeline, $"+{outcome.Multiplier} mult", x, 211, 17, "92ffab", beat, 0.65);
                    if (outcome.Coins > 0)
                        FloatText(timeline, $"+{outcome.Coins} coins", x, 238, 16, "ffdb75", beat, 0.65);
                    beat += 0.43f;
                }
                beat += 0.18f;
            }
        }

        if (effects.LuckyCoinBonus > 0)
        {
            FloatText(timeline, "Lucky Coin +1", AttackCenterX, 237, 20, "ffdb75", beat, 0.62);
            beat += 0.65f;
        }

        foreach (var (orbSlot, factor) in effects.OrbRolls)
        {
            PulseArtifact(timeline, orbSlot, beat);
            alreadyPulsed.Add(orbSlot);
            FloatText(timeline, FormattableString.Invariant($"Chaos Orb ×{factor}"), AttackCenterX, 237, 20,
                factor < 1 ? "ff9686" : "e4b4ff", beat, 0.62);
            beat += 0.65f;
        }

        foreach (int artifactSlot in activeArtifacts.Where(index => !alreadyPulsed.Contains(index)).OrderBy(index => index))
        {
            PulseArtifact(timeline, artifactSlot, beat);
            var artifact = _challenge.Artifacts[artifactSlot];
            FloatText(timeline, artifact.Info().Name, AttackCenterX, 238, 16, "c6efad", beat, 0.43);
            beat += 0.43f;
        }

        if (AnimateResolvedPassive(timeline, enemy, preview, hit, beat))
        {
            beat += 0.46f;
        }

        timeline.TweenCallback(Callable.From(() =>
        {
            SetScoreComponent("CardPoints", hit.CardPoints);
            SetScoreComponent("HandBonus", hit.HandBonus);
            SetScoreComponent("Multiplier", hit.Multiplier, "×");
            SetCaption("Breakdown", "Resolved components");
        })).SetDelay(beat);
        float impact = beat + 0.38f;
        timeline.TweenCallback(Callable.From(() =>
        {
            SetCaption("Score", $"HP remaining: {EndlessCampaign.DisplayNumber(hp - appliedDamage)}");
            SetCaption("Damage", EndlessCampaign.DisplayNumber(damage));
            _battle.GetNode<Label>("Damage").TooltipText = $"Actual damage: {damage}";
            SetCaption("DamageState", damage >= hp ? "FINISHING HIT" : "Damage dealt");
            SetCaption("AttackZoneTitle", damage >= hp ? "Finishing hit" : "Attack resolved");
            UpdateBattleCoins(ScoreMath.ClampCoins((long)_challenge.Coins + effects.Coins - effects.PactCost));
        })).SetDelay(impact);
        FloatText(timeline, $"-{EndlessCampaign.DisplayNumber(damage)}", 833, 141, 30, "ff8275", impact, 0.58);
        if (fullEffects && appliedDamage > 0)
        {
            AnimateEnemyImpact(timeline, enemy, hp, appliedDamage, impact);
            timeline.TweenProperty(_enemyPortrait, "modulate", new Color("ffb0a6"), 0.08).SetDelay(impact);
            timeline.TweenProperty(_enemyPortrait, "modulate", Colors.White, 0.28).SetDelay(impact + 0.08);
            timeline.TweenMethod(Callable.From<float>(value =>
                UpdateHealth(enemy, hp - appliedDamage * (int)Math.Clamp(Math.Round(value * 10000), 0, 10000) / 10000)),
                0f, 1f, 0.4).SetDelay(impact);
        }
        else
            timeline.TweenCallback(Callable.From(() => UpdateHealth(enemy, hp - appliedDamage))).SetDelay(impact);
        AnimatePhaseChange(timeline, enemy, hp, hp - appliedDamage, impact + 0.4f);

        slot = 0;
        for (int i = 0; i < _hand.Count; i++)
        {
            var button = _cards.GetChild<HandCardButton>(i);
            if (!button.ButtonPressed) continue;
            float x = SlotX(slot++);
            bool consumed = effects.IsConsumed(_hand[i]);
            if (effects[_hand[i]].Breaks || consumed)
            {
                FloatText(timeline, consumed ? "Consumed" : "Broken", x, 231, 16,
                    consumed ? "ff9bdc" : "9befff", impact + 0.38f, 0.65);
                if (fullEffects)
                    timeline.TweenProperty(button, "scale", Vector2.Zero, 0.28).SetDelay(impact + 0.4);
            }
            timeline.TweenProperty(button, "modulate:a", 0f, 0.17).SetDelay(impact + 0.4);
        }

        // Commit once after the hit, including a winning final play.
        timeline.Finished += () =>
        {
            if (_battleHands.Count == 0) _challenge.LearnOpeningHand(preview.Combination);
            _battleHands.Add(new BattleHand(preview.Combination, hit.Damage, damage));
            _challenge.RecordScoringCards(scoringCards);
            _challenge.RecordPlayedCards(_selectedCards);
            _challenge.RecordAttack(_selectedCards, scoringCards, plan, effects, preview.Combination, damage, statisticEffects);
            _challenge.RecordGearAttack(battle, _selectedCards.Count, scoringCards.Length);
            _damageDealt += damage;
            _challenge.ApplyPlayEffects(effects, _selectedCards, _playedCards, _deck, _battleHands.Count == 1);
            _playsRemaining--;
            _challenge.BattleSpells.ClearNextPlay();
            _challenge.ActiveSkills.ConsumeAttack();
            ReplaceAndAnimate(kept);
        };
    }

    private void PulseArtifact(Tween timeline, int index, float beat)
    {
        var slot = BattleArtifactSlot(index);
        if (slot == null || !slot.Visible) return;
        timeline.TweenCallback(Callable.From(() => slot.HighlightActivation(true))).SetDelay(beat);
        if (!_reducedEffects)
        {
            PulseArtifactRing(timeline, slot, beat);
            timeline.TweenProperty(slot, "modulate", new Color("d9ffbc"), 0.09).SetDelay(beat);
            timeline.TweenProperty(slot, "modulate", Colors.White, 0.16).SetDelay(beat + 0.09f);
        }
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
        if (!_reducedEffects)
            timeline.TweenProperty(label, "position:y", y - 26, duration).SetDelay(delay);
        timeline.TweenProperty(label, "modulate:a", 0f, 0.12).SetDelay(delay + duration - 0.12);
        timeline.Finished += label.QueueFree;
    }
}
