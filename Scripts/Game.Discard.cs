using Godot;

public partial class Game
{
    private void AnimateDiscard()
    {
        var kept = BeginHandAnimation();
        if (_reducedEffects)
        {
            CommitDiscard();
            return;
        }
        var outgoing = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        float delay = 0;
        for (int i = 0; i < _hand.Count; i++)
        {
            var button = _cards.GetChild<HandCardButton>(i);
            if (!button.ButtonPressed) continue;
            button.ZIndex = 3;
            outgoing.TweenProperty(button, "position", button.Position + new Vector2(-55, 155), 0.22).SetDelay(delay);
            outgoing.TweenProperty(button, "rotation_degrees", -22f, 0.22).SetDelay(delay);
            outgoing.TweenProperty(button, "modulate:a", 0f, 0.17).SetDelay(delay + 0.05);
            delay += 0.025f;
        }

        outgoing.Finished += CommitDiscard;

        void CommitDiscard()
        {
            _challenge.RecordDiscard(_selectedCards);
            _discardsRemaining -= _challenge.ResolveDiscard(_selectedCards, System.Random.Shared.Next);
            _discardedCards.AddRange(_selectedCards.ConvertAll(_challenge.TransformDiscardedCard));
            _challenge.BattleSpells.LastDiscard = _selectedCards.Count;
            ReplaceAndAnimate(kept);
        }
    }
}
