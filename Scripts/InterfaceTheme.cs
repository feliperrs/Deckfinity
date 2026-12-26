using Godot;

public partial class InterfaceTheme : Node
{
    public override void _EnterTree() => GetTree().Root.Theme = UiTypography.Interface;
}
