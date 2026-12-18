using Godot;

public partial class ArtifactSlot : Button
{
    public int Index { get; set; }
    public bool Compact { get; set; }
    public System.Action<int, int> MoveItem { get; set; }
    public Artifact? Item { get; private set; }

    public void Display(Artifact? item)
    {
        Item = item;
        var info = item?.Info();
        Text = info == null ? "·" : Compact ? info.Symbol : $"{info.Symbol}\n{info.Name}";
        TooltipText = info == null ? "" :
            $"{info.Name}  ·  {info.Effect}\nDrag to reorder. Click to sell for {info.Resale} coins.";
        FocusMode = info == null ? FocusModeEnum.None : FocusModeEnum.All;
        AddThemeFontSizeOverride("font_size", Compact ? 21 : 15);
        AddThemeColorOverride("font_color", new Color(info == null ? "47778a" : "fff1cd"));
        foreach (var state in new[] { "normal", "hover", "pressed" })
        {
            var fill = new Color(info?.Color ?? "071628aa");
            var skin = new StyleBoxFlat { BgColor = state == "hover" ? fill.Lightened(0.12f) : fill,
                BorderColor = new Color(info == null ? "47778a" : "ffda85") };
            skin.SetCornerRadiusAll(6);
            skin.SetBorderWidthAll(info == null ? 1 : 2);
            AddThemeStyleboxOverride(state, skin);
        }
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        if (Item == null) return default;
        var preview = new Button { Text = Item.Value.Info().Name, Size = new Vector2(78, 48) };
        preview.AddThemeStyleboxOverride("normal", GetThemeStylebox("normal"));
        SetDragPreview(preview);
        return this;
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) =>
        data.AsGodotObject() is ArtifactSlot source && source.GetParent() == GetParent() && source.Item != null;

    public override void _DropData(Vector2 atPosition, Variant data) =>
        MoveItem(data.As<ArtifactSlot>().Index, Index);
}
