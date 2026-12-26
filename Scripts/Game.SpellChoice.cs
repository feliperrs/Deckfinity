using Godot;
using System;
using System.Linq;

public partial class Game
{
    private void ShowSpellChoice(Consumable item, int? slot)
    {
        if (!CanManageInventory() || (slot.HasValue ? _challenge.CreationBlock(item, true)
            : _challenge.PurchaseBlock(item, true)) != null) return;
        ClearShopSelection();
        _replacementPanel = new ColorRect
        {
            Name = "SpellChoice", CustomMinimumSize = new Vector2(960, 540), ZIndex = 10,
            Color = new Color("030b1ded"), MouseFilter = MouseFilterEnum.Stop
        };
        AddChild(_replacementPanel);
        _battle.FocusBehaviorRecursive = _shopScreen.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        var panel = Place(new Panel(), "Choice", 90, 40, 780, 460, _replacementPanel);
        var style = CardStyle("0b1b30");
        style.BorderColor = new Color("f5c66b");
        style.SetBorderWidthAll(2);
        panel.AddThemeStyleboxOverride("panel", style);
        ShopText(panel, "Title", item.DisplayName(), 0, 14, 780, 27, "ffda85");
        string hint = item switch
        {
            Consumable.Genesis => "Choose a rank and suit for your new card.",
            Consumable.Discovery => "Choose one Artifact.",
            _ => "Choose one Constellation."
        };
        ShopText(panel, "Hint", hint, 0, 60, 780, 16);
        var status = ShopText(panel, "Status", "", 0, 341, 780, 17, "88efcf");
        var cancel = ActionButton("Cancel", "Cancel (Esc)", 145, 390, 225, 44, "70354a", panel);
        string label = slot.HasValue ? "Confirm" : $"Buy & Use · {_challenge.CardPrice(item.Info().Price)}";
        var confirm = ActionButton("Confirm", label, 410, 390, 225, 44, "087759", panel);
        cancel.Pressed += CloseReplacement;
        cancel.GrabFocus(hideFocus: true);
        confirm.Disabled = true;
        ShopOffer choice = null;
        void Select(ShopOffer offer, string name)
        {
            choice = offer;
            status.Text = name;
            confirm.Disabled = false;
        }
        if (item == Consumable.Genesis) BuildGenesis(panel, Select);
        else
        {
            var offers = _challenge.SpellOptions(item);
            var buttons = new Button[offers.Length];
            string ColorFor(int i) => offers[i].Artifact?.Info().Color ?? "14543e";
            for (int i = 0; i < offers.Length; i++)
            {
                int index = i;
                var offer = offers[i];
                var artifact = offer.Artifact?.Info();
                string name = artifact?.Name ?? offer.Consumable.Value.DisplayName();
                string effect = artifact?.Effect ?? _challenge.ConsumableDescription(offer.Consumable.Value);
                var card = ActionButton($"Card{i}", "", 107 + i * 200, 96, 166, 228, ColorFor(i), panel);
                buttons[i] = card;
                card.TooltipText = $"{name}\n{CardRarityCatalog.Label(CardRarityCatalog.Info(offer))}\n{effect}";
                ShopText(card, "Symbol", artifact?.Symbol ?? PackSymbol(PackKind.Constellation), 0, 10, 166, 38, "ffda85");
                void Line(string text, string key, int y, int height, int size)
                {
                    var line = Place(new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart,
                        MouseFilter = MouseFilterEnum.Ignore }, key, 6, y, 154, height, card);
                    line.AddThemeFontSizeOverride("font_size", size);
                }
                Line(name, "Name", 62, 50, 17);
                Line(effect, "Effect", 113, 106, 14);
                if (offer.Artifact is Artifact artifactId)
                {
                    foreach (string key in new[] { "Symbol", "Name", "Effect" }) card.GetNode<Label>(key).Hide();
                    ArtifactCardFace.SetPreview(card, artifactId, _challenge.ProgressOf(artifactId), offer.Finish, inset: 5);
                }
                else if (offer.Consumable is Consumable consumable)
                {
                    foreach (string key in new[] { "Symbol", "Name", "Effect" }) card.GetNode<Label>(key).Hide();
                    ArtifactCardFace.SetConsumablePreview(card, consumable, effect, inset: 5,
                        progress: _challenge.MagicProgressAt(MagicCardIdentity.Of(consumable)));
                }
                card.Pressed += () =>
                {
                    Select(offer, name);
                    for (int j = 0; j < buttons.Length; j++) TintCard(buttons[j], ColorFor(j), index == j);
                };
            }
        }
        confirm.Pressed += () =>
        {
            int plays = _challenge.PlayLimit, discards = BattleDiscardLimit;
            if (!_challenge.TryChooseSpell(item, slot, choice, _deck)) return;
            CloseReplacement();
            ReturnFromEmptyPage();
            if (_state == ChallengeState.Shopping) ShowShop();
            else if (item == Consumable.Discovery)
            {
                RecycleIfEmpty();
                RefreshArtifactLimits(plays, discards);
            }
            else ShowHand();
        };
    }

    private void BuildGenesis(Control panel, Action<ShopOffer, string> select)
    {
        Rank? rank = null;
        Suit? suit = null;
        void Preview()
        {
            if (!rank.HasValue || !suit.HasValue) return;
            var card = new PlayingCard(rank.Value, suit.Value);
            SetPlayingCardPreview(panel, card, new Vector2(339, 94), 1.1f);
            select(new ShopOffer(Playing: card), $"{RankLabel(card.Rank)} of {card.Suit}");
        }
        void Row(string key, string[] labels, int width, int y, Action<int> pick)
        {
            var buttons = new Button[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                int x = 390 - labels.Length * width / 2 + i * width;
                var button = ActionButton($"{key}{i}", labels[i], x + 3, y, width - 6, 37, "115367", panel);
                buttons[i] = button;
                button.Pressed += () =>
                {
                    pick(index);
                    for (int j = 0; j < buttons.Length; j++)
                        TintCard(buttons[j], index == j ? "087759" : "115367", index == j);
                    Preview();
                };
            }
        }
        var ranks = Enum.GetValues<Rank>().Reverse().ToArray();
        var suits = Enum.GetValues<Suit>();
        Row("Rank", ranks.Select(RankLabel).ToArray(), 54, 246, i => rank = ranks[i]);
        Row("Suit", suits.Select(s => s.ToString()).ToArray(), 142, 293, i => suit = suits[i]);
    }
}
