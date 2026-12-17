using Godot;

public partial class Main : Node
{
    public override void _Ready()
    {
        var title = new Label();
        title.Text = "Deckfinity";
        title.AddThemeFontSizeOverride("font_size", 48);
        AddChild(title);
        title.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);

        var quitButton = new Button();
        quitButton.Text = "Quit";
        quitButton.CustomMinimumSize = new Vector2(160, 44);
        quitButton.Pressed += OnQuitPressed;
        AddChild(quitButton);
        quitButton.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        quitButton.Position = new Vector2(quitButton.Position.X, title.Position.Y + title.Size.Y + 20);
    }

    private void OnQuitPressed()
    {
        GetTree().Quit();
    }
}
