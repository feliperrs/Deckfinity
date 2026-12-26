using Godot;
using System.Collections.Generic;
using System.Linq;

public record BattleHand(string Combination, decimal Damage,
    [property: System.Text.Json.Serialization.JsonConverter(typeof(PrestigeJsonConverter))] System.Numerics.BigInteger ExactDamage = default)
{
    [System.Text.Json.Serialization.JsonIgnore] public System.Numerics.BigInteger DamageAmount => ExactDamage > 0 ? ExactDamage : new System.Numerics.BigInteger(Damage);
}

public partial class Game
{
    private readonly List<BattleHand> _battleHands = new();
    private Control _defeat;
    private Button _retry;

    private void SetupDefeat()
    {
        _defeat = Place(new ColorRect
        {
            Color = new Color("821632b9"), Visible = false, ZIndex = 10,
            MouseFilter = MouseFilterEnum.Stop, FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Enabled
        }, "Defeat", 0, 0, 960, 540);
        var panel = Place(new Panel(), "Panel", 228, 15, 504, 510, _defeat);
        var frame = CardStyle("101b30");
        frame.SetBorderWidthAll(3);
        frame.BorderColor = new Color("e8c4ac");
        frame.ShadowSize = 10;
        panel.AddThemeStyleboxOverride("panel", frame);

        void Text(string name, string text, int x, int y, int width, int size, string color)
        {
            var label = Place(new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center },
                name, x, y, width, 0, _defeat);
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", new Color(color));
        }

        Text("Title", "GAME OVER", 228, 23, 504, 44, "ff625e");
        var title = _defeat.GetNode<Label>("Title");
        title.AddThemeFontOverride("font", UiTypography.Display);
        title.AddThemeColorOverride("font_shadow_color", new Color("040914"));
        title.AddThemeConstantOverride("shadow_offset_y", 4);
        Text("Reason", "", 228, 87, 504, 16, "f3d6c3");

        void Row(string key, string caption, int y, int width, int split, string color)
        {
            var strip = Place(new Panel(), key + "Strip", 248, y, width, 37, _defeat);
            strip.AddThemeStyleboxOverride("panel", CardStyle("31415b"));
            var value = Place(new Panel(), key + "Box", 248 + split, y + 3, width - split - 3, 31, _defeat);
            value.AddThemeStyleboxOverride("panel", CardStyle("091424"));
            Text(key + "Label", caption, 248, y + 7, split, 15, "eff5ff");
            Text(key, "", 248 + split, y + 6, width - split - 3, 16, color);
        }

        Row("Best", "Best hit", 122, 464, 182, "ffdb77");
        Row("Frequent", "Most played hand", 165, 464, 182, "faf6df");
        Row("Battle", "Battle reached", 215, 264, 152, "ffdb77");
        Row("Damage", "Damage dealt", 258, 264, 152, "ffa698");
        Row("HP", "Enemy HP", 301, 264, 152, "ff7872");
        Row("Played", "Cards played", 344, 264, 152, "83dafa");
        Row("Discarded", "Cards discarded", 387, 264, 152, "acded9");

        var enemy = Place(new Panel(), "Enemy", 522, 215, 190, 209, _defeat);
        enemy.AddThemeStyleboxOverride("panel", CardStyle("233550"));
        Text("DefeatedBy", "Defeated by", 522, 222, 190, 15, "d7e5ff");
        Text("Name", "", 522, 245, 190, 20, "ffda8a");
        Place(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.LinearWithMipmaps },
            "Portrait", 539, 277, 156, 137, _defeat);
        ActionButton("MainMenu", "Main Menu", 248, 447, 216, 54, "234864", _defeat).Pressed += OnBackPressed;
        _retry = ActionButton("Retry", "Try Again", 476, 447, 236, 54, "ad343f", _defeat);
        _retry.Pressed += OnResetPressed;
    }

    private void ShowDefeat()
    {
        void Set(string name, string value) => _defeat.GetNode<Label>(name).Text = value;
        var enemy = _challenge.Opponent;
        Set("Reason", $"{_challenge.WorldDisplay(_challenge.WorldNumber)} · " +
            (_playsRemaining == 0 ? "No plays left" : "No cards left"));
        Set("Battle", _challenge.BattleDisplay);
        Set("Damage", EndlessCampaign.DisplayNumber(_damageDealt));
        Set("HP", $"{EndlessCampaign.DisplayNumber(System.Numerics.BigInteger.Max(0, enemy.Health - _damageDealt))} / {EndlessCampaign.DisplayNumber(enemy.Health)}");
        Set("Played", (_recycledPlayed + _playedCards.Count).ToString());
        Set("Discarded", (_recycledDiscarded + _discardedCards.Count).ToString());
        Set("Name", enemy.Name);
        _defeat.GetNode<TextureRect>("Portrait").Texture = EnemyPortrait(_challenge.Number);

        // Earlier saves lack per-play history. Avoid displaying a partial record.
        bool complete = _battleHands.Count == BattlePlayLimit - _playsRemaining;
        var best = _battleHands.MaxBy(hand => hand.DamageAmount);
        var frequent = _battleHands.GroupBy(hand => hand.Combination).MaxBy(group => group.Count());
        Set("Best", complete && best != null ? $"{best.Combination}  ·  {EndlessCampaign.DisplayNumber(best.DamageAmount)} damage" : "—");
        Set("Frequent", complete && frequent != null ? $"{frequent.Key}  ({frequent.Count()})" : "—");
        _retry.GrabFocus(hideFocus: true);
    }
}
