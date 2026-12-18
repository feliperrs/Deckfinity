using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class Game
{
    private bool _discarding;

    private void AnimateDiscard()
    {
        _discarding = true;
        _hoveredButton = null;
        _hoveredCard = null;
        ShowCardInfo();
        _playHandButton.Disabled = _discardButton.Disabled = true;
        var kept = new Dictionary<Card, (Vector2 Position, float Angle, Vector2 Scale)>();
        var outgoing = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        float delay = 0;
        for (int i = 0; i < _hand.Count; i++)
        {
            var button = _cards.GetChild<HandCardButton>(i);
            button.StopMotion();
            if (!button.ButtonPressed)
            {
                kept[_hand[i]] = (button.Position, button.RotationDegrees, button.Scale);
                continue;
            }

            button.ZIndex = 3;
            outgoing.TweenProperty(button, "position", button.Position + new Vector2(-55, 155), 0.22).SetDelay(delay);
            outgoing.TweenProperty(button, "rotation_degrees", -22f, 0.22).SetDelay(delay);
            outgoing.TweenProperty(button, "modulate:a", 0f, 0.17).SetDelay(delay + 0.05);
            delay += 0.025f;
        }

        outgoing.Finished += () =>
        {
            int before = _deck.Cards.Count;
            var drawOrder = _deck.Cards.Take(_selectedCards.Count).ToList();
            _discardedCards.AddRange(_selectedCards);
            _discardsRemaining--;
            ReplaceSelectedCards();
            if (_state != ChallengeState.Playing)
            {
                _discarding = false;
                return;
            }

            // The model has already dealt and sorted the hand. Animate to those exact slots.
            ShowPile(before);
            var incoming = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            for (int i = 0; i < _hand.Count; i++)
            {
                var button = _cards.GetChild<HandCardButton>(i);
                var end = button.Position;
                var angle = button.RotationDegrees;
                var scale = button.Scale;
                float start = 0;
                if (kept.TryGetValue(_hand[i], out var old))
                {
                    button.Position = old.Position;
                    button.RotationDegrees = old.Angle;
                    button.Scale = old.Scale;
                }
                else
                {
                    int index = drawOrder.IndexOf(_hand[i]);
                    int count = before - index;
                    start = 0.06f + index * 0.065f;
                    button.Position = PileCenter(count) - button.PivotOffset;
                    button.RotationDegrees = 0;
                    button.Scale = Vector2.One * 0.89f;
                    button.Hide();
                    incoming.TweenCallback(Callable.From(() =>
                    {
                        ShowPile(count - 1);
                        button.Show();
                    })).SetDelay(start);
                }
                incoming.TweenProperty(button, "position", end, 0.29).SetDelay(start);
                incoming.TweenProperty(button, "rotation_degrees", angle, 0.29).SetDelay(start);
                incoming.TweenProperty(button, "scale", scale, 0.29).SetDelay(start);
            }
            incoming.Finished += () =>
            {
                _discarding = false;
                _cards.GetChild<HandCardButton>(0).GrabFocus(hideFocus: true);
                if (GetViewport().GuiGetHoveredControl() is HandCardButton hovered && hovered.GetParent() == _cards)
                {
                    _hoveredButton = hovered;
                    _hoveredCard = _hand[hovered.GetIndex()];
                    hovered.Hover(true);
                    ShowCardInfo();
                }
            };
        };
    }
}
