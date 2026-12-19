using Godot;

public partial class Game
{
    private void AnimateDiscard()
    {
        var kept = BeginHandAnimation();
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

        outgoing.Finished += () =>
        {
            _discardedCards.AddRange(_selectedCards);
            _challenge.ApplyDiscardRunes(_selectedCards);
            _challenge.ApplyScavenger(_selectedCards.Count, System.Random.Shared.Next);
            _discardsRemaining--;
            ReplaceAndAnimate(kept);
        };
    }
}
