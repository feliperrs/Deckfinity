using Godot;

public partial class Game
{
    private Control _selectedShopCard;
    private Button[] _shopActions = [];
    private Vector2 _restPosition;
    private Label _raisedPrice;

    private void ClearShopSelection()
    {
        if (_selectedShopCard == null) return;
        _selectedShopCard.Position = _restPosition;
        _selectedShopCard.SelfModulate = Colors.White;
        if (_raisedPrice != null)
        {
            _raisedPrice.Position += Vector2.Down * 22;
            _raisedPrice.GetParent().GetNode<Label>("Title").Show();
            _raisedPrice = null;
        }
        foreach (var action in _shopActions) action.Hide();
        _selectedShopCard = null;
        _shopActions = [];
        _purchaseDetails.Text = "Select a card or pack to see its details.";
        _purchaseBalance.Text = "";
    }

    private void ToggleShopCard(Control card, params Button[] actions)
    {
        bool deselect = _selectedShopCard == card;
        ClearShopSelection();
        if (deselect) return;
        _selectedShopCard = card;
        _restPosition = card.Position;
        _shopActions = actions;
        card.SelfModulate = new Color(1.2f, 1.2f, 1.2f);
        card.Position += Vector2.Up * 5;
        foreach (var action in actions) action.Show();
    }

    private void SelectShelfCard(Button card, Label price, Button action, int cost)
    {
        ToggleShopCard(card, action);
        if (_selectedShopCard == null) return;
        _raisedPrice = price;
        price.GetParent().GetNode<Label>("Title").Hide();
        price.Position += Vector2.Up * 22;
        card.Position = _restPosition + Vector2.Up * 22;
        ShowPurchaseDetails(card.TooltipText, cost, action);
    }

    private void ShowPurchaseDetails(string description, int cost, Button action)
    {
        _purchaseDetails.Text = action.Disabled && !description.Contains(action.TooltipText)
            ? $"{description}\n{action.TooltipText}"
            : description;
        _purchaseDetails.ScrollToLine(0);
        if (action.Disabled)
        {
            _purchaseBalance.Text = "Purchase unavailable";
            _purchaseBalance.TooltipText = action.TooltipText;
            return;
        }
        _purchaseBalance.Text = $"After paying {cost}: {_challenge.Coins - cost} coins";
        _purchaseBalance.TooltipText = "Balance before any rebates or immediate card effects.";
    }

    private void DismissOutsideShopCard()
    {
        if (_selectedShopCard == null || _selectedShopCard.GetGlobalRect().HasPoint(_selectedShopCard.GetGlobalMousePosition())) return;
        if (_purchaseDetails.GetGlobalRect().HasPoint(_purchaseDetails.GetGlobalMousePosition())) return;
        foreach (var action in _shopActions)
            if (action.GetGlobalRect().HasPoint(action.GetGlobalMousePosition())) return;
        ClearShopSelection();
    }

    private static void EnableShopSelection(Panel card, System.Action select)
    {
        card.FocusMode = FocusModeEnum.All;
        card.MouseDefaultCursorShape = CursorShape.PointingHand;
        card.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }
                || input.IsActionPressed("ui_accept"))
            {
                card.AcceptEvent();
                select();
            }
        };
    }
}
