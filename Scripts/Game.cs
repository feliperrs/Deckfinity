using Godot;

public partial class Game : CenterContainer
{
    public override void _Ready()
    {
        var deck = new Deck();
        var details = GetNode<Label>("Layout/Details");

        details.Text = $"Total Cards: {deck.Cards.Count}";
        foreach (Suit suit in System.Enum.GetValues<Suit>())
        {
            details.Text += $"\n{suit}: {deck.CountBySuit(suit)}";
        }

        var backButton = GetNode<Button>("Layout/BackButton");
        backButton.Pressed += OnBackPressed;
        backButton.GrabFocus();
    }

    private void OnBackPressed()
    {
        GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
    }
}
