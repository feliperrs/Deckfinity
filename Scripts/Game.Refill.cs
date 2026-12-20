using Godot;
using System.Collections.Generic;

public partial class Game
{
    private bool _animatingHand;

    private Dictionary<Card, (Vector2 Position, float Angle, Vector2 Scale)> BeginHandAnimation()
    {
        _animatingHand = true;
        RefreshActiveSkillButtons();
        _hoveredButton = null;
        _hoveredCard = null;
        ShowCardInfo();
        _playHandButton.Disabled = _discardButton.Disabled = true;
        var kept = new Dictionary<Card, (Vector2 Position, float Angle, Vector2 Scale)>();
        for (int i = 0; i < _hand.Count; i++)
        {
            var button = _cards.GetChild<HandCardButton>(i);
            button.StopMotion();
            if (!button.ButtonPressed)
                kept[_hand[i]] = (button.Position, button.RotationDegrees, button.Scale);
        }
        return kept;
    }

    private void ReplaceAndAnimate(Dictionary<Card, (Vector2 Position, float Angle, Vector2 Scale)> kept)
    {
        var draws = new List<(Card Card, int Before)>();
        ReplaceSelectedCards(draws);
        if (_state != ChallengeState.Playing)
        {
            _animatingHand = false;
            return;
        }

        // The model has already dealt and sorted the hand. Animate to those exact slots.
        if (draws.Count > 0) ShowPile(draws[0].Before);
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
                int index = draws.FindIndex(draw => draw.Card == _hand[i]);
                int count = draws[index].Before;
                int after = index + 1 < draws.Count ? draws[index + 1].Before : _deck.Cards.Count;
                start = 0.06f + index * 0.065f;
                button.Position = PileCenter(count) - button.PivotOffset;
                button.RotationDegrees = 0;
                button.Scale = Vector2.One * 0.89f;
                button.Hide();
                incoming.TweenCallback(Callable.From(() =>
                {
                    ShowPile(after);
                    button.Show();
                })).SetDelay(start);
            }
            incoming.TweenProperty(button, "position", end, 0.29).SetDelay(start);
            incoming.TweenProperty(button, "rotation_degrees", angle, 0.29).SetDelay(start);
            incoming.TweenProperty(button, "scale", scale, 0.29).SetDelay(start);
        }
        incoming.Finished += () =>
        {
            _animatingHand = false;
            RefreshActiveSkillButtons();
            _cards.GetChild<HandCardButton>(0).GrabFocus(hideFocus: true);
            if (GetViewport().GuiGetHoveredControl() is HandCardButton hovered && hovered.GetParent() == _cards)
            {
                _hoveredButton = hovered;
                _hoveredCard = _hand[hovered.GetIndex()];
                hovered.Hover(true);
                ShowCardInfo();
            }
        };
    }
}
