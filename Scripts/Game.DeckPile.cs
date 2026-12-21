using Godot;

public partial class Game
{
    private Control _pile;
    private Texture2D _cardBack;
    private int _pileCount;
    private const int VisiblePileLayers = 44;
    private static readonly Vector2 LayerOffset = new(0.18f, -0.36f);
    private static readonly Vector2 CardSize = new(82, 112);

    private void SetupDeckPile()
    {
        _cardBack = BattleTexture("CardBack", true);
        var deck = Place(new Button { Flat = true, TooltipText = "View Deck",
            MouseDefaultCursorShape = CursorShape.PointingHand }, "ViewDeck", 852, 327, 94, 130);
        _pile = new Control
        {
            Name = "Pile", Position = new Vector2(2, 19), Size = CardSize,
            MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps
        };
        deck.AddChild(_pile);
        var light = CardStyle("e1d9bc");
        var dark = CardStyle("776e67");
        var top = CardStyle("fff3ca");
        _pile.Draw += () =>
        {
            if (_pileCount == 0)
            {
                _pile.DrawRect(new Rect2(Vector2.Zero, CardSize), new Color("88caca"), false, 2);
                return;
            }
            // Each layer adds a fraction of a canvas unit, including at fullscreen scale.
            int layers = Mathf.Min(_pileCount, VisiblePileLayers);
            for (int i = 0; i < layers - 1; i++)
                _pile.DrawStyleBox(i % 6 < 3 ? dark : light, new Rect2(i * LayerOffset, CardSize));
            var origin = (layers - 1) * LayerOffset;
            _pile.DrawStyleBox(top, new Rect2(origin, CardSize));
            _pile.DrawTextureRect(_cardBack, new Rect2(origin + new Vector2(3, 3), CardSize - new Vector2(6, 6)), false);
        };
    }

    private void ShowPile(int count)
    {
        _pileCount = count;
        _pile.QueueRedraw();
        SetCaption("DeckInfo", $"{EndlessCampaign.DisplayNumber(count)}/{EndlessCampaign.DisplayNumber(_challenge.DeckSize)}");
        _viewDeckButton.TooltipText = $"View Deck · {count} cards remaining / {_challenge.DeckSize} total";
        _viewDeckButton.Text = count == 0 ? "Empty" : "";
    }

    private Vector2 PileCenter(int count) => _viewDeckButton.Position + _pile.Position
        + Mathf.Max(0, Mathf.Min(count, VisiblePileLayers) - 1) * LayerOffset + CardSize / 2 - _cards.Position;
}
