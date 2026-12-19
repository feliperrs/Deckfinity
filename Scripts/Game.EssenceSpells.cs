using Godot;

public partial class Game
{
    private void ShowEssenceTargets(Consumable spell, int? slot)
    {
        if (!CanManageInventory()) return;
        ClearShopSelection();
        bool cardsAllowed = _state == ChallengeState.Playing && spell != Consumable.Abyss;
        _replacementPanel = new ColorRect
        {
            Name = "EssenceTargets", CustomMinimumSize = new Vector2(960, 540),
            ZIndex = 10, Color = new Color("030b1ded"), MouseFilter = MouseFilterEnum.Stop
        };
        AddChild(_replacementPanel);
        _battle.FocusBehaviorRecursive = _shopScreen.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        var panel = _replacementPanel;
        ShopText(panel, "Title", spell.DisplayName(), 0, 12, 960, 26, "ffda85");
        ShopText(panel, "Effect", spell.Info().Description, 0, 50, 960, 16);
        var status = ShopText(panel, "Status", "Choose a target.", 0, 421, 960, 17, "96f5df");
        var cancel = ActionButton("Cancel", "Cancel (Esc)", 253, 466, 214, 44, "70354a", panel);
        var confirm = ActionButton("Confirm", "Apply", 493, 466, 214, 44, "087759", panel);
        cancel.Pressed += CloseReplacement;
        cancel.GrabFocus(hideFocus: true);
        confirm.Disabled = true;
        Card card = null;
        Artifact? artifact = null;
        int artifactIndex = -1;
        Button chosen = null;
        bool replacing = false;
        string cost = slot.HasValue ? "" : $" · {_challenge.CardPrice(spell.Info().Price)} coins";

        void AddTarget(int index, int count, int y, Card candidate, Artifact? item)
        {
            bool owned = item.HasValue;
            var current = owned ? _challenge.EssenceAt(index) : (ArtifactEssence)candidate.Essence;
            string block = spell.TargetBlock(current, owned, _challenge.Artifacts.Count >= _challenge.ArtifactSlots);
            string name = owned ? item.Value.Info().Name : $"{RankLabel(candidate.Rank)} of {candidate.Suit}";
            float step = Mathf.Min(104f, 920f / count);
            float scale = Mathf.Min(0.9f, (step - 6) / HandCardSize.X);
            float x = 480 + (index - (count - 1) / 2f) * step - HandCardSize.X * scale / 2;
            var button = ActionButton((owned ? "Artifact" : "Card") + index, "", 0, 0, 92, 126,
                owned ? item.Value.Info().Color : "ffffff", panel);
            button.Position = new Vector2(x, y);
            button.Scale = Vector2.One * scale;
            if (owned)
            {
                var info = item.Value.Info();
                ShopText(button, "Symbol", info.Symbol, 0, 20, 92, 32);
                ShopText(button, "Name", info.Name.Replace("Treasure Chest", "Chest").Replace("Forbidden Knowledge", "Forbidden\nKnowledge"),
                    0, 72, 92, info.Name.Length > 9 ? 12 : 16);
            }
            else AddCardFace(button, candidate);
            button.TooltipText = block ?? name;
            if (block != null) button.Modulate = new Color("9096a6");
            ShopText(panel, button.Name + "Mark", current == ArtifactEssence.None ? "—" : current.ToString(),
                Mathf.RoundToInt(x + 46 * scale - step / 2), y + 115, (int)step, 13, "a6c9ea");
            void Select()
            {
                if (chosen != null) chosen.Position += Vector2.Down * 7;
                chosen = button;
                chosen.Position += Vector2.Up * 7;
                card = candidate;
                artifact = item;
                artifactIndex = owned ? index : -1;
                replacing = current != ArtifactEssence.None;
                var incoming = spell.FixedEssence()?.ToString() ?? "Random Essence";
                status.Text = block ?? $"{name}    ·    {current}  →  {incoming}";
                confirm.Disabled = block != null;
                confirm.Text = (replacing ? "Replace" : "Apply") + cost;
            }
            button.Pressed += Select;
            if (!owned && _selectedCards.Count == 1 && _selectedCards[0] == candidate) Select();
        }

        if (cardsAllowed)
        {
            ShopText(panel, "HandTitle", "HAND", 0, 78, 960, 14, "ffda85");
            for (int i = 0; i < _hand.Count; i++) AddTarget(i, _hand.Count, 106, _hand[i], null);
        }
        int top = cardsAllowed ? 247 : 147;
        var items = _challenge.Artifacts;
        ShopText(panel, "ArtifactsTitle", items.Count == 0 ? "No Artifacts owned" : "ARTIFACTS",
            0, top, 960, 14, "ffda85");
        for (int i = 0; i < items.Count; i++) AddTarget(i, items.Count, top + 28, null, items[i]);
        confirm.Pressed += () =>
        {
            if (!_challenge.TryCastEssence(spell, slot, _hand, _selectedCards, card, artifact, replacing, artifactIndex)) return;
            CloseReplacement();
            if (_state == ChallengeState.Shopping) ShowShop();
            else ShowHand();
        };
    }
}
