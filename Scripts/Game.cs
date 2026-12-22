using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class Game : CenterContainer
{
    private const int PlayCardLimit = 5;
    private static DeckKind _requestedDeck = DeckKind.Standard;
    private static int _requestedDifficulty = 1;
    private static CampaignMode _requestedMode = CampaignMode.Classic;
    private static System.Guid? _requestedSeed;
    private static int _requestedGeneratorVersion = ProceduralCampaign.Version;
    internal static void SelectNextDeck(DeckKind kind, int difficulty = 1, CampaignMode mode = CampaignMode.Classic, System.Guid? seed = null, int generatorVersion = ProceduralCampaign.Version)
    {
        _requestedDeck = kind;
        _requestedDifficulty = difficulty;
        _requestedMode = mode;
        _requestedSeed = seed;
        _requestedGeneratorVersion = generatorVersion;
    }
    private int SelectionLimit => CanDiscard ? _challenge.DiscardCardLimit : PlayCardLimit;
    private bool CanPlaySelection => HasValidSelection() && _selectedCards.Count <= PlayCardLimit;
    private int _playsRemaining;
    private System.Numerics.BigInteger _damageDealt;
    private ChallengeState _state;
    private ScoreChallenge _challenge = new();
    private Button _playHandButton;
    private int _discardsRemaining;
    private Button _discardButton;
    private readonly List<Card> _selectedCards = new();
    private Deck _deck;
    private List<Card> _hand;

    public override void _Ready()
    {
        SetupBattle();
        SetupVictory();
        SetupDefeat();
        SetupMap();
        _playHandButton.Pressed += OnPlayHandPressed;

        _discardButton.Pressed += OnDiscardPressed;
        SetupShop();
        SetupMenu();
        SetupDeckViewer();
        SetupPokerHands();
        DeckKind selected = _requestedDeck;
        _requestedDeck = DeckKind.Standard;
        int difficulty = _requestedDifficulty;
        _requestedDifficulty = 1;
        CampaignMode mode = _requestedMode;
        System.Guid? seed = _requestedSeed;
        int generatorVersion = _requestedGeneratorVersion;
        _requestedGeneratorVersion = ProceduralCampaign.Version;
        _requestedMode = CampaignMode.Classic;
        _requestedSeed = null;
        if (RunSave.Exists)
            RestoreRun();
        else
        {
            _challenge.SetDifficultyForNewRun(difficulty);
            _challenge.SetCampaignForNewRunVersion(mode, seed, generatorVersion);
            _challenge.EnableRarityEventsForNewRun();
            _challenge.InitializeDeck(selected);
            StartRun();
        }
    }

    private void OnResetPressed()
    {
        if (!FlushStatistics(true)) return;
        if (_state == ChallengeState.ChallengeCleared)
        {
            ShowMap();
            return;
        }
        if (_state == ChallengeState.Shopping)
        {
            int previous = _challenge.Number;
            _challenge.Advance();
            if (_challenge.Number == previous) return;
        }
        else if (_state == ChallengeState.GameOver || _state == ChallengeState.Victory)
        {
            DeckKind selected = _challenge.ActiveDeck.Kind;
            int difficulty = _challenge.Difficulty;
            CampaignMode mode = _challenge.Mode;
            _challenge = new ScoreChallenge();
            _challenge.SetCampaignForNewRun(mode);
            _challenge.EnableRarityEventsForNewRun();
            _challenge.SetDifficultyForNewRun(difficulty);
            _challenge.InitializeDeck(selected);
            _bagPage = 0;
            StartRun();
            return;
        }
        else if (_state == ChallengeState.Map) return;

        ResetDeck();
    }

    private void StartRun()
    {
        _challenge.BeginStatistics();
        StartStatisticsClock();
        SyncEquipment();
        _deck = new Deck(System.Array.Empty<Card>());
        _hand = new List<Card>();
        _selectedCards.Clear();
        _battleHands.Clear();
        _playedCards.Clear();
        _discardedCards.Clear();
        _recycledPlayed = _recycledDiscarded = 0;
        _playsRemaining = _discardsRemaining = 0;
        _damageDealt = 0;
        ShowMap();
    }

    private void ResetDeck()
    {
        ClearShopSelection();
        if (_state != ChallengeState.Playing)
        {
            SyncEquipment();
            SyncActiveSkillLoadout();
        }
        _state = ChallengeState.Playing;
        _battleHands.Clear();
        _challenge.ClearScoredCards();
        _challenge.BattleSpells = new();
        _playedCards.Clear();
        _discardedCards.Clear();
        _recycledPlayed = _recycledDiscarded = 0;
        _deck = _challenge.CreateDeck();
        _deck.Shuffle();
        _hand = _deck.Deal(_challenge.HandLimit);
        _challenge.RecordBattleStart();
        foreach (var card in _hand) _challenge.RecordDraw(card);
        _damageDealt = 0;
        _playsRemaining = _challenge.PlayLimit + _challenge.ActiveSkills.AddedPlays;
        _discardsRemaining = _challenge.Opponent.DiscardLimit(_challenge.DiscardLimit) + _challenge.ActiveSkills.AddedDiscards;
        _selectedCards.Clear();
        var draws = _hand.Select((card, index) => (Card: card, Before: _deck.Cards.Count + _hand.Count - index)).ToList();
        ShowHand();
        if (_rankChoice == null)
            AnimateDealtCards(new Dictionary<Card, (Vector2 Position, float Angle, Vector2 Scale)>(), draws);
    }

    private bool HasValidSelection()
    {
        return _selectedCards.Count > 0 && _selectedCards.Count <= SelectionLimit;
    }

    private void OnPlayHandPressed()
    {
        if (_animatingHand || _state != ChallengeState.Playing || _playsRemaining == 0 || !CanPlaySelection)
            return;

        AnimateAttack();
    }

    private bool CanDiscard => _discardsRemaining > 0 || _challenge.FreeFirstDiscard || _challenge.ActiveSkills.FreeDiscardReady;

    private void OnDiscardPressed()
    {
        if (_animatingHand || _state != ChallengeState.Playing || !CanDiscard || !HasValidSelection())
            return;

        AnimateDiscard();
    }

    private int _recycledPlayed, _recycledDiscarded;

    private void RecycleIfEmpty(bool intervention = false)
    {
        if (_deck.Cards.Count != 0 || (!intervention && !_challenge.Artifacts.Contains(Artifact.InfinityCore)) ||
            (_playedCards.Count == 0 && _discardedCards.Count == 0)) return;

        // Only survivors enter these piles. Rebuild from printed suits and permanent upgrades.
        _deck = new Deck(_playedCards.Concat(_discardedCards).Select(card => card.RunCopy().CreateCopy()));
        _deck.Shuffle();
        _recycledPlayed += _playedCards.Count;
        _recycledDiscarded += _discardedCards.Count;
        _challenge.BattleSpells.LastDiscard = 0;
        _playedCards.Clear();
        _discardedCards.Clear();
    }

    private void ReplaceSelectedCards(List<(Card Card, int Before)> draws)
    {
        _hand.RemoveAll(card => _selectedCards.Contains(card));
        _selectedCards.Clear();
        RefillAfterRemoval(draws);
    }

    private void RefillAfterRemoval(List<(Card Card, int Before)> draws = null)
    {
        RecycleIfEmpty();
        _challenge.ConvertDiscards(_damageDealt, _hand.Count > 0 || _deck.Cards.Count > 0,
            ref _playsRemaining, ref _discardsRemaining);
        _state = _challenge.Evaluate(_damageDealt, _playsRemaining, _hand.Count, _deck.Cards.Count);
        // Phoenix Heart has already had its chance to win outright.
        if (_state == ChallengeState.GameOver && _challenge.TryIntervene(
            _hand.Count + _deck.Cards.Count + _playedCards.Count + _discardedCards.Count > 0, ref _playsRemaining))
        {
            if (_hand.Count == 0) RecycleIfEmpty(intervention: true);
            _state = ChallengeState.Playing;
        }
        if (_state == ChallengeState.GameOver)
            _challenge.RecordBattleResult(false);
        if (_state is ChallengeState.ChallengeCleared or ChallengeState.Victory)
            _challenge.AwardVictory(_playsRemaining, _discardsRemaining, _hand,
                _battleHands.LastOrDefault()?.Combination, usedDiscard: _recycledDiscarded + _discardedCards.Count > 0);

        if (_state is ChallengeState.ChallengeCleared or ChallengeState.Victory)
            _challenge.BattleSpells = new();
        while (_state == ChallengeState.Playing && _hand.Count < BattleHandLimit && _deck.Cards.Count > 0)
        {
            int before = _deck.Cards.Count;
            foreach (var card in _deck.Deal(BattleHandLimit - _hand.Count))
            {
                draws?.Add((card, before--));
                _hand.Add(card);
                _challenge.RecordDraw(card);
            }
            RecycleIfEmpty();
        }
        ShowHand(true);
    }

    private void ShowHand(bool animateReward = false)
    {
        if (_state == ChallengeState.Playing && ShowChameleonChoice()) return;
        bool won = _state is ChallengeState.ChallengeCleared or ChallengeState.Victory;
        bool lost = _state == ChallengeState.GameOver;
        SetScreen(_state == ChallengeState.Playing || lost, won);
        _defeat.Visible = lost;
        _battle.FocusBehaviorRecursive = lost ? FocusBehaviorRecursiveEnum.Disabled : FocusBehaviorRecursiveEnum.Inherited;
        if (won)
        {
            ShowVictory(animateReward);
            return;
        }
        if (_state is ChallengeState.Shopping or ChallengeState.Map) return;

        _hand = (_sortBySuit ? _hand.OrderBy(card => card.Suit).ThenByDescending(card => card.Rank) :
            _hand.OrderByDescending(card => card.Rank)).ToList();
        var enemy = _challenge.Opponent;
        RenderBattle(enemy, enemy.Health - _damageDealt);
        if (lost) ShowDefeat();
    }

    private void OnCardToggled(Card card, bool selected)
    {
        if (selected)
            _selectedCards.Add(card);
        else
            _selectedCards.Remove(card);

        UpdateSelection();
    }

    private BattleContext CurrentBattle => new(_damageDealt, _discardsRemaining,
        _battleHands.Count, _battleHands.LastOrDefault()?.Combination,
        _playsRemaining, _recycledDiscarded + _discardedCards.Count > 0);

    private void UpdateSelection()
    {
        ScorePreview preview;
        var activeArtifacts = new HashSet<int>();
        int scoringCount = 0;
        var battle = CurrentBattle;
        if (_selectedCards.Count > PlayCardLimit)
        {
            preview = new ScorePreview("Discard only", 0, 0, 0);
            _scoring.Clear();
        }
        else
        {
            preview = _challenge.ScoreHand(_selectedCards, out var scoring, _hand,
                playsRemaining: _playsRemaining, battle: battle, activeArtifactSlots: activeArtifacts);
            _scoring = scoring.ToHashSet();
            scoringCount = scoring.Length;
        }
        var hit = _challenge.ResolveHit(preview, battle, _selectedCards.Count, scoringCount);
        RenderPreview(preview, hit);
        HighlightBattleArtifacts(activeArtifacts);
        _playHandButton.Disabled = _animatingHand || _playsRemaining == 0 || !CanPlaySelection;
        _discardButton.Disabled = _animatingHand || !CanDiscard || !HasValidSelection();
        _clearSelection.Disabled = _animatingHand || _selectedCards.Count == 0;
        _sortRank.Disabled = _animatingHand || !_sortBySuit;
        _sortSuit.Disabled = _animatingHand || _sortBySuit;
        ArrangeCards();
        RefreshConsumables();
        RefreshActiveSkillButtons();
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
