using Godot;

public partial class ArtifactCollection
{
    private AlbumEntry _selectedEntry;
    private readonly AlbumEntry[] _comparison = new AlbumEntry[2];
    private readonly CollectionCard[] _comparisonArt = new CollectionCard[2];
    private readonly Label[] _comparisonName = new Label[2];
    private readonly Label[] _comparisonMeta = new Label[2];
    private readonly RichTextLabel[] _comparisonEffect = new RichTextLabel[2];
    private readonly Button[] _pinButtons = new Button[2];
    private readonly Button[] _clearPins = new Button[2];

    private void SetupComparison()
    {
        var panel = Add(new Panel(), "Comparison", 587, 7, 364, 523);
        panel.AddThemeStyleboxOverride("panel", Skin("101c30", "65aba9", 14));
        var heading = Caption(panel, "Title", 10, 11, 344, 32, 20, "ffdf95");
        heading.Text = "Compare Cards";
        heading.AddThemeFontOverride("font", UiTypography.Display);
        for (int i = 0; i < 2; i++)
        {
            int slot = i;
            string key = i == 0 ? "A" : "B";
            int x = 10 + i * 174;
            var slotPanel = new Panel { Name = $"Slot{key}", Position = new Vector2(x, 54), Size = new Vector2(170, 420) };
            slotPanel.AddThemeStyleboxOverride("panel", Skin("15243a", "426276", 8));
            panel.AddChild(slotPanel);
            Caption(slotPanel, "Slot", 9, 3, 22, 26, 14, "9ce6d4").Text = key;
            var clear = new Button { Name = $"Clear{key}", Text = "Clear", Position = new Vector2(109, 5),
                Size = new Vector2(54, 24), TooltipText = $"Clear comparison {key}" };
            clear.AddThemeFontSizeOverride("font_size", 12);
            clear.Pressed += () => { _comparison[slot] = null; RefreshComparison(); };
            slotPanel.AddChild(clear);
            _clearPins[i] = clear;
            _comparisonArt[i] = new CollectionCard { Name = "Art", Position = new Vector2(35, 36),
                Size = new Vector2(100, 137), MouseFilter = MouseFilterEnum.Ignore };
            slotPanel.AddChild(_comparisonArt[i]);
            var name = Caption(slotPanel, "Name", 8, 181, 154, 43, 16, "ffdf95");
            name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _comparisonName[i] = name;
            _comparisonMeta[i] = Caption(slotPanel, "Metadata", 8, 232, 154, 65, 12, "a3d8da");
            _comparisonMeta[i].AutowrapMode = TextServer.AutowrapMode.WordSmart;
            var effect = new RichTextLabel { Name = "Effect", Position = new Vector2(9, 308),
                Size = new Vector2(152, 103), ScrollActive = true };
            effect.AddThemeFontSizeOverride("normal_font_size", 13);
            slotPanel.AddChild(effect);
            _comparisonEffect[i] = effect;
            var pin = Nav($"Pin{key}", $"Set {key}", 294 + i * 118, 481, 109, () =>
            {
                if (_selectedEntry == null || _comparison[1 - slot] == _selectedEntry) return;
                _comparison[slot] = _selectedEntry;
                RefreshComparison();
            });
            pin.AddThemeFontSizeOverride("font_size", 14);
            _pinButtons[i] = pin;
        }
        Caption(panel, "Hint", 10, 480, 344, 30, 12, "b6cad7").Text = "Select a card, then set slot A or B.";
    }

    private void SelectCard(int slot)
    {
        int index = _page * PageSize + slot;
        if (index >= Catalog.Length) return;
        _selectedEntry = Catalog[index];
        _matches.Text = $"{Catalog.Length} {(Catalog.Length == 1 ? "match" : "matches")} · Selected: {_selectedEntry.Name}";
        UpdateGridSelection();
        RefreshComparison();
    }

    private void UpdateGridSelection()
    {
        for (int i = 0; i < _cards.Length && _page * PageSize + i < Catalog.Length; i++)
        {
            var card = _cards[i];
            bool selected = _selectedEntry == Catalog[_page * PageSize + i];
            card.Modulate = _selectedEntry == null || selected ? Colors.White : new Color("c4cbd6");
        }
    }

    private void RefreshComparison()
    {
        for (int i = 0; i < 2; i++)
        {
            var entry = _comparison[i];
            _pinButtons[i].Disabled = _selectedEntry == null || _selectedEntry == entry || _selectedEntry == _comparison[1 - i];
            _clearPins[i].Disabled = entry == null;
            _comparisonArt[i].Visible = entry != null;
            _comparisonName[i].Text = entry?.Name ?? "Empty slot";
            _comparisonMeta[i].Text = entry == null ? "" :
                $"{(entry.Artifact.HasValue ? $"Artifact · {entry.Category}" : entry.Category)}\n{entry.Rarity?.Rarity}\n{entry.Price} coins";
            _comparisonEffect[i].Text = entry?.Effect ?? "";
            _comparisonEffect[i].ScrollToLine(0);
            if (entry != null)
                _comparisonArt[i].Display(entry, entry.Artifact is Artifact artifact ? _profile?.ArtifactAt(artifact) : null);
        }
    }
}
