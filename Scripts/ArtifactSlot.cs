using Godot;

public partial class ArtifactSlot : Button
{
    public int Index { get; set; }

    public System.Action<int, int> MoveItem { get; set; }
    public Artifact? Item { get; private set; }

    private ArtifactEssence _essence;
    private Color _rim;

    public void Display(Artifact? item, int salePrice, ArtifactEssence essence, bool stacked, string evolution = null,
        string wildRank = null, string copyStatus = null, string effectStatus = null)
    {
        Item = item;
        _essence = essence;
        var info = item?.Info();
        if (copyStatus != null) info = info with { Effect = $"{info.Effect}\n{copyStatus}" };
        if (effectStatus != null) info = info with { Effect = $"{info.Effect}\n{effectStatus}" };
        if (wildRank != null) info = info with { Symbol = wildRank, Effect = $"Rank {wildRank} matches every suit" };
        var amount = evolution ?? item?.ScoringEffect()?.Amount ?? item?.HandEffect()?.Amount;
        if (item?.AmplifierFactor() > 1m) amount = info.Effect;
        bool compact = item?.UsesCompactTitle() == true;
        string title = compact ? info.Name.Replace("Treasure Chest", "Chest").Replace(" ", "\n") : info?.Name;
        Text = info == null ? "·" : stacked ? info.Symbol : amount == null
            ? $"{info.Symbol}\n{title}" : $"{info.Symbol}\n{title}\n{amount}";
        string detail = essence == ArtifactEssence.None ? "" : essence.Description() + "\n";
        if (evolution != null) detail = $"Current bonus: {evolution}\n" + detail;
        TooltipText = info == null ? "" :
            $"{info.Name}  ·  {info.Effect}\n{detail}Drag to reorder. Click to sell for {salePrice} coins.";
        FocusMode = info == null ? FocusModeEnum.None : FocusModeEnum.All;
        AddThemeFontSizeOverride("font_size", stacked ? 14 : evolution != null || item?.RiskInfo() != null ||
            item?.RuleInfo() != null || item?.RetriggerInfo() != null || item?.SynergyInfo() != null ||
            copyStatus != null || item?.ConditionalInfo() != null || item?.DiscardInfo() != null ||
            item?.CompositionInfo() != null || item?.MagicArtifactInfo() != null || item?.TransformationInfo() != null ||
            item == Artifact.PhilosophersStone
            ? 11 : amount == null && !compact ? 15 : 12);
        var rim = essence switch
        {
            ArtifactEssence.Radiant => "e2f2ff",
            ArtifactEssence.Ethereal => "74ebff",
            ArtifactEssence.Iridescent => "ff9ddc",
            ArtifactEssence.Abyssal => "9976fc",
            _ => info == null ? "47778a" : "ffda85"
        };
        _rim = new Color(rim);
        AddThemeColorOverride("font_color", new Color(info == null ? "47778a" : "fff1cd"));
        foreach (var state in new[] { "normal", "hover", "pressed" })
        {
            var fill = new Color(info?.Color ?? "071628aa");
            if (essence == ArtifactEssence.Abyssal) fill = fill.Inverted().Darkened(0.83f);
            var skin = new StyleBoxFlat { BgColor = state == "hover" ? fill.Lightened(0.12f) : fill,
                BorderColor = new Color(rim) };
            skin.SetCornerRadiusAll(6);
            skin.SetBorderWidthAll(info == null ? 1 : 2);
            AddThemeStyleboxOverride(state, skin);
        }
        QueueRedraw();
    }

    public void HighlightActivation(bool active)
    {
        foreach (var state in new[] { "normal", "hover", "pressed" })
        {
            var skin = (StyleBoxFlat)GetThemeStylebox(state);
            skin.BorderColor = active && Item.HasValue ? new Color("bff2aa") : _rim;
            skin.ShadowColor = active && Item.HasValue ? new Color("bff2aa99") : Colors.Transparent;
            skin.ShadowSize = active && Item.HasValue ? 4 : 0;
        }
    }

    public override void _Draw()
    {
        if (_essence == ArtifactEssence.None) return;
        string[] colors = _essence switch
        {
            ArtifactEssence.Radiant => ["899eb8", "ffffff", "899eb8"],
            ArtifactEssence.Ethereal => ["9786ff", "84ffff", "9786ff"],
            ArtifactEssence.Iridescent => ["ff86ae", "ffda84", "83ffbd", "73dbff", "ea92ff"],
            _ => ["9c7bff", "271d40", "9c7bff"]
        };
        int width = (int)Size.X - 10;
        for (int x = 0; x < width; x++)
        {
            float t = x * (colors.Length - 1f) / width;
            int i = (int)t;
            var color = new Color(colors[i]).Lerp(new Color(colors[i + 1]), t - i);
            DrawRect(new Rect2(5 + x, Size.Y - 7, 1, 4), color);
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
