using Godot;
using System.Text.Json.Serialization;

public sealed class BattleSpellState
{
    public int Plays { get; set; }
    public int Discards { get; set; }
    public int HandSize { get; set; }
    public int LastDiscard { get; set; }
    public int Points { get; set; }
    public int Mult { get; set; }
    public decimal Factor { get; set; } = 1;

    public void ClearNextPlay()
    {
        Points = Mult = 0;
        Factor = 1;
    }
}

public partial class ScoreChallenge
{
    [JsonInclude] internal BattleSpellState BattleSpells { get; set; } = new();

    internal void FinishBattleSpell(int slot) => FinishCast(Consumables[slot], slot);
}

public partial class Game
{
    private int BattleHandLimit => _challenge.HandLimit + _challenge.BattleSpells.HandSize;
    private int BattlePlayLimit => _challenge.PlayLimit + _challenge.BattleSpells.Plays + _challenge.ActiveSkills.AddedPlays;

    private string BattleSpellBlock(Consumable item)
    {
        if (_state != ChallengeState.Playing) return "Use in battle only";
        return item switch
        {
            Consumable.LastStand when _playsRemaining != 1 => "Requires exactly 1 play left",
            Consumable.Rewind when _challenge.BattleSpells.LastDiscard <= 0 ||
                _challenge.BattleSpells.LastDiscard > _discardedCards.Count => "No discard to return",
            Consumable.Reshuffle when _deck.Cards.Count < 2 => "Requires 2 cards in the deck",
            Consumable.Foresight or Consumable.Expansion when _deck.Cards.Count == 0 => "Empty deck",
            _ => null
        };
    }

    private void CastBattleSpell(int slot)
    {
        var item = _challenge.Consumables[slot];
        if (BattleSpellBlock(item) != null) return;
        var spells = _challenge.BattleSpells;
        switch (item)
        {
            case Consumable.SecondWind:
                spells.Plays++;
                _playsRemaining++;
                break;
            case Consumable.FreshStart:
                spells.Discards += 2;
                _discardsRemaining += 2;
                break;
            case Consumable.Expansion: spells.HandSize += 2; break;
            case Consumable.Overload: spells.Points += 100; break;
            case Consumable.Amplify: spells.Mult += 10; break;
            case Consumable.Surge: spells.Factor *= 2; break;
            case Consumable.LastStand: spells.Factor *= 3; break;
            case Consumable.Rewind:
                // Only the newest batch is eligible. Preserve the cumulative discard count.
                int start = _discardedCards.Count - spells.LastDiscard;
                foreach (var card in _discardedCards.GetRange(start, spells.LastDiscard))
                    _deck.InsertRandomly(card.RunCopy().CreateCopy());
                _discardedCards.RemoveRange(start, spells.LastDiscard);
                _recycledDiscarded += spells.LastDiscard;
                spells.LastDiscard = 0;
                break;
            case Consumable.Reshuffle: _deck.Shuffle(); break;
            case Consumable.Foresight: break;
            default: return;
        }
        switch (item)
        {
            case Consumable.SecondWind: _challenge.AddStat("Spells", item, "Plays granted", 1); break;
            case Consumable.FreshStart: _challenge.AddStat("Spells", item, "Discards granted", 2); break;
            case Consumable.Expansion: _challenge.AddStat("Spells", item, "Hand size granted", 2); break;
            case Consumable.Overload: _challenge.AddStat("Spells", item, "Points granted", 100); break;
            case Consumable.Amplify: _challenge.AddStat("Spells", item, "Multiplier granted", 10); break;
        }
        _challenge.FinishBattleSpell(slot);
        ReturnFromEmptyPage();
        if (item == Consumable.Expansion) RefillAfterRemoval();
        else ShowHand();
        if (item == Consumable.Foresight) ShowForesight();
    }

    private void ShowForesight()
    {
        _replacementPanel = new ColorRect
        {
            Name = "Foresight", CustomMinimumSize = new Vector2(960, 540), ZIndex = 10,
            Color = new Color("030b1de8"), MouseFilter = MouseFilterEnum.Stop
        };
        AddChild(_replacementPanel);
        _battle.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        var panel = Place(new Panel(), "Forecast", 180, 116, 600, 308, _replacementPanel);
        var style = CardStyle("0b1b30");
        style.BorderColor = new Color("f5c66b");
        style.SetBorderWidthAll(2);
        panel.AddThemeStyleboxOverride("panel", style);
        ShopText(panel, "Title", "Foresight", 0, 12, 600, 25, "ffda83");
        ShopText(panel, "Order", "Draw order from left to right", 0, 50, 600);
        int count = System.Math.Min(5, _deck.Cards.Count);
        for (int i = 0; i < count; i++)
        {
            int x = 300 - count * 54 + 8 + i * 108;
            var paper = Place(new Panel(), $"Card{i}", x, 86, 92, 126, panel);
            paper.AddThemeStyleboxOverride("panel", CardStyle("ffffff"));
            AddCardFace(paper, _deck.Cards[i]);
            ShopText(panel, $"Order{i}", i == 0 ? "NEXT" : $"{i + 1}", x, 215, 92, 14, "88efcf");
        }
        var close = ActionButton("Close", "Back (Esc)", 200, 249, 200, 39, "115367", panel);
        close.Pressed += CloseReplacement;
        close.GrabFocus(hideFocus: true);
    }
}
