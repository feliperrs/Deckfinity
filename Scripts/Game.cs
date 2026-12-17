using Godot;

public partial class Game : CenterContainer
{
    public override void _Ready()
    {
        var card = new Card(Rank.Ace, Suit.Spades);
        var title = GetNode<Label>("Layout/Title");
        var details = GetNode<Label>("Layout/Details");

        title.Text = $"{card.Rank} of {card.Suit}";
        details.Text = $"Rank: {card.Rank}\nSuit: {card.Suit}\nBase Points: {card.BasePoints}";

        var backButton = GetNode<Button>("Layout/BackButton");
        backButton.Pressed += OnBackPressed;
        backButton.GrabFocus();
    }

    private void OnBackPressed()
    {
        GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
    }
}
