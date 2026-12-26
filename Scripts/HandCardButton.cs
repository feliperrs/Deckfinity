using Godot;

public partial class HandCardButton : Button
{
    private Tween _motion;
    private Vector2 _rest;
    private float _baseScale;
    private bool _hovered;
    private bool _initialized;
    private Label _selectionBadge;

    public override void _Ready()
    {
        _selectionBadge = new Label
        {
            Name = "SelectionBadge",
            Position = new Vector2(1, -20),
            Size = new Vector2(Size.X - 2, 19),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            Visible = false
        };
        _selectionBadge.AddThemeFontSizeOverride("font_size", 12);
        _selectionBadge.AddThemeColorOverride("font_outline_color", new Color("0b1425"));
        _selectionBadge.AddThemeConstantOverride("outline_size", 6);
        AddChild(_selectionBadge);
    }

    // Keep the original bottom edge active while the card rises under the pointer.
    public override bool _HasPoint(Vector2 point)
    {
        float extra = _hovered ? Mathf.Max(0, (_rest.Y - Position.Y) / Scale.Y) : 0;
        return new Rect2(0, 0, Size.X, Size.Y + extra).HasPoint(point);
    }

    public void Arrange(Vector2 rest, float scale, bool scoring, bool discardOnly)
    {
        _rest = rest;
        _baseScale = scale;
        _selectionBadge.Visible = ButtonPressed;
        _selectionBadge.Text = discardOnly ? "DISCARD ONLY" : scoring ? "SCORES" : "NO SCORE";
        _selectionBadge.AddThemeColorOverride("font_color", new Color(scoring ? "ffdd82" : "acdfff"));
        foreach (string state in new[] { "pressed", "hover_pressed" })
        {
            var skin = (StyleBoxFlat)GetThemeStylebox(state);
            skin.BorderColor = new Color(scoring ? "ffc21b" : "80caff");
            skin.ShadowColor = scoring ? new Color("ffc21b99") : new Color("00000066");
            skin.ShadowSize = scoring ? 5 : 3;
        }
        MoveCard();
        _initialized = true;
    }

    public void Hover(bool hovered)
    {
        _hovered = hovered;
        if (_initialized) MoveCard();
    }

    public void StopMotion() => _motion?.Kill();

    private void MoveCard()
    {
        _motion?.Kill();
        ZIndex = _hovered ? 2 : ButtonPressed ? 1 : 0;
        float lift = ButtonPressed ? 22 : 0;
        if (_hovered) lift += ButtonPressed ? 5 : 12;
        var target = _rest - new Vector2(0, lift);
        var zoom = Vector2.One * (_hovered ? 1.12f : _baseScale);
        if (!_initialized)
        {
            Position = target;
            Scale = zoom;
            return;
        }
        _motion = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _motion.TweenProperty(this, "position", target, 0.14);
        _motion.TweenProperty(this, "scale", zoom, 0.14);
    }
}
