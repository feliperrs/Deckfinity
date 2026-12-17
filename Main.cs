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
    }
}
