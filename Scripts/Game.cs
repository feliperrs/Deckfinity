using Godot;

public partial class Game : CenterContainer
{
    public override void _Ready()
    {
        var backButton = GetNode<Button>("Layout/BackButton");
        backButton.Pressed += OnBackPressed;
        backButton.GrabFocus();
    }

    private void OnBackPressed()
    {
        GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
    }
}
