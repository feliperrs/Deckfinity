using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class Game : CenterContainer
{
    private const int SelectionLimit = 5;
    private readonly Dictionary<Upgrade, (Button Button, string Description)> _offers = new();
    private int _playsRemaining;
    private int _damageDealt;
    private ChallengeState _state;
    private ScoreChallenge _challenge = new();
    private Button _resetButton;
    private Button _playHandButton;
    private int _discardsRemaining;
    private Button _discardButton;
    private readonly List<Card> _selectedCards = new();
    private Deck _deck;
    private List<Card> _hand;

    public override void _Ready()
    {
        AddOffer(Upgrade.ExtraPlay, "Extra Play", "+1 play");
        AddOffer(Upgrade.ExtraDiscard, "Extra Discard", "+1 discard");
        AddOffer(Upgrade.BiggerHand, "Bigger Hand", "+1 card in hand");
        SetupBattle();
        _playHandButton.Pressed += OnPlayHandPressed;

        _discardButton.Pressed += OnDiscardPressed;
        _resetButton = GetNode<Button>("Layout/Actions/ResetButton");
        var backButton = GetNode<Button>("Layout/Actions/BackButton");
        _resetButton.Pressed += OnResetPressed;
        backButton.Pressed += OnBackPressed;
        SetupMenu();
        SetupDeckViewer();
        SetupPokerHands();
        if (RunSave.Exists)
            RestoreRun();
        else
            ResetDeck();
    }

    private void AddOffer(Upgrade item, string name, string benefit)
    {
        var button = new Button
        {
            Name = item.ToString(),
            CustomMinimumSize = new Vector2(460, 48),
            Text = $"{name}  ·  {benefit}  ·  {Shop.Price(item)} coins"
        };
        button.Pressed += () =>
        {
            if (_state == ChallengeState.Shopping && _challenge.TryPurchase(item))
                ShowShop();
        };
        _offers.Add(item, (button, button.Text));
        GetNode<VBoxContainer>("Layout/Shop").AddChild(button);
    }

    private void ShowShop()
    {
        _state = ChallengeState.Shopping;
        GetNode<Label>("Layout/Title").Text = "Shop";
        GetNode<Label>("Layout/Target").Text = "Upgrades last for this run. Buy each once per visit.";
        GetNode<Label>("Layout/TotalScore").Text = $"Coins: {_challenge.Coins}";
        var next = _challenge.NextOpponent;
        GetNode<Label>("Layout/Stats").Text =
            $"Next: {next.Name}  ·  {_challenge.MaxPlays} plays  ·  {next.DiscardLimit(_challenge.MaxDiscards)} discards  ·  {_challenge.HandSize} cards";
        GetNode<Label>("Layout/Reward").Hide();
        GetNode<VBoxContainer>("Layout/Shop").Show();
        foreach (var (item, offer) in _offers)
        {
            bool sold = _challenge.CurrentShop.IsSold(item);
            offer.Button.Disabled = sold || _challenge.Coins < Shop.Price(item);
            offer.Button.Text = sold ? offer.Description + "  (Purchased)" : offer.Description;
        }
        _resetButton.Text = "Next Battle";
        _resetButton.GrabFocus();
    }

    private void OnResetPressed()
    {
        if (_state == ChallengeState.ChallengeCleared)
        {
            ShowShop();
            return;
        }
        if (_state == ChallengeState.Shopping)
            _challenge.Advance();
        else if (_state == ChallengeState.GameOver || _state == ChallengeState.Victory)
            _challenge = new ScoreChallenge();

        ResetDeck();
    }

    private void ResetDeck()
    {
        _state = ChallengeState.Playing;
        GetNode<VBoxContainer>("Layout/Shop").Hide();
        _playedCards.Clear();
        _discardedCards.Clear();
        _deck = new Deck();
        _deck.Shuffle();
        _hand = _deck.Deal(_challenge.HandSize);
        _damageDealt = 0;
        _playsRemaining = _challenge.MaxPlays;
        _discardsRemaining = _challenge.Opponent.DiscardLimit(_challenge.MaxDiscards);
        _selectedCards.Clear();
        ShowHand();
    }

    private bool HasValidSelection()
    {
        return _selectedCards.Count > 0 && _selectedCards.Count <= SelectionLimit;
    }

    private void OnPlayHandPressed()
    {
        if (_state != ChallengeState.Playing || _playsRemaining == 0 || !HasValidSelection())
            return;

        _damageDealt += _challenge.Opponent.Resolve(ScoreCalculator.Calculate(_selectedCards)).Damage;
        _playedCards.AddRange(_selectedCards);
        _playsRemaining--;
        ReplaceSelectedCards();
    }

    private void OnDiscardPressed()
    {
        if (_state != ChallengeState.Playing || _discardsRemaining == 0 || !HasValidSelection())
            return;

        _discardedCards.AddRange(_selectedCards);
        _discardsRemaining--;
        ReplaceSelectedCards();
    }

    private void ReplaceSelectedCards()
    {
        _hand.RemoveAll(card => _selectedCards.Contains(card));
        _selectedCards.Clear();
        _state = _challenge.Evaluate(_damageDealt, _playsRemaining, _hand.Count, _deck.Cards.Count);
        if (_state is ChallengeState.Victory or ChallengeState.GameOver)
            ClearSavedRun();
        if (_state is ChallengeState.ChallengeCleared or ChallengeState.Victory)
            _challenge.AwardVictory(_playsRemaining, _discardsRemaining);

        if (_state == ChallengeState.Playing)
            _hand.AddRange(_deck.Deal(_challenge.HandSize - _hand.Count));
        ShowHand();
    }

    private void ShowHand()
    {
        bool playing = _state == ChallengeState.Playing;
        GetNode<Label>("Layout/Title").Text = _state switch
        {
            ChallengeState.ChallengeCleared => "Battle Won!",
            ChallengeState.Victory => "Victory!",
            ChallengeState.GameOver => "Game Over",
            _ => $"Battle {_challenge.Number}/{_challenge.Count}"
        };
        _resetButton.Text = _state switch
        {
            ChallengeState.ChallengeCleared => "Shop",
            ChallengeState.Victory => "Play Again",
            ChallengeState.GameOver => "Try Again",
            _ => "Reset Deck"
        };
        GetNode<Button>("Layout/Actions/BackButton").Text = RunEnded ? "Back" : "Menu (Esc)";
        var enemy = _challenge.Opponent;
        int remaining = System.Math.Max(0, enemy.MaxHp - _damageDealt);
        GetNode<Label>("Layout/Target").Text =
            $"Passive: {enemy.Description}";
        _battle.Visible = playing;
        foreach (string name in new[] { "Title", "Target", "Stats", "TotalScore", "Actions" })
            GetNode<Control>($"Layout/{name}").Visible = !playing;

        _hand = _hand.OrderByDescending(card => card.Rank).ToList();
        GetNode<Label>("Layout/TotalScore").Text = $"{enemy.Name} — {enemy.Category}     HP: {remaining}/{enemy.MaxHp}";
        GetNode<Label>("Layout/Stats").Text =
            $"Plays: {_playsRemaining}/{_challenge.MaxPlays}     Discards: {_discardsRemaining}/{enemy.DiscardLimit(_challenge.MaxDiscards)}     Coins: {_challenge.Coins}";
        var rewardLabel = GetNode<Label>("Layout/Reward");
        var reward = _challenge.Reward;
        rewardLabel.Visible = reward != null;
        if (reward != null)
        {
            rewardLabel.Text =
                $"Base Reward: {reward.BaseReward}\nPlays Bonus: {reward.PlaysBonus}\n" +
                $"Discard Bonus: {reward.DiscardBonus}\nTotal Reward: +{reward.Total}";
        }
        if (playing)
            RenderBattle(enemy, remaining);
        else
            _resetButton.GrabFocus();
    }

    private void OnCardToggled(Card card, bool selected)
    {
        if (selected)
            _selectedCards.Add(card);
        else
            _selectedCards.Remove(card);

        UpdateSelection();
    }

    private void UpdateSelection()
    {
        var preview = ScoreCalculator.Calculate(_selectedCards);
        var hit = _challenge.Opponent.Resolve(preview);
        RenderPreview(preview, hit);
        _playHandButton.Disabled = _playsRemaining == 0 || !HasValidSelection();
        _discardButton.Disabled = _discardsRemaining == 0 || !HasValidSelection();
        ArrangeCards(preview.Combination);
    }

    private static StyleBoxFlat CardStyle(string color)
    {
        return new StyleBoxFlat
        {
            BgColor = new Color(color),
            CornerRadiusTopLeft = 7, CornerRadiusTopRight = 7,
            CornerRadiusBottomLeft = 7, CornerRadiusBottomRight = 7
        };
    }

    private static string GetCardText(Card card)
    {
        string rank = RankLabel(card.Rank);
        string suit = card.Suit switch
        {
            Suit.Spades => "♠",
            Suit.Hearts => "♥",
            Suit.Diamonds => "♦",
            Suit.Clubs => "♣",
            _ => throw new System.ArgumentOutOfRangeException()
        };
        return rank + suit;
    }

    private static string RankLabel(Rank rank) => rank switch
    {
        Rank.Ace => "A",
        Rank.King => "K",
        Rank.Queen => "Q",
        Rank.Jack => "J",
        _ => ((int)rank).ToString()
    };

    private void OnBackPressed()
    {
        if (RunEnded)
            ReturnToMainMenu();
        else
            OpenMenu();
    }
}
