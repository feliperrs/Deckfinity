# Deckfinity — Game Design Document

**Version** 0.1.143 · **Started** 2026-12-17 · **Phase** Pre-production

Working tagline — *52 Cards. Infinite Possibilities.*

## 1. Game concept

Deckfinity is a roguelike deckbuilder with RPG elements. Players form traditional poker hands to beat score challenges, choose routes through three worlds, and develop their decks over multiple runs. Individual cards can grow over time, giving players reasons to revisit familiar hands and try new strategies.

| Decision | Direction |
| --- | --- |
| Initial platform and store | Windows PC via Steam |
| Business model | One-time purchase, no microtransactions |
| Visual direction | Original retro pixel art |
| Primary inspiration | Balatro |
| Primary language | English |
| Intended license | Proprietary |

## 2. Design pillars

| Pillar | Player experience |
| --- | --- |
| Replayability | Face different choices from run to run. |
| Progression | Carry meaningful progress into future runs. |
| Freedom | Explore different combinations and strategies. |
| Collection | Discover content and develop it over time. |
| Longevity | Pursue short-, medium-, and long-term goals. |
| Strategy | Make decisions that affect outcomes. |
| Personalization | Develop a distinctive play style. |

## 3. Standard run

A standard run spans three worlds. Each world offers branching routes and ends with a mandatory boss. Encounter counts vary and may increase with difficulty.

**Planned battle flow.** After a non-final victory, the player collects rewards and chooses the next route before entering the shop. The chosen route determines which opponent the shop previews. Selecting **Next Battle** starts that encounter.

After defeating the first and second bosses, the player chooses from three randomly offered worlds. Spending resources refreshes the choices. Defeating the third boss wins the run.

```mermaid
flowchart TD
    A[Start run] --> B[Choose a route in World 1]
    B --> C[Defeat Boss 1]
    C --> D{Choose from three worlds}
    D -->|Spend resources to reroll| D
    D -->|Select one| E[Choose a route in World 2]
    E --> F[Defeat Boss 2]
    F --> G{Choose from three worlds}
    G -->|Spend resources to reroll| G
    G -->|Select one| H[Choose a route in World 3]
    H --> I[Defeat the final boss]
    I --> J[Victory]
```

**Running out of plays.** Apply damage from the last play before checking for defeat. If the enemy reaches zero HP, the player wins the battle. If the enemy survives, the entire run ends immediately, even if discard actions remain. This rule applies to every score challenge, including standard, elite, and boss encounters.

**Deck exhaustion.** When the draw pile is empty, the player can still use the cards in hand while plays remain. No further refills occur. Score the final card before checking for defeat. If the enemy survives when both the draw pile and the hand are empty, the player loses the run even if plays remain.

**Open questions.** How is the first world selected? How many worlds exist? How long should a run last?

### Encounter candidates

**Attack animation.** Played cards move to the center. Each scoring card displays its points. The bonus and effective multiplier appear before impact. A floating damage number, brief enemy shake and animated HP bar precede the refill or result screen.

**Discard animation.** Selected cards slide out. Retained cards move into sorted positions while replacements arrive from the pile. The pile thickness and counter decrease together. An empty pile remains clickable for inspection.

**Playing cards.** White faces have opposite corner indices and smooth suit symbols. Aces have one large central pip. Each court rank has a distinct double-ended illustration for each suit. The deck uses a navy and gold infinity back.

**Battle presentation.** Pixel art ruins and enemy sprites frame the HP bar and passive description. The left sidebar shows resources and damage. Selected cards rise. Gold borders indicate scoring cards and blue borders indicate selected extras. Hover enlarges a card. A tooltip above it shows rank, suit, base points and, when selected, scoring status. The infinity deck opens the deck viewer. No CRT filter is applied.

**Battle prototype.** Each play damages the enemy after applying its fixed passive. The player has no HP. Defeat the enemy by reducing its HP to zero. The prototype uses two normal enemies followed by one boss. Slime (300 HP) takes 90% damage rounded down per play. Goblin (500 HP) removes one discard after upgrades for this battle only. Skeleton King (800 HP) reduces the multiplier by one, with a floor of ×1. Defeating this boss completes the prototype run.

**Planned passives.** Each enemy has one fixed passive. Later, elites will gain one random passive and bosses two. Normal enemies keep only their fixed passive. World routes and additional encounter types remain open.

- Challenges — standard, elite, timed, legendary.
- Services — shop, blacksmith, alchemist, casino, library, mysterious merchant, forge.
- Discoveries — chest, mysterious event, sacrificial altar, mine, portal, secret room.

## 4. Cards and scoring

The starting deck contains 52 standard playing cards, with 13 cards each in spades, hearts, diamonds, and clubs.

Playing Card Packs and individual purchases add permanent copies for the current run without replacing existing cards. Copies share a rank and suit but move independently. For now, five cards of equal rank score as Four of a Kind using four cards.

**Deck reset.** Before each score challenge, gather and shuffle all cards in the player's current deck, including cards played, discarded, or left in hand during the previous challenge. Preserve all acquired deck modifications. Draw the opening hand from this shuffled deck.

**Opening hand.** The game automatically deals 8 cards at the start of each score challenge by default. Players have no manual draw action. Upgrades can change the starting hand size. The maximum hand size remains open.

**Hand display.** After each deal or refill, sort the hand from left to right by rank (A, K, Q, J, 10 through 2). Preview the highest matching combination whenever the selection changes.

**Automatic refill.** After each play or discard, the player keeps all unselected cards and automatically draws until the hand reaches its current target size (8 by default) or the draw pile runs out. For example, playing 4 cards from a hand of 8 with only 2 cards left to draw leaves the player with 6 cards after the refill. The refill itself costs no plays or discard actions.

**Plays and discards.** Each score challenge starts with 4 plays and 4 discard actions by default. Upgrades and other effects can change the number of plays and discard actions.

**Play limit and cost.** The minimum is always 1 card per play. No upgrade or effect can change this minimum. The maximum defaults to 5 cards and can change through upgrades. Each play costs exactly one play action regardless of the number of cards selected.

**Discard limit and cost.** The player can discard 1 to 5 cards at once by default. Upgrades can change the maximum. The minimum stays at 1. Each discard costs exactly one discard action regardless of how many cards the player selects, even after upgrades.

**Discard sequence.** First, the player selects the cards to discard. They can change the selection without removing cards or spending an action. Clicking **Discard** with a valid selection and an available discard action removes all selected cards together, spends one discard action, and triggers the automatic refill.

**Hand selection.** By default, the game scores only the highest-ranking poker hand in a play, even if a lower-ranking hand would earn more points. From lowest to highest, the ranks are High Card, Pair, Two Pair, Three of a Kind, Straight, Flush, Full House, Four of a Kind, Straight Flush, and Royal Flush.

Abilities, upgrades, and artifacts can change which hand scores or allow multiple combinations to score in the same play. For example, A♠, A♥, A♦, K♣, and K♥ score only as a Full House by default. An effect could also award points for Three of a Kind.

**Scoring cards.** By default, only the cards that form the scoring combination contribute points. All selected cards leave the hand, including those that score no points. Upgrades, abilities, or artifacts can allow additional played cards to score.

For example, playing A♠, A♥, 9♣, 7♦, and 3♠ forms a Pair. Only the two aces score by default. If an active effect lets all played cards score, the 9, 7, and 3 also contribute points.

**Overlapping cards.** When multiple combinations score in one play, each combination grants its bonus. By default, each scoring card contributes its individual points only once per play, even if it belongs to several combinations. A special effect can explicitly allow a card to score again.

In the Full House example above, if both Full House and Three of a Kind score, both bonuses apply. Each of the three aces and two kings contributes its points once unless an effect allows repeat scoring.

**Base card values.** Each scoring card contributes the following points before upgrades and other effects, regardless of suit.

| Rank | Base points per card |
| --- | ---: |
| 2 through 10 | Face value |
| Jack, Queen, King | 10 |
| Ace | 11 |

For example, a Full House with three aces and two kings contributes 53 card points (3 × 11 + 2 × 10) before combination bonuses and multipliers.

**Scoring formula.** Add the combination bonus to the card points, then multiply the entire sum.

`Play score = (Card points + Combination bonus) × Multiplier`

**Base combination values.** These approved starting values apply before upgrades and other effects. Playtesting will inform future balance changes.

| Combination | Base bonus | Multiplier |
| --- | ---: | ---: |
| High Card | 5 | ×1 |
| Pair | 10 | ×2 |
| Two Pair | 20 | ×2 |
| Three of a Kind | 30 | ×3 |
| Straight | 35 | ×4 |
| Flush | 40 | ×4 |
| Full House | 50 | ×5 |
| Four of a Kind | 70 | ×7 |
| Straight Flush | 100 | ×10 |
| Royal Flush | 150 | ×15 |

The Full House above scores (53 + 50) × 5 = 515 points. A Royal Flush scores (51 + 150) × 15 = 3,015 points.

**Multiple combinations.** When an effect lets several combinations score in one play, add their bonuses to the card points. Count shared cards once unless a separate rule allows repeat scoring. By default, add the multipliers of all scoring combinations. An upgrade, ability, or artifact can explicitly change this operation to multiplication.

For example, if the three aces and two kings score as both Full House and Three of a Kind, the subtotal is 53 + 50 + 30 = 133 points.

- Default rule — 133 × (5 + 3) = 1,064 points.
- With a multiplicative effect — 133 × (5 × 3) = 1,995 points.

### Combination progression

Each of the ten poker hand categories has two levels of its own, independent of individual card progression.

- **Permanent Level** carries over between runs.
- **Run Level** applies only to the current run and resets when the run ends.

For example, improving the Run Level of Pair leaves its Permanent Level and both levels of Two Pair unchanged.

**Permanent experience (XP).** Each hand category earns XP toward its own Permanent Level in three ways.

- Score the combination during play.
- Spend permanent resources on the chosen category.
- Complete challenges specific to that category.

Skills and other modifiers can grant bonus XP.

**Run Level progression.** Each hand category can gain temporary progress through six sources.

- Temporary XP earned by scoring the combination
- Consumable items
- Challenge rewards
- Shop purchases
- Special events
- Skills and artifacts

**XP distribution per play.** By default, only combinations that score earn temporary and permanent XP from a play. If an effect lets multiple combinations score, each earns both types of XP. Skills and artifacts can grant additional XP to other combinations, even if they did not score.

For example, a Full House normally earns XP only for Full House. If an effect also scores Three of a Kind, both categories earn XP. Pair earns none unless another effect grants it XP.

When a run ends in victory or defeat, temporary XP and Run Level gains reset. Permanent XP and Permanent Levels carry over.

**XP gain per play.** Seven factors determine how much XP each eligible hand category earns.

- Base XP for that category
- Rarity of the combination
- Score achieved on the play
- Run difficulty
- Current world
- Bonuses from skills, artifacts, and prestige
- Special event modifiers

Limit the score's contribution so that high-scoring combinations do not gain XP disproportionately fast. The formula, weights, and exact limit remain open for balancing.

**Experience scaling.** Permanent Level and Run Level use independent XP curves. Early levels advance quickly. The XP required for each new level grows moderately in the middle levels and more steeply at higher levels. Prestige and skills may modify XP requirements. Exact values, transition points, and modifier effects remain open for balancing.

**Level-up rewards.** Each level automatically increases the hand category's base point bonus. Specific levels also increase its multiplier or unlock abilities. At selected milestones, players choose an upgrade or receive a special reward. Ordinary level-ups require no player input.

**Permanent upgrade choices.** At selected Permanent Level milestones, players earn points to allocate freely in that hand category's upgrade tree. Each tree has branches and specializations and also accepts points earned through that category's prestige rewards. Players can pay to redistribute allocated points.

**Temporary upgrade choices.** At selected Run Level milestones, players choose one of three random upgrades by default. Players can pay to reroll the options. Skills can increase the number of choices and improve their quality. Selected upgrades last until the run ends.

**Equipment rarity (planned).** The 10 rarity tiers apply exclusively to future equipment. Temporary upgrades and cards, including Artifacts, do not use these tiers. The following names, order, and color treatments are provisional.

| Tier | Name | Color treatment |
| ---: | --- | --- |
| 01 | Common | White |
| 02 | Uncommon | Green |
| 03 | Rare | Blue |
| 04 | Epic | Purple |
| 05 | Legendary | Orange |
| 06 | Mythic | Red |
| 07 | Ancient | Cyan |
| 08 | Divine | Gold |
| 09 | Cosmic | Animated galaxy |
| 10 | Infinite | Animated rainbow |

**Proposed equipment acquisition.** All ten equipment tiers can appear from the first run, although the highest tiers may be extremely rare. Higher difficulty increases the odds of higher tiers, and later worlds offer better rewards. Skills, artifacts, and prestige can improve luck.

Special events can guarantee a minimum rarity. Specific challenges can grant exclusive rewards of a designated rarity. The reward itself can be exclusive while its rarity tier remains available through regular offers.

**Luck system.** Six components influence the player's luck.

| Component | Role |
| --- | --- |
| Base Luck | The player's starting luck. |
| Permanent Luck | Luck earned through progression that carries over between runs. |
| Run Luck | Temporary luck that resets when the run ends. |
| Specific Luck | Luck that applies only to a designated system, such as temporary upgrade offers. |
| Luck Multiplier | Scales luck by a factor. |
| Luck Modifiers | Positive or negative effects from events, skills, and artifacts. |

Luck grows without a hard limit. Its effect starts linear and yields diminishing returns beyond soft caps so that high rarity tiers remain scarce. Skills and artifacts can modify the thresholds and effectiveness of luck. The formula, thresholds, order of operations, and exact probabilities remain open.

Modifier values, detailed visual effects, and use of these tiers for other items remain open. Milestone levels, point awards, upgrade effects, and costs also remain open.

**Level caps and combination prestige.** Each hand category has a maximum Permanent Level of 100. Once the category meets all prestige requirements, the player may prestige it to earn permanent benefits and reset its Permanent Level. Other categories keep their progress. There is no limit to how many times a category can prestige. Run Level has no cap and still resets at the end of each run.

**Prestige availability.** Players can prestige a hand category only from the main menu between runs. If a category becomes eligible during a run, the player must wait until that run ends.

**Excess permanent XP.** Once a hand category reaches Permanent Level 100, a portion of its excess permanent XP is saved for that category to use after its next prestige. Another portion converts into permanent resources. Skills can improve storage and conversion rates. The percentages, resource types, and conversion values remain open. This rule does not affect Run Level XP.

For example, choosing to prestige Pair at level 100 resets its Permanent Level while Two Pair keeps its own level. These rules apply to hand categories only. Individual card prestige remains a separate design decision.

**Combination prestige rewards.** Each prestige can grant a mix of rewards for the chosen hand category.

- Additional base points
- Multiplier increases
- Permanent percentage bonuses
- Points to spend in that category's own upgrade tree
- Special ability unlocks
- Visual changes
- Milestone rewards for reaching specific prestige counts

Prestige counts of 5, 10, 25, 50, and 100 are examples only. Reward amounts, distribution, milestone thresholds, resource costs, challenge objectives, and scoring calculations remain open.

**Progressive retention.** When the player prestiges a hand category, its Permanent Level returns to 1. The category keeps a percentage of the bonuses earned through permanent levels. This percentage increases as the category gains prestige. Skills and other modifiers can increase it further. Permanent prestige rewards remain intact.

The following values illustrate one possible progression. The exact rates and thresholds remain open.

| Prestige count | Level bonuses retained |
| ---: | ---: |
| 1 | 10% |
| 5 | 20% |
| 10 | 30% |
| 25 | 50% |
| 50 | 75% |
| 100 | 100% |

**Progressive prestige requirements.** Each hand category must reach Permanent Level 100 before each prestige. Early prestiges require only that level. Later prestiges progressively add permanent currency, materials, and challenges. Skills may reduce costs or ease specific requirements.

The following ranges illustrate the progression. Exact thresholds, costs, materials, and challenge objectives remain open.

| Target prestige | Additional requirements beyond Permanent Level 100 |
| --- | --- |
| 1–5 | None |
| 6–10 | Permanent currency |
| 11–25 | Permanent currency and materials |
| 26–50 | Permanent currency, materials, and challenges |
| 51+ | Increasing resource requirements and special challenges |

## 5. Permanent progression

Progress carries across runs. The systems below describe design intentions. Their rules and values still need approval.

- **Individual cards.** Explore experience, levels, upgrades, permanent growth, and possible specializations.
- **Card prestige.** Explore progression beyond maximum level, lasting benefits, visual changes, and new upgrade paths.
- **Skill tree.** A large tree is intended to support distinct strategies. The number of skills is open.

| Proposed branch | Focus |
| --- | --- |
| Power | Scoring |
| Multiplication | Combos and multipliers |
| Fortune | Probabilities |
| Economy | Financial resources |
| Wisdom | Experience |
| Mastery | Card specialization |
| Alchemy | Transformations |
| Chaos | Random effects |
| Control | Deck manipulation |
| Ascension | Prestige |
| Sacrifice | Risk and reward |
| Relics | Artifacts |
| Exploration | Routes and worlds |

## 6. Economy

**Defeat panel.** The red overlay shows the cause of defeat, opponent portrait, battle reached and final battle statistics including damage, enemy HP, cards played and discarded, strongest hit and most frequent hand. Try Again starts a fresh run. Main Menu returns home.

**Victory panel.** A centered panel over the arena counts the base reward, unused play bonus and unused discard bonus into the displayed earnings and balance. The v0.0.31 prototype uses a fixed opponent sequence and lets players enter the shop directly before the tally ends. Restored victories show the completed tally. Final victory offers a new run or the main menu.

**Run coins.** The first battle victory awards 3 base coins. The base increases by 1 per battle (3, 4, 5, and so on). Each unused play adds 3 coins and each unused discard adds 1. A victory pays once, including the final battle. Defeat grants no reward. Coins carry over between challenges and reset when a new run starts.

**Shop prototype.** The upgrade system is due for a broader design review. The rules, effects, and prices below describe the working v0.0.18 prototype and remain provisional.

After each intermediate victory, players can buy each upgrade once per visit or continue without purchasing. Each purchase deducts coins immediately. Benefits stack across visits, apply from the next challenge, and expire at the end of the run.

| Upgrade | Benefit per challenge | Provisional price |
| --- | --- | ---: |
| Extra Play | +1 play | 10 coins |
| Extra Discard | +1 discard | 5 coins |
| Bigger Hand | +1 card in the opening hand and refill target | 8 coins |

Refreshing world choices costs resources. Later hand category prestiges require permanent currency and materials. Other currencies, materials, upgrade costs, card purchases and sales, and economic balance remain open.

### Progression systems

Artifacts, Spells, Blessings, Forbidden Magic, and Constellations are five distinct card types. Equipment is a separate system planned for a later stage.

**Artifact target for v1.0.** The launch goal is 300 Artifacts, counting each tier separately. Version 0.0.67 includes 234 Artifacts. The distribution of the remaining 66 across categories is still open.

**Final Spell batch (v0.0.92).** The collection now includes 80 Spells and 480 cards overall.

| Spell | Coins | Effect |
| --- | ---: | --- |
| Echoes | 5 | Store a copy of the last successfully cast Spell other than Echoes. History persists across battles and saves. Constellations do not overwrite it. |
| Divination | 5 | Choose one of three distinct Constellations to store. A stored cast frees its own slot. |
| Discovery | 7 | Choose one of three distinct Artifacts. Requires a free Artifact slot. Owned Artifacts and unsold offers are excluded. |
| Midas Touch | 6 | Give Golden to 1–3 selected cards. Each needs a free Enhancement slot. |
| Blood Ritual | 6 | Destroy 1–3 selected cards for the run and earn 5 coins per card. |
| Genesis | 8 | Choose a rank and suit. Add the exact unmodified card to the run, bypassing acquisition modifiers. In combat it also enters the remaining deck at a random position. |

Midas Touch and Blood Ritual require cards in battle. The others support Buy & Use when eligible. Choice dialogs charge or consume only on confirmation. Cancel and reload preserve the three choices until claimed, replacing only Artifacts that become unavailable. Older saves start with no recorded Spell until the next eligible cast.

Regression check: cancel Genesis in the shop and verify the balance. Confirm it, advance, then use Echoes to obtain Genesis again. Save after canceling Divination and check the same options on resume. Test Blood Ritual with one, two and three cards for 5, 10 and 15 base coins.

**Modifier Spells (v0.0.91).** The collection has 74 Spells and 474 cards overall. Store these Spells and cast them on playing cards in battle. Buy & Use is disabled. Changes persist for the run. Copy effects use the first selected card as the source and preserve it. Cancel or Esc keeps the Spell.

| Spell | Coins | Effect |
| --- | ---: | --- |
| Reinforce | 6 | Add one Enhancement slot to a card, up to three total. |
| Enchant | 4 | Add a random legal Enhancement to each of 1–2 cards with space. |
| Replicate | 4 | Copy a chosen Enhancement to the second card. Choose a replacement if full. |
| Reforge | 3 | Reroll one chosen Enhancement in place, even with free slots. |
| Inscription | 5 | Give each of 1–2 cards without Runes a random Rune. |
| Engrave | 5 | Copy the first card's Rune to the second. |
| Rewrite | 3 | Reroll an existing Rune. |
| Reflection | 6 | Copy the first card's Essence to the second. |
| Distortion | 4 | Reroll an existing playing card Essence. |
| Awakening | 8 | Give a card with no modifiers or extra slots a random Enhancement, Rune and Essence. |

Rerolls exclude the current effect. Crystal and Wild are each limited to one per card. Abyssal remains exclusive to Artifacts. Invalid targets block the whole cast.

Regression check: try copying Crystal onto another Crystal card. Choose a legal effect instead, then cancel and verify the Spell remains. Confirm a replacement and resume a saved run to check that other slots, rank and suit are unchanged.

**Battle Spells (v0.0.90).** The collection contains 64 Spells and 464 cards overall. These ten Spells use consumable slots and can only be cast during combat. Buy & Use is disabled. Unused cards carry over. Active effects survive saving and resuming the same battle.

| Spell | Coins | Effect |
| --- | ---: | --- |
| Second Wind | 5 | Add 1 play this battle. |
| Fresh Start | 4 | Add 2 discards this battle. |
| Expansion | 5 | Raise hand capacity by 2 this battle and immediately refill from the deck. |
| Overload | 3 | Add 100 points to the next hand bonus. |
| Amplify | 3 | Add 10 Mult on the next play. |
| Surge | 5 | Multiply the next play's Mult by 2. |
| Rewind | 3 | Insert the most recent discard batch at random positions in the remaining deck. No refund or repeat. Recycling the pile removes eligibility. |
| Foresight | 2 | Reveal up to 5 remaining cards in draw order without moving them. |
| Reshuffle | 2 | Shuffle the remaining deck. Requires at least 2 cards. |
| Last Stand | 5 | Multiply the next play's Mult by 3. Cast only with exactly 1 play remaining. |

Next-play bonuses survive selection changes and discards. After card and Artifact effects, add flat Spell bonuses, then multiply all Spell factors before enemy resolution. The preview shows the combined result. Only a committed attack consumes the bonuses. Rewind preserves discard statistics and does not trigger another discard.

Regression check: save with 6 discards after Fresh Start, resume and verify 6 remain. Cast Surge and make a low-scoring play. Verify the next hand loses the factor. Discard twice and cast Rewind to recover only the second batch. Compare Foresight with the next refill. Confirm extra capacity and actions expire before the next fight.

**Card manipulation (v0.0.89).** The collection contains 54 Spells and 454 cards overall. These ten Spells require cards in battle. Store them for later when purchasing or opening a pack. Changes last for the run. Selection follows click order even when the hand is sorted. For copy effects, select the source first, then the targets. Each target must change. Invalid selections keep the Spell.

| Spell | Base coins | Effect |
| --- | ---: | --- |
| Decline | 3 | Lower 1–2 cards by 1 rank each. |
| Descent | 4 | Lower 1–2 cards by 2 ranks each. |
| Plunge | 4 | Lower 1 card by 3 ranks. |
| Mirror | 4 | Copy the first rank to the second card. |
| Refashion | 4 | Copy the first suit to 1–2 other cards. |
| Exchange | 3 | Swap the ranks of 2 cards. |
| Rebirth | 3 | Give 1–3 cards a different random rank each. |
| Impersonate | 5 | Replace the second card with an exact copy of the first, including enhancement slots, Rune and Essence. |
| Royal Blood | 4 | Give 1 selected card a random Jack, Queen or King rank, excluding its current rank. |
| Supremacy | 5 | Turn 1 non-Ace into an Ace. |

Rank reduction wraps from Two to Ace. For example, Plunge turns a Three into a King. Rank and suit edits preserve the target's own modifiers. Impersonate keeps deck size unchanged.

Regression check: select a lower card before a higher one and cast Mirror. Verify both now have the lower rank. Reverse click order with another pair to verify the source follows selection. Save and resume, then check the full deck. Try Exchange on a pair of equal ranks and confirm Use stays disabled.

**Forbidden Magic expansion (v0.0.88).** The collection now contains 30 Forbidden Magic cards and 444 cards overall. Each new card costs 6 coins before discounts and resolves immediately. Dark Protection can prevent the penalty. Permanent stat changes last for the run and cannot reduce a stat below 1.

| Card | Effect | Penalty |
| --- | --- | --- |
| Blood Contract | +8 multiplier | Lose 2 plays |
| Void Exchange | Gain 2 random Artifacts | Lose 1 random owned Artifact |
| Celestial Collapse | Raise a random hand by 10 levels | Lower up to 2 other hands above level 1 by 1 level each |
| Shadow Clone | Duplicate 5 distinct random cards | Lose 1 discard |
| Forbidden Forge | Add 1 enhancement slot to 3 random eligible cards | Reduce hand size by 1 |
| Cursed Gold | Give 5 eligible cards Golden | Lose 1 play |
| Soul Exchange | Gain 40 coins | Lose 1 permanent Artifact slot |
| Astral Sacrifice | Gain 2 distinct tier III Constellations | Lose half the remaining coins after purchase, rounded down |
| Eternal Darkness | +100 hand bonus | Lose 2 discards |
| Apocalypse | +10 multiplier and +100 hand bonus | Lose 1 play, 1 discard and 2 hand size |

Void Exchange requires an owned Artifact and enough space for both rewards even if protection saves the original or losing an Abyssal Artifact removes a slot. Soul Exchange requires a free slot and at least 2 permanent slots. Astral Sacrifice requires 2 free consumable slots.

**Forbidden Magic expansion (v0.0.87).** The collection contains 20 Forbidden Magic cards and 434 cards overall. The base price is 6 coins. Casts resolve immediately. Dark Protection prevents the entire penalty of a protected cast. Permanent changes last for the run.

- Blood Moon adds 4 multiplier and removes one play. Dark Offering adds 50 hand bonus and removes one discard.
- Soul Harvest grants 25 coins and destroys three random cards. At least one card must survive.
- Forbidden Library raises all ten hands by two levels and reduces hand size by one.
- Demonic Pact adds an Artifact slot and removes one play. Shadow Pocket adds two consumable slots and reduces hand size by one. Inventories above three consumables use pages.
- Chaos Ritual enhances five eligible cards and destroys two others. Runic Curse grants Runes to four cards without Runes and removes one discard.
- Dark Resurrection copies a random owned Artifact and its Essence into a free slot, then removes all coins. Copies share evolution progress but can be moved, sold and enchanted independently. Older saves migrate type-based Essences to individual slots.
- Eternal Hunger increases hand size by two and removes one play and one discard.
- Abyssal Wealth doubles the balance after purchase, up to 50 extra coins, and removes one empty consumable slot. At least one slot must remain.

**Final Blessing group (v0.0.86).** The collection now contains 40 Blessings and 423 cards overall.

- Eternal Fortune (15 coins) waives payment on 10% of affordable card and pack purchases. Rerolls are excluded.
- Divine Intervention (20 coins) grants two extra plays once per run after other defeat prevention effects. If the hand and deck are exhausted, surviving played and discarded cards return to the deck. At least one surviving card is required.
- Sacred Seal (12 coins) adds a random Enhancement to newly acquired playing cards that already have a Rune and a free Enhancement slot, including copies.
- Astral Market and Arcane Market (12 coins each) add a dedicated Constellation or Spell offer on purchase, rerolls and later shop visits.
- Ancient Knowledge (15 coins) permanently raises the level of the first poker hand played in each battle by one after scoring.
- Golden Touch (12 coins) rolls once per physical scoring face card for a 10% chance to earn one coin.
- Perfect Balance (15 coins) grants one extra play and discard against bosses.
- Essence Magnet (15 coins) doubles each eligible Essence chance for new shop and pack rolls.
- Divine Legacy (15 coins) grants a random unowned Artifact on boss victory if space remains. The current campaign ends after its only boss.

**Magic and deck Blessings (v0.0.85).** The collection now has 30 Blessings and 413 cards. Blessings remain exclusive to the world offer.

- Arcane Echo (15 coins) gives a used Spell a 25% chance to stay if space remains after resolving its effect. Mana Surge can also save it, with at most one copy retained.
- Star Resonance (15 coins) grants one level to a different random poker hand per Constellation used, regardless of tier or level multipliers.
- Dark Protection (15 coins) has a 50% chance to prevent the penalty of Forbidden Magic. The matching Artifact can also prevent it.
- Spellbook and Celestial Gift (12 coins each) grant a random Spell or Constellation respectively on victory if space remains after Wisdom.
- Divine Selection (15 coins) adds one option to each pack without changing its pick count.
- Double Fortune (15 coins) rolls once when a pack opens for a 20% chance of one extra pick if capacity allows. Each pick is confirmed separately. Saving preserves the roll.
- Runic Mastery and Enchanted Ink (12 coins each) have a 25% chance to grant a random Rune or Enhancement respectively to new playing cards, including copies. Existing modifiers are preserved.
- Wider Grasp (10 coins) allows six cards per discard action. Plays remain limited to five.

**Constellation tiers (v0.0.84).** Each of the ten poker hands has three Constellations. Tiers I, II and III grant 1, 2 and 3 levels respectively. Each level adds 5 bonus points and 1 multiplier. Forbidden Knowledge doubles the tier gain before Supernova rolls for extra levels. The collection groups all 30 by hand and marks tiers with stars. There are now 403 cards.

Tier I keeps the original save IDs and prices. Beacon costs 3, 5 or 7 coins. Other families cost 4, 6 or 8. Each tier has equal weight in random draws, including packs. Orbit creates Twins I and Wisdom grants tier I for the winning hand.

**Economy Blessings (v0.0.83).** The collection now has 20 Blessings and 383 cards. Victory bonuses apply before Greed. Shop discounts stack additively with other price modifiers and round to the nearest coin, with ties up and a minimum price of one coin.

- Lucky Coin (10 coins) rolls once per play for a 25% chance to earn one coin, regardless of scoring card count or retriggers.
- Merchant's Charm (15 coins) discounts individual card offers by 25%.
- Treasure Hunter (12 coins) discounts packs by 25%.
- Prosperity (15 coins) pays one coin per five held before the victory payout, capped at five coins.
- Royal Tribute (12 coins) pays ten extra coins for defeating a boss.
- Salvager (10 coins) adds one coin to each Artifact or consumable sale.
- Free Trade (12 coins) makes the first reroll of each shop free if still unused. It advances the normal price progression. Saving preserves the used reroll.
- Perfect Victory (15 coins) pays five extra coins for winning without discarding. Free discard actions also count as discards.

**Battle Blessings (v0.0.82).** The collection now includes 12 Blessings and 375 cards overall. The shop still offers one random Blessing per world. Once purchased, the effect lasts for the rest of the run and stacks with other modifiers.

- Second Wind (15 coins) adds one play per battle.
- Fresh Start (10 coins) adds one discard action per battle without changing the card limit.
- Expanded Mind (15 coins) increases hand size by one.
- Arcane Knowledge (15 coins) raises all ten poker hands by one level (+5 bonus and +1 multiplier), including hands already upgraded by Constellations.
- Golden Victory (10 coins) awards two extra coins per subsequent win, including the final boss. Greed doubles the combined payout.

**Collection categories (v0.0.81).** Select a category to start on its first page. The gallery includes 300 Artifacts, 44 Spells, 10 Constellations, 7 Blessings and 9 Forbidden Magic cards. Single-page categories show a card count instead of arrows. Hover details use base prices before run discounts.

**Artifact Collection (v0.0.80).** Open Collection from the main menu to browse all 300 Artifacts in 20 pages of 15 cards. The gallery uses original procedural emblems with shared motifs. Hover over a card to reveal its name, effect, category and price. Moving away hides the panel. Use the on-screen arrows, left and right keys or mouse wheel to cycle through pages. Back or Esc returns to the main menu. Browsing does not change the active run.

**Infinity Core (v0.0.79).** Artifact 300 costs 20 coins. Whenever the draw pile empties, shuffle all surviving played and discarded cards into a new draw pile. Finish refilling the hand from that pile if necessary. If the last draw filled the hand, the new pile is ready for the next action. There is no activation limit.

Held cards stay in hand. Destroyed cards never return. Each physical card keeps its permanent changes, including Enhancements, Rune and Essence. Copies share the same piles and cannot duplicate cards. If there is nothing to recycle, stop drawing.

Recycling preserves battle statistics and discard history across saves. It grants no plays or discards. Resolve recycling before Hourglass of Eternity and Phoenix Heart. Without Infinity Core, the usual exhaustion rules apply.

**Chaos Orb (v0.0.78).** Artifact 299 costs 15 coins and stays in the inventory. Each confirmed play rolls once per Orb, including independent copies. Apply the factor at the corresponding slot in the Artifact row. Scoring repeats do not roll again. The damage preview excludes random Orb factors. The attack displays each result before damage resolves.

| Roll (0–99) | Factor | Chance |
| --- | ---: | ---: |
| 0–9 | ×0.5 | 10% |
| 10–34 | ×1 | 25% |
| 35–64 | ×2 | 30% |
| 65–84 | ×3 | 20% |
| 85–94 | ×5 | 10% |
| 95–99 | ×10 | 5% |

**Philosopher's Stone (v0.0.77).** Artifact 298 costs 15 coins. Its factor starts at ×1 and rises by 0.25 for every complete group of five coins held. It never spends coins. Each copy applies the same factor at its own position in the Artifact row.

The shop shows the projected factor after paying the current price. Buying at 40 coins for 15 leaves 25 coins and grants ×2.25 Mult. Spending five more drops the factor to ×2. Preview and attack use the balance before the hit. Coins earned or spent during the attack affect the next play.

**Hourglass of Eternity (v0.0.76).** Artifact 297 costs 15 coins and stays in the inventory after activation. If the last play leaves the enemy alive and there are cards in hand or in the draw pile, convert every unused discard into one extra play before checking Phoenix Heart. A winning hit preserves unused discards for the reward. Copies cannot spend the same discard twice.

For example, spending the fourth play with three discards left changes the counters to 3/7 plays and zero discards. Conversion does not discard cards or trigger discard bonuses. Saving preserves the extra plays. They expire at the end of the battle.

**Phoenix Heart (v0.0.75).** Artifact 296 costs 15 coins. On defeat from running out of plays or exhausting both the hand and draw pile, automatically win if the enemy has at most half its HP left. This includes the final boss. An ordinary win always preserves the Heart. Reaching half HP while play can continue does not trigger it.

Activation consumes the original and its Essence without resale proceeds. Copies share the single use. The battle awards normal victory rewards once and records actual damage dealt. The victory screen identifies the consumed Heart.

**Transformation Artifacts (v0.0.74).** Changes persist for the rest of the run. Resolve damage first. Broken and consumed cards leave the deck before transformations. Each surviving scoring card gets one check per applicable Artifact in slot order, including copies. Echo and other scoring repeats do not add checks.

| Artifact | Coins | Effect |
| --- | ---: | --- |
| Blacksmith | 7 | 15% per scoring card to add Empowered. |
| Arcanist | 7 | 15% per scoring card to add Arcane. |
| Midas Touch | 8 | 10% per discarded card to add Golden. |
| Fortune Weaver | 7 | 15% per scoring card to add Lucky. |
| Runemaster | 9 | 10% per scoring card without a Rune to add a random Rune. |
| Mystic Forge | 10 | 5% per scoring card without an Essence to add a random playing card Essence. |
| Ascendant | 8 | 20% per scoring card to raise its rank by one, wrapping Ace to 2. |
| Evolution | 8 | Add one random eligible Enhancement to the leftmost scoring card of the first play in each battle. |
| Replicator | 9 | 20% when playing one card to add a permanent copy to the run deck and insert it into the current draw pile. |
| Purifier | 7 | On victory, destroy a random card among the lowest remaining ranks. Always leave at least one card. |

Full Enhancement slots skip the effect without replacing anything. Evolution never changes targets. Replicator copies the card as it is at that point in the Artifact row, including earlier transformations and its permanent suit. Purifier copies recalculate the lowest rank after each removal. Each removal advances Executioner.

**Magic Artifacts (v0.0.73).** Arcane Mastery and Dark Grimoire start fresh on acquisition. Saving preserves progress. Selling resets it. Copies share the target's progress and apply its current bonus in their own slot. Each successful cast advances the original once, regardless of copies.

| Artifact | Coins | Effect |
| --- | ---: | --- |
| Spellbook | 6 | +10 Mult per stored Spell. |
| Arcane Mastery | 7 | +2 Mult per Spell used while owned. |
| Mana Surge | 8 | 25% chance to retain a Spell after use if space remains. |
| Magic Merchant | 6 | Gain 2 coins per Spell used. |
| Stargazer | 6 | +15 Mult per stored Constellation. |
| Cosmic Power | 7 | +3 Mult per level above 1 of the played combination. |
| Supernova | 8 | 25% chance to add one extra level when using a Constellation. |
| Dark Grimoire | 8 | Start at ×1 Mult. Each Forbidden Magic used while owned raises the factor by 0.25. |
| Forbidden Treasure | 7 | Gain 8 coins per Forbidden Magic used. |
| Dark Protection | 10 | 25% chance to prevent the penalty while keeping the benefits of Forbidden Magic. |

Storing a card does not count as casting it. Buy & Use charges the normal price. Forbidden Magic triggers on purchase or a confirmed pack pick. Cancelled casts and skipped packs grant nothing. Summon checks ownership before awarding its new Artifact.

Each copy rolls independently. Mana Surge retains at most one Spell after generated rewards take their slots. Dark Protection prevents the penalty once. Each successful Supernova adds one level after Forbidden Knowledge doubles the normal level gain.

**Deck Composition Artifacts (v0.0.72).** Count the full run deck, including held, played and discarded cards. Each physical copy counts separately. Permanent changes update scoring and tooltips. Cards destroyed after scoring affect the next play. Evaluate each Artifact and its copies once per play in slot order.

| Artifact | Coins | Effect |
| --- | ---: | --- |
| Minimalist | 7 | +5 Mult per card below 52. |
| Arsenal | 7 | +4 Mult per card above 52. |
| Royal Court | 7 | +2 Mult per printed Jack, Queen or King. |
| Ace Dynasty | 7 | +5 Mult per Ace. |
| Numerology | 6 | +5 points per rank 2 through 10. |
| Runesmith | 7 | +4 Mult per playing card with a Rune. |
| Enchanter | 7 | +3 Mult per individual Enhancement, including duplicates. Empty slots add nothing. |
| Essence Master | 8 | +5 Mult per playing card with an Essence. Artifact Essences do not count. |
| Dominion | 8 | ×2 Mult when at least half the deck shares one printed suit. |
| Purity | 10 | ×3 Mult when all cards share one printed suit. |

Three Enhancements on one card grant Enchanter +9 Mult. A second copy of that card raises the total to +18. Wild and other temporary matching rules do not change printed suits. A nonempty single-suit deck activates both Dominion and Purity for a combined ×6 when adjacent.

**Discard Artifacts (v0.0.71).** Each discard is one action, including free discards. The first six effects stack until the next play. Additive bonuses sum and each ×1.5 trigger multiplies separately. Previewing a hand preserves every bonus. Playing it clears temporary bonuses. Starting a new battle resets the action count.

| Artifact | Coins | Effect |
| --- | ---: | --- |
| Recycling | 5 | +10 points per discarded card on the next play. |
| Fuel | 6 | +2 Mult per discarded card on the next play. |
| Sacrifice | 7 | ×1.5 Mult on the next play for each five-card discard. |
| Focus | 6 | +15 Mult on the next play for each single-card discard. |
| Royal Tribute | 7 | +5 Mult on the next play per discarded face card. Royal Blood extends this to all ranks. |
| Ace Offering | 8 | ×1.5 Mult on the next play per discarded Ace. |
| Second Chance | 8 | Each instance independently rolls a 25% chance to waive the discard cost. |
| Fortune | 7 | Gain 2 coins per discarded hand ranked Pair or better under current hand rules. |
| Accumulation | 7 | +3 Mult per discard action in this battle, including earlier actions. |
| Rebirth | 8 | The first discard of the battle is free, even at zero remaining discards. |

Free effects never refund extra actions. Rebirth copies share the same first discard. Each copy earns its own temporary bonuses and must still target that effect when scoring. Selling the source or copy removes the associated charges. Saving preserves pending bonuses and the action count. When an older save contains discarded cards but lacks an action count, the battle resumes with one prior discard action.

Example: three consecutive five-card discards grant +30 Mult from Fuel for one play and +9 Mult from Accumulation for the rest of the battle.

**Conditional Artifacts (v0.0.70).** Evaluate the conditions before the hit, using the same battle state for the preview and the attack. Apply each bonus once at its position in the Artifact row, including copies. Count all played cards, even when only a subset scores.

| Artifact | Coins | Effect |
| --- | ---: | --- |
| First Strike | 7 | ×2 Mult on the first play of each battle. |
| Finisher | 6 | ×1.5 Mult at or below 25% enemy HP before the hit. |
| Desperation | 7 | ×2 Mult with zero discards remaining. |
| Patience | 6 | +4 Mult per remaining discard. |
| Precision | 6 | +20 Mult for exactly two played cards. |
| Full Force | 5 | +80 points for exactly five played cards. |
| Momentum | 6 | +5 Mult per previous play in this battle. |
| Adaptation | 7 | ×1.5 Mult when the combination differs from the previous play. |
| Relentless | 7 | ×1.5 Mult when the combination matches the previous play. |
| Underdog | 8 | ×2 Mult against bosses. |

Discarding does not consume First Strike or interrupt a sequence. Adaptation and Relentless require a previous play. Resuming a saved battle preserves its play history. Starting a new battle clears it.

**Copy Artifacts (v0.0.69).** Resolve each occupied slot in order. Follow the arrows until reaching a non-copy Artifact. A missing neighbor, self-reference or cycle leaves the copy inactive. The tooltip identifies the final target. Moving, adding or selling an Artifact updates the chain.

| Artifact | Coins | Target |
| --- | ---: | --- |
| Mimic | 10 | Immediate right neighbor |
| Reflection | 10 | Immediate left neighbor |
| Mastermind | 12 | Leftmost occupied slot |
| Doppelganger | 12 | Rightmost occupied slot |

Each copy uses its own position and Essence, even when inactive. It shares the target's evolution progress. Boolean rules remain enabled once. Repeated random effects roll separately. Blood Pact spends two coins per funded activation in slot order. Soul Eater chooses distinct surviving cards. Each Forbidden Knowledge doubles level gains and adds 25 percentage points to prices.

Example: with Brotherhood, Doppelganger and Mastermind in that order, the middle slot follows Mastermind back to Brotherhood. Each of the three grants +6 Mult for a total of +18. Moving Brotherhood to the middle creates a cycle between the outer copies, leaving only +6.

Resource limits update after reordering. A sale or move cannot remove the last available play. Spent discards remain spent even if the limit temporarily drops below usage.

**Synergy Artifacts (v0.0.68).** Resolve each effect once per nonempty play, from left to right, before its own Essence. Both preview and combat use the current Artifact order and capacity. Prices are provisional.

| Artifact | Coins | Effect |
| --- | ---: | --- |
| Brotherhood | 6 | +3 Mult per other owned Artifact. |
| Collective | 6 | +25 card points per other owned Artifact. |
| Harmony | 8 | ×1.5 Mult when all slots are filled, including extra slots. |
| Lone Wolf | 7 | ×3 Mult when owned alone. |
| Conduit | 5 | +5 Mult per immediate neighbor, up to +10. |
| Essence Collector | 7 | +4 Mult per other Artifact with an Essence. |
| Divine Connection | 8 | ×1.5 Mult with at least three Artifacts with Essences, including itself if applicable. |

**Retrigger Artifacts (v0.0.67).** Each scoring card starts with one activation. Echo and eligible Artifacts add activations without a fixed cap. Check each Artifact once per scoring card. Repeats cannot trigger further checks. The damage preview includes guaranteed activations only.

| Artifact | Coins | Extra activations |
|---|---:|---|
| Encore | 7 | One for the leftmost scoring card in the hand. |
| Finale | 7 | One for the rightmost scoring card. The same card can trigger both. |
| Royal Encore | 9 | One per scoring face card. Royal Blood makes all scoring cards eligible. |
| Low Tide | 8 | One per scoring card ranked 2 through 5. |
| High Tide | 8 | One per scoring card ranked 6 through 10. |
| Resonance | 8 | One per scoring Ace. |
| Runic Pulse | 9 | One per scoring card with a Rune. |
| Arcane Pulse | 10 | One per Enhancement on a scoring card, including duplicates. |
| Solitude | 8 | Two if the player plays exactly one card. |
| Repetition | 7 | One independent 25% chance per scoring card to repeat once. |

Each activation repeats the card's points, scoring enhancements, scoring Rune, Essence and applicable suit and rank bonuses. Lucky, Prospector and Crystal roll independently on each activation. Resolve any Crystal break once after all activations. Hand bonuses and effects on held cards still resolve once per play.

**Rule Modifier Artifacts (v0.0.66).** These eight unique Artifacts apply while owned. Suit rules affect hand recognition and scoring bonuses without changing the printed suit or using enhancement slots.

| Artifact | Coins | Rule |
|---|---:|---|
| Chromatic | 8 | Four cards sharing a suit can form a Flush. |
| Shortcut | 8 | Four distinct ranks in sequence can form a Straight. |
| Leapfrog | 9 | Each step in a Straight can skip one rank. Multiple skips are allowed. |
| Duality | 10 | Hearts and Diamonds count as both red suits. Clubs and Spades count as both black suits. |
| Royal Blood | 9 | All cards qualify for face card bonuses and retain their original ranks and bonuses. |
| Wildcard | 9 | Aces match every suit. |
| Infinity | 9 | Straights can wrap past Ace. With Leapfrog, a King can connect directly to a Two. |
| Chameleon | 8 | Choose one rank on acquisition to match every suit. Saving preserves the choice. Selling clears it. |

A Straight Flush requires the same cards to satisfy both conditions. Four cards require both Chromatic and Shortcut. A Royal Flush always requires 10, J, Q, K and A sharing a suit under the active rules. For the winning combination, prefer five qualifying cards over four. If several four-card subsets qualify, omit the lowest possible rank. Extra played cards leave the hand without scoring.

**Risk & Reward Artifacts (v0.0.65).** These eight unique Artifacts have no tiers. Apply scoring effects in inventory order. The minimum battle limits are one play, zero discards and one card in hand. Selling removes the benefit immediately. Penalties to play count, discard count and hand size persist through the current battle, including after saving and loading. Selling Overload preserves excess cards until the hand drops below its new limit.

| Artifact | Coins | Benefit and cost |
|---|---:|---|
| Glass Cannon | 8 | ×3 Mult and two fewer plays. |
| Greed | 8 | Double the entire victory payout, including Golden and Artifact bonuses. Lose two discards. Coins earned during play are unaffected. |
| Overload | 7 | Gain three hand slots and lose one play. |
| Last Resort | 8 | ×5 Mult with one play left, even on the first play. Lose two discards. |
| Blood Pact | 8 | Gain +50 Mult for two coins if the balance before playing covers the cost. Otherwise neither effect applies. |
| Cursed Crown | 8 | ×2.5 Mult and two fewer hand slots. |
| Forbidden Knowledge | 9 | Each Constellation grants two levels and triggers Scholar once. Add 25 percentage points to product prices before rounding, combining with Investor. Rerolls are unaffected. |
| Soul Eater | 9 | ×4 Mult. After scoring, destroy one randomly selected scoring card that survived Crystal, if any. Each destroyed card counts once for Executioner. |

**Evolving Artifacts (v0.0.64).** Each has a unique name, effect and growth rule, with no tier variants. Only qualifying actions taken after acquisition count toward progress. Saving and reordering preserve progress. Selling an Artifact clears its progress. Acquiring it again starts progress at zero.

| Artifact | Coins | Growth while owned |
|---|---:|---|
| Bloodlust | 6 | Gain +2 Mult per enemy defeated. |
| Scholar | 6 | Gain +10 hand bonus points per Constellation used. |
| Hoarder | 6 | Gain +1 Mult per pack opened, even if the player skips the choices. |
| Executioner | 8 | Gain +1 Mult for the first card destroyed, +2 for the second and so on. Each destruction from the tenth onward grants +10 Mult. Broken Crystal cards count once each. The total has no cap. |
| Divine Favor | 8 | Start at ×1 and add 0.25 to the factor per Blessing acquired. |
| Survivor | 7 | Gain +20 hand bonus points for each battle won without using a discard. The total has no cap. |

**Suit Artifacts (v0.0.56).** Each suit has two families with three variants each, bringing the catalog to 34 Artifacts. Family names and prices are provisional.

| Suit | Multiplier family | Points family |
|---|---|---|
| Hearts | Pulse | Ruby |
| Diamonds | Flare | Topaz |
| Clubs | Bloom | Jade |
| Spades | Shade | Onyx |

| Variant | Multiplier per matching scoring card | Points per matching scoring card | Price in coins |
|---|---:|---:|---:|
| I | +2 | +20 | 5 |
| II | +3 | +35 | 7 |
| III | +4 | +50 | 9 |

Each Artifact grants the bonus from its own family. Different variants can stack. Only scoring cards trigger bonuses. Wild matches every suit and Echo counts the card twice. Resolve each Artifact's bonus before its attached Essence in the player's chosen order. The numerals indicate effect strength and are independent of future equipment rarity.

**Rank Artifacts (v0.0.57).** Each group has two families with the same three bonus values and provisional prices as suit Artifacts. These 30 additions bring the catalog to 64 Artifacts.

| Group | Eligible ranks | Multiplier family | Points family |
|---|---|---|---|
| Aces | A | Halo | Opal |
| Face Cards | J, Q, K | Reign | Ivory |
| Even | 2, 4, 6, 8, 10 | Sync | Pearl |
| Odd | 3, 5, 7, 9 | Chaos | Amber |
| Prime | 2, 3, 5, 7 | Nova | Flint |

Only scoring cards trigger these bonuses. Each qualifying group applies independently alongside suit bonuses. A 2 triggers Even and Prime, while 3, 5 and 7 trigger Odd and Prime. Wild preserves rank eligibility. Echo repeats each matching bonus.

**Economy Artifacts (v0.0.59).** The 24 new variants cost 5, 7 and 9 coins provisionally. Treasure Chest pays 3, 5 or 8 coins on victory. Merchant and Recycler pay 1, 2 or 3 coins per unused play and discard respectively. Banker uses the balance before the victory reward.

**Banker.** Each complete group of 5 coins earns 1, 2 or 3 coins of interest for Banker I, II or III respectively. Only the first 25 coins of the balance qualify by default. A single Banker therefore pays at most 5, 10 or 15 coins per payout. Players can hold and spend coins above the interest cap.

**Investor.** Investor I, II and III reduce shop product prices by 10%, 20% and 30% respectively. Add the percentages of all owned variants before applying the discount to the original price. Round the discounted price to the nearest coin, rounding halves up. Each product costs at least 1 coin. With all three variants, a 10-coin product costs 4 coins.

**Gambler.** Gambler I, II and III reduce each reroll by 1, 2 and 3 coins respectively. Add these discounts to Bargain's 2-coin reduction. The base price starts at 5 coins and increases by 1 after every successful reroll, including free ones. Apply the zero-coin minimum only after subtracting all discounts. With all three Gamblers and Bargain, the first four rerolls are free and the fifth costs 1 coin.

**Prospector and Scavenger.** Prospector rolls for each scoring card. Scavenger rolls for each discarded card. Each owned variant rolls independently at 10% for I, 20% for II and 30% for III. Each success grants 1 coin. All three variants of a family can pay out together for up to 3 coins per trigger. Echo triggers a fresh set of Prospector rolls for its second scoring activation, allowing up to 6 coins per card.

**Support Artifacts (v0.0.60).** Endurance adds plays, Renewal adds discards and Expansion increases hand size. Tiers I, II and III add 1, 2 and 3 respectively and cost 5, 7 and 9 coins provisionally. Different tiers stack. All remaining plays and discards count toward standard victory rewards, Merchant and Recycler.

During battle, selling Endurance removes its bonus immediately and requires at least one play to remain. Selling Renewal removes its bonus down to zero available discards. Selling Expansion preserves all cards in hand. Automatic refill resumes only below the new limit.

**Amplifiers (v0.0.61).** Amplifier I, II and III cost 6, 8 and 10 coins and multiply the current multiplier by 1.25, 1.5 and 2 respectively. Each activates once per nonempty play, in inventory order. Together they multiply by 3.75. For a base multiplier of 1, Prism before all three produces 7.5. Moving Prism to the end produces 4.75.

**Suit multipliers (v0.0.62).** Inferno matches Hearts, Radiance matches Diamonds, Overgrowth matches Clubs and Eclipse matches Spades. Tiers I, II and III cost 5, 7 and 9 coins and multiply the current multiplier by 1.1, 1.2 and 1.3 respectively for each matching scoring activation. Resolve each Artifact in inventory order. Wild matches all four suits. Echo repeats the activation. With Inferno III and Eclipse III, one scoring Wild card with Echo turns a multiplier of 10 into 28.561.

**Poker hand multipliers (v0.0.63).** Each Artifact multiplies the current multiplier once if the played hand contains its combination. Resolve Artifacts from left to right. Multiple pairs and repeated card activations from Echo do not trigger the same Artifact again. A Full House triggers Apex, Oath, Weave, Spire and Vault.

| Hand | Family | I | II | III | Prices in coins (I / II / III) |
|---|---|---:|---:|---:|---|
| High Card | Apex | ×1.1 | ×1.2 | ×1.3 | 5 / 7 / 9 |
| Pair | Oath | ×1.2 | ×1.4 | ×1.6 | 5 / 7 / 9 |
| Two Pair | Weave | ×1.3 | ×1.6 | ×2 | 5 / 7 / 9 |
| Three of a Kind | Spire | ×1.4 | ×1.8 | ×2.2 | 5 / 7 / 9 |
| Straight | Stride | ×1.5 | ×2 | ×2.5 | 6 / 8 / 10 |
| Flush | Surge | ×1.5 | ×2 | ×2.5 | 6 / 8 / 10 |
| Full House | Vault | ×1.75 | ×2.25 | ×3 | 6 / 8 / 10 |
| Four of a Kind | Bastion | ×2 | ×2.5 | ×3.5 | 7 / 9 / 11 |
| Straight Flush | Tempest | ×2.5 | ×3 | ×4 | 7 / 9 / 11 |
| Royal Flush | Empire | ×3 | ×4 | ×5 | 8 / 10 / 12 |

**Poker hand Artifacts (v0.0.58).** Each of the ten combinations has two new families with three variants each. These 60 additions bring the catalog to 124 Artifacts.

| Combination | Multiplier family | Hand bonus family |
|---|---|---|
| High Card | Peak | Solo |
| Pair | Bond | Twin |
| Two Pair | Duo | Link |
| Three of a Kind | Triad | Trine |
| Straight | Trail | Path |
| Flush | Wave | Mist |
| Full House | Keep | Hall |
| Four of a Kind | Fort | Wall |
| Straight Flush | Storm | Gale |
| Royal Flush | Regal | Throne |

Variants I, II and III grant +4, +8 or +12 Mult in the multiplier family or +40, +80 or +120 points in the hand bonus family. Provisional prices are 5, 7 and 9 coins respectively.

The strongest combination determines the base score, hand level and scoring cards. All hand Artifacts, including earlier ones, check every combination present in the play. Each matching Artifact triggers once, even with Echo. High Card qualifies on every nonempty play. Two Pair requires two distinct ranks with at least two cards each. A Full House qualifies for High Card, Pair, Two Pair, Three of a Kind and Full House. Four of a Kind alone does not qualify for Two Pair.

The English names are approved. The roles below describe the design direction. Specific effects and prices remain open.

| Name | Intended role |
| --- | --- |
| Artifacts | Cards that grant passive effects or trigger abilities. |
| Spells | Single-use cards that change playing cards or the deck. |
| Blessings | Higher-priced cards that take effect immediately upon purchase and remain active for the rest of the run. |
| Forbidden Magic | Powerful cards that take effect upon individual purchase or confirmation of pack choices and may carry a drawback. |
| Runes | Each playing card can carry at most one Rune, shown as a stamp on its face. The Rune grants a special effect and can coexist with Enhancements and Essences without using an Enhancement slot. |
| Constellations | Cards that increase the level and strength of poker hands. |
| Enchantments | Changes to a playing card's material or properties. |
| Essences | Special properties and visual treatments for cards and Artifacts. |

**Essences.** Each playing card or Artifact can carry at most one Essence. On a playing card, the Essence occupies its own slot and can coexist with Enhancements and a Rune. Iridescent and Abyssal are working names because Prismatic and Void already identify Spells.

**Implemented in v0.0.51.** Playing cards support Radiant, Ethereal and Iridescent, including visual finishes, tooltips, deck counts and save data. Additive card bonuses resolve before Iridescent, which applies before Artifacts. The starting deck has no Essences.

**Implemented in v0.0.52.** All four Essences work on preassigned Artifacts. Reordering and saving preserve each Essence. Selling an Artifact removes its Essence and any extra slot it grants.

**Battle and shop layout.** The sidebar shows the enemy name, HP, battle number and category. The arena retains its background and passive description without an enemy portrait. Inventory slots scale in the same 92 × 126 proportions as playing cards. Individual offers, Blessings and packs use the same proportions.

**Shop selection.** Keep prices visible. Selecting one card or pack reveals its applicable actions without spending coins or selling anything. Selecting another item switches the actions. Clicking the selected item again, clicking outside or pressing Esc clears selection. Sales require confirmation.

| Essence | Effect | Appearance |
| --- | --- | --- |
| Radiant | Add 50 points. | Silver sheen |
| Ethereal | Add 10 to the multiplier. | Holographic reflections |
| Iridescent | Multiply the multiplier by 1.5. | Multicolored reflections |
| Abyssal | Exclusive to Artifacts. Grants one extra Artifact slot. | Dark, inverted colors |

**Essence sources.** Players can obtain Essence Spells from individual offers, Spell Packs and random Spell rewards. Playing cards and Artifacts can also arrive with an Essence in individual offers and packs. Four Forbidden Magic cards apply Essences directly.

**Forbidden Magic in v0.0.55.** Choose random targets without replacement from cards or owned Artifacts that have no Essence. Preserve existing Runes and Enhancements. Effects and penalties last for the rest of the run. Plays, discards and hand size each have a minimum of one.

| Card | Effect | Penalty |
|---|---|---|
| Radiance | Apply Radiant to 3 playing cards | −1 discard |
| Phantom | Apply Ethereal to 2 playing cards | −1 play |
| Mirage | Apply Iridescent to 2 playing cards | −1 hand size |
| Abyssal Pact | Apply Abyssal to 1 owned Artifact | −1 hand size |

Check eligibility when generating offers, opening packs and confirming each cast. If a previous pick leaves too few targets, disable that choice without applying a penalty. The player may choose another card or skip. Previously confirmed casts remain in effect.

**Essence probabilities per item.** Roll once when generating an offer or opening a pack. Saving, continuing and confirming a first pick preserve the remaining results. Open Market still controls whether individual playing cards appear in the shop.

| Essence | Playing cards | Artifacts |
|---|---:|---:|
| None | 90.5% | 90% |
| Radiant | 5% | 5% |
| Ethereal | 3% | 3% |
| Iridescent | 1.5% | 1.5% |
| Abyssal | 0% | 0.5% |

Essences do not change prices. A direct Abyssal Artifact purchase grants its own slot even at full capacity. Artifact packs still require enough free slots for all picks before opening.

**Essence Spells.** During battle, select a playing card or owned Artifact. In the shop, stored Spells and Buy & Use can target owned Artifacts. Buy & Use bypasses consumable capacity and charges only on confirmation. Transmute rolls after confirmation and excludes the current Essence. Each dedicated Spell has a 50% chance to enter a new candidate pool before the draw. Prices and rates are provisional.

| Spell | Result | Coins |
|---|---|---:|
| Transmute | Random eligible Essence | 4 |
| Illuminate | Radiant | 6 |
| Ascension | Ethereal | 7 |
| Refraction | Iridescent | 8 |
| Abyss | Abyssal on an Artifact | 10 |

**Essence replacement.** Replacing an existing Essence on a playing card or Artifact requires player confirmation. Canceling preserves the current Essence and the Spell. Block replacement of Abyssal if losing its extra slot would leave the player with more Artifacts than the resulting capacity. Explain that the player must free an Artifact slot first. A blocked attempt consumes nothing.

**Essence activation.** Radiant adds 50 points, Ethereal adds 10 to the multiplier, and Iridescent multiplies the multiplier by 1.5. On playing cards, these effects trigger only when the card scores. Echo triggers the Essence again when it reactivates the card. On Artifacts, these effects trigger once per hand played. Resolve Artifacts from left to right in the player's chosen order. Apply each Artifact's own effect first, then its scoring Essence, before moving to the next Artifact. Abyssal passively grants one extra Artifact slot while attached.

**Rune sources.** Mint, Scribe, Enlighten and Resonate appear in the shop and Spell Packs. Future sources include Forbidden Magic and pre-marked cards in Playing Card Packs. The same one-Rune limit applies to all three sources.

**Wealth and Mystic.** Wealth uses a gold stamp and grants 3 coins each time the marked card scores. A played card that does not score earns nothing. Mystic uses a purple stamp and generates one random Spell when the player discards the card. Playing or destroying the card does not trigger Mystic. Duplicate copies the Rune, and rank, suit and Enhancement changes preserve it.

**Wisdom and Echo visuals.** Wisdom uses a blue book stamp. The victory screen shows the matching Constellation, the number granted and any excess lost. Echo uses red chevrons. The attack animation highlights the second activation separately.

**Rune replacement.** When a player applies a different Rune to a marked card, show the current and incoming Runes side by side with their effects. Wait for confirmation before replacing the current Rune. Cancel keeps the card unchanged and preserves the Spell if one was used. Replacing a Rune leaves Enhancements and Essences intact.

**Echo Rune.** When the marked card scores, resolve its scoring effects one additional time. Repeat its card points, Enhancements triggered by scoring and Artifact effects triggered by that individual card. Effects that apply once per hand stay at one activation. Echo cannot trigger itself.

**Echo and Crystal.** Apply both ×2 multipliers for a combined ×4. Roll independently for a 25% chance of breakage on each activation. If either roll triggers breakage, remove the card once after both activations score. The chance of breaking is 1 − 0.75² = 43.75%.

**Wisdom Rune.** Each card with Wisdom that remains in hand at victory grants one Constellation matching the winning play's poker hand. For example, winning with Full House grants Hearth.

**Rune reward capacity.** Wisdom and Mystic fill available consumable slots for later use. Any excess rewards are lost. Existing consumables remain unchanged. For example, if two Wisdom cards trigger with one slot free, the player receives one Constellation.

**Enhancement slots and visuals.** Each playing card starts with one unlocked Enhancement slot. Future mechanics can unlock a second and third slot, up to three per card. The term Enhancement refers here to the playing card Enchantments listed above. Runes and Essences remain separate.

Godot combines reusable layers with the existing card art. The first Enhancement sets the main finish, the second adds a border or accent, and the third adds a small identifying symbol. Keep the rank, suit and Rune stamp readable. The hover tooltip lists every active effect. Two copies of the same rank and suit can carry different upgrades.

Empowered uses blue lightning and Arcane uses purple stars. Both bonuses apply only when the card scores. Golden uses gold crowns and Steel uses silver shields. Crystal uses turquoise gems and Lucky uses green clovers. Wild uses a multicolored finish and prism symbols. More elaborate visual effects are planned for a later release. Rank and suit changes preserve Enhancements. Duplicate copies them onto an independent card.

Wild matches any suit for hand evaluation and future suit-based Artifact effects. It preserves the card's rank and printed suit. The deck viewer counts each copy once under its printed suit. Five cards form a Flush when all non-Wild cards share a suit, including when all five cards are Wild. Straight Flush and Royal Flush still require the correct ranks.

Each Steel effect on a card left in hand multiplies the multiplier by 1.5 after Artifacts and before enemy passives. Playing the card removes its bonus for that play, even if it does not score. Keep fractional values until rounding final damage down. Each Golden effect still in hand after removing the winning play grants 3 coins once. The victory screen lists this bonus separately.

**Enhancement stacking.** Each copy occupies one unlocked slot on a playing card. The three-copy examples assume all three slots are unlocked.

| Enhancement | Stacks on one card | Effect per copy | Combined effect with three copies |
| --- | --- | --- | --- |
| Empowered | Yes | Add 30 points | +90 points |
| Arcane | Yes | Add 4 to the multiplier | +12 to the multiplier |
| Wild | No | Count as any suit | One copy maximum |
| Crystal | No | Double the multiplier, then roll a 25% chance to break after the card scores | One copy maximum |
| Golden | Yes | Grant 3 coins if the card remains in hand when the player wins the battle | 9 coins |
| Steel | Yes | Multiply the multiplier by 1.5 while held in hand | ×3.375 |
| Lucky | Yes | Roll a 20% chance to add 20 to the multiplier and a separate 5% chance to gain 20 coins | Three independent rolls for each bonus |

Only scoring cards trigger Crystal and Lucky. The preview includes Crystal's guaranteed multiplier. Random effects roll once per committed play and appear during the attack animation. Lucky adds its multiplier bonus before Artifacts. Each scoring Crystal then doubles the multiplier before Steel and enemy passives apply.

If Crystal breaks, the play keeps its full score. Remove that specific card and all its modifiers from the deck for the rest of the run. Other copies of the same rank and suit are unaffected. The removal persists across battles and saves.

Each Lucky copy can trigger both bonuses on the same play. With three copies, the game makes six independent rolls in total.

**Enhancement replacement.** When all unlocked slots are occupied, the player chooses which Enhancement to replace. Show the incoming effect alongside the current effects. Even with only one unlocked slot, wait for the player to confirm. Replace only the chosen slot and preserve the other effects and their positions. Cancel leaves the card unchanged and keeps the Spell in inventory.

**Creation Spells.** These four Spells appear in Spell Packs and as individual shop offers at a provisional price of 4 coins each. A stored Spell frees its slot before generating rewards. Buy & Use requires enough space before payment. A blocked action preserves the stored Spell or leaves the offer unsold and the balance unchanged.

| Spell | Reward and space requirements |
| --- | --- |
| Conjure | Create one or two random Spells, depending on free consumable slots. |
| Stargaze | Create one or two random Constellations, depending on free consumable slots. |
| Summon | Fill one free Artifact slot with a random Artifact the player neither owns nor has available for purchase in the current shop. |
| Alchemy | Require two free consumable slots and create one random Spell and one random Constellation. |

Conjure and Stargaze draw distinct cards within each use. Orbit still creates one Twins Constellation.

**Economy Spells.** All four appear in Spell Packs and as individual shop offers at a provisional price of 3 coins. Use is disabled when the gain is zero. Players can still store the Spell if they have a free slot.

| Spell | Coin gain |
| --- | --- |
| Fortune | Match the current balance up to a gain of 20. Buy & Use deducts the price first. |
| Treasure | Gain 8 coins. |
| Prosperity | Gain 3 coins per owned Artifact at the time of use. |
| Sacrifice | Gain the destroyed card's base points in coins. Aces yield 11, face cards yield 10 and number cards yield their rank. |

Fortune, Treasure and Prosperity support Buy & Use even with full consumable slots. Sacrifice requires a card in battle.

**Card-targeting Spells.** Duration depends on the Spell. All 31 variants below change the deck for the rest of the run, including after saving and continuing. Each requires at least one eligible card in battle. Invalid selections leave the Spell in inventory. The provisional price is 3 coins per individual Spell.

| Spell | Maximum targets | Effect |
| --- | ---: | --- |
| Rose, Ruby, Clover, Shade | 1 each | Change to Hearts, Diamonds, Clubs or Spades respectively. |
| Each suit family, II or III | 2 or 3 | Apply the same suit change to more cards. |
| Rise | 2 | Advance one rank. |
| Leap | 2 | Advance two ranks. |
| Ascend | 1 | Advance three ranks. |
| Void, Void II, Void III | 1, 2 or 3 | Destroy the selected cards. |
| Empower | 1 | Apply Empowered to add 30 points when the card scores. |
| Infuse | 1 | Apply Arcane to add 4 to the multiplier when the card scores. |
| Gild | 1 | Apply Golden to earn 3 coins if held at victory. |
| Forge | 1 | Apply Steel to multiply the multiplier by 1.5 while held. |
| Crystallize | 1 | Apply Crystal for a doubled multiplier and a 25% chance to break after scoring. |
| Charm | 1 | Apply Lucky for independent chances to gain multiplier and coins when scoring. |
| Prismatic | 1 | Apply Wild so the card can match any suit while retaining its rank. |
| Mint | 1 | Apply Wealth to gain 3 coins when the card scores. |
| Scribe | 1 | Apply Mystic to create a random Spell when the card is discarded. |
| Enlighten | 1 | Apply Wisdom to earn the winning hand's Constellation if held at victory. |
| Resonate | 1 | Apply Echo to trigger the card's scoring effects twice. |
| Sacrifice | 1 | Destroy one selected card and grant coins as described under Economy Spells. |
| Duplicate | 1 | Insert an independent copy of the selected card's current rank and suit into the draw pile at a random position. Keep the original in hand and preserve the order of the other cards. |

Suit changes require every selected card to have a different suit from the target. Ranks wrap from Ace to 2. Destruction refills the hand from the remaining pile as far as possible without spending a play or discard.

**Constellations.** Each combination starts at Run Level 1 by default. Future modifiers may raise its starting level. A Constellation only raises its matching combination by one level for the current run. Each level above 1 increases both base bonus and multiplier. The prototype uses +5 bonus and +1 multiplier per level for all hands pending balancing. This grants no permanent XP.

| Constellation | Combination |
| --- | --- |
| Beacon | High Card |
| Twins | Pair |
| Scales | Two Pair |
| Trinity | Three of a Kind |
| Arrow | Straight |
| River | Flush |
| Hearth | Full House |
| Fortress | Four of a Kind |
| Comet | Straight Flush |
| Sovereign | Royal Flush |

#### Planned shop layout

The sidebar shows the next opponent's portrait, name, category, HP, and passive ability so the player can plan purchases for the chosen route.

Players can obtain Artifacts only through the shop. Battles and special events do not award them.

| Area | Default slots | Offers |
| --- | ---: | --- |
| Upper row | 2 | Artifacts, Spells, and Constellations by default. Individual playing cards and Forbidden Magic require their respective Blessings. |
| Lower left | 1 | The current world's Blessing, available until purchased or replaced on entering a new world. |
| Lower right | 2 | Packs of Artifacts, Spells, Forbidden Magic, Constellations, or regular playing cards. |

Merchant's Favor adds one individual offer. Deep Pockets adds one pack offer. Both preserve existing offers and purchases.

Regular playing cards of all ranks from Ace down to 2 are excluded from individual shop offers by default. Buying the corresponding Blessing makes them eligible for random offers and rerolls for the rest of the run. Playing Card Packs remain available without this Blessing.

Forbidden Magic is available only in Forbidden Magic Packs until the player buys its dedicated Blessing. For the rest of the run, Forbidden Magic can also appear in individual offers and rerolls. Because these cards are more powerful, they appear less often than the default categories even after the unlock. The exact chance remains open for balancing.

#### Shop reroll

A paid **Reroll** refreshes only individual card offers. Pack offers and the current world's Blessing remain unchanged. If the player has already bought the Blessing, its slot stays empty.

The first shop reroll in each world costs 5. Each use increases the price of the next reroll by 1 (5, 6, 7, 8, ...). The price carries over between shops in the same world and resets to 5 when the player enters a new world.

#### Selling cards

Players can sell cards at any time during a run, including during battles. Only owned Artifacts, Spells, and Constellations are eligible for sale. Selling a card frees its slot. The resale price is 50% of the card's original price, rounded down to the nearest whole number, with a minimum of 1.

#### Shop packs

Each pack contains cards from a single category. All five categories share the four formats below.

Basic, Standard, Premium and Ultimate describe pack formats. Any future differences in card appearance rates are independent of equipment rarity.

Playing Card Packs offer cards of any suit and rank from Ace down to 2, including Kings, Queens, and Jacks. Cards may be unmodified or carry Runes, Enchantments, and Essences in any combination. A single card can have all three modifier types at once. Only Radiant, Ethereal and Iridescent are eligible Essences for playing cards.

In Playing Card Packs, the chance of rolling a modified card increases with each tier from Basic through Ultimate. Premium and Ultimate packs always show at least one modified card among the five choices. Exact probabilities remain open for balancing.

Players confirm one card at a time. In Ultimate packs the first choice takes effect immediately on confirmation. The player then chooses from the four remaining cards. **Skip** closes the pack without a refund and preserves any confirmed reward.

| Format | Cards shown | Cards the player chooses |
| --- | ---: | ---: |
| Basic | 2 | 1 |
| Standard | 3 | 1 |
| Premium | 5 | 1 |
| Ultimate | 5 | 2 |

Each category and format combination has three cosmetic variants of its wrapper illustration. The artwork has no effect on gameplay. The five categories and four formats yield 20 distinct packs and 60 wrapper illustrations in total.

**Forbidden Magic activation.** Players may change the current selection before confirming. Each confirmation casts one card immediately. Skipping never reverses an earlier cast. Individual cards activate immediately on purchase. Neither display nor pack opening activates magic.

#### Blessing availability

The v0.0.39 prototype treats the entire run as one world. Its seven possible Blessings are Extra Pocket (+1 consumable slot, 10 coins), Ancient Vault (+1 Artifact slot, 15 coins), Merchant's Favor (+1 individual offer, 12 coins), Bargain (−2 coins on current and future rerolls, 10 coins), Deep Pockets (+1 pack offer, 15 coins), Open Market (individual playing cards, 10 coins) and Dark Pact (rare individual Forbidden Magic offers, 10 coins). Dark Pact currently gives each newly rolled slot a provisional 5% chance of Forbidden Magic. Open Market gives each newly rolled slot a provisional 25% chance of a standard card costing 3 coins.

Blessings are sold exclusively through the dedicated shop offer. They never appear in packs.

At the start of each world, the game randomly selects one Blessing to offer for sale. It stays available until the player buys it or leaves that world. Once purchased, its effect lasts for the rest of the run, and no other Blessing appears for sale in that world. Entering a new world replaces any unpurchased offer with a different Blessing.

Only some Blessings are stackable. After purchase, a stackable Blessing can appear again in a later world of the same run. Each additional purchase adds to its effect. A non-stackable Blessing leaves the selection pool for the rest of the run once purchased.

#### Default card slots

- **Artifacts** have five dedicated slots. Each Artifact occupies one slot.
  Players can hold only one copy of each Artifact at a time unless a special effect explicitly allows duplication.
  Players can freely reorder Artifacts at any time, including during battles. Artifact effects activate in the order chosen by the player.
- **Spells and Constellations** share two consumable slots. Each card occupies one slot, allowing two Spells, two Constellations, or one of each.
  Players can hold multiple copies of the same Spell or Constellation, limited only by available consumable slots.
- **Forbidden Magic** cards never occupy a consumable slot and cannot be saved for later use.

Players can save consumables bought in the shop or obtained from packs for later use. Using a card consumes it and frees its slot.

#### Buy & Use

With full consumable slots, players can buy a consumable only through **Buy & Use**. This action applies the purchased card immediately without storing it. The shop checks that the effect can resolve in full before charging the player.

- A Constellation that upgrades a poker hand can be bought and used even when both slots are full.
- A Spell that changes suits requires eligible playing cards in front of the player. Without valid targets, the player needs a free slot to buy and store the Spell for later.
- A card that grants Constellations places them in consumable slots for later use. It does not activate them automatically. The shop blocks the purchase if there are too few free slots for the generated cards.

## 7. Modes and customization

Multiple modes are a confirmed goal. The main mode is in planning. Other candidates include Endless, Campaign, Tower, Survival, Daily Challenge, Hardcore, Arena, Hunt, Sandbox, Expedition, and Grind.

Customization proposals include card backs, individual card appearances, frames, holographic and prestige effects, scoring animations, table themes, animated backgrounds, avatars, player titles, and sound effects.

## 8. Art and technology

Detailed art work is deferred. The palette, logo, interface, typography, animations, shaders, and soundtrack remain open.

The project uses Godot 4 with C# and Git on [GitHub](https://github.com/feliperrs/Deckfinity). See [Stage 00](stage-00.md) for the verified environment.

Modular architecture is proposed. BigInteger is under consideration for very large values. Automated tests are planned. Long-term save format, database needs, resolution, frame rate, and additional languages remain open.

**Poker Hands.** During play, a reference table shows all ten combinations with example cards, card points, base bonuses, multipliers and totals calculated using the current scoring rules. Opening and closing the guide preserves the selection and costs no actions.

**Deck viewer.** During play, players can inspect remaining cards and totals by suit and rank without revealing deal order or spending an action. Four rows show all 52 card faces from Ace to Two. Remaining is the default view. Full Deck shows the complete deck without status badges. Sidebar icons count aces, face cards, number cards and suits for the active view alongside individual rank counts. Dimmed cards carry status labels for the current battle. Hover enlarges a card and displays its points and status. Returning preserves the selection.

**Main menu.** Play and Quit are always available on the home screen. A saved run adds Continue between them as the default selection. Starting over requires explicit confirmation. Cancel and Esc preserve the save.

**Game menu prototype.** Esc opens the menu during a run. Resume preserves the current selection. Settings includes fullscreen. Save and Exit stores one local JSON snapshot for Continue. Abandon Run asks for confirmation before clearing progress. The engine keeps running while the menu is open.

## 9. Development process

For each feature, discuss the idea, define the rules, and record them here. Then implement the feature, explain the C# code, test it, gather player feedback, fix issues, and adjust balance. After approval, record the change in version control.

## 10. Design status

The original topic numbers identify areas for review. A proposed feature can still have pending rules.

| Status | Topics |
| --- | --- |
| Defined | 01 Project identity, 02 Concept, 03 Pillars, 33 Core technologies, 34 Development process |
| Partial | 04 Run structure, 05 Worlds, 06 Encounters, 07 Deck behavior, 08 Poker hands, 21 Game modes, 22 Customization, 26 Art direction |
| Partial | 09 Scoring, 10 Multipliers, 13 Economy, 14 Shop, 17 Experience, 19 Prestige |
| Pending | 11 Difficulty, 12 Boss mechanics, 15 Special cards, 16 Artifacts |
| Pending | 18 Card progression, 20 Skill tree, 23 Achievements, 24 Collections, 25 UI and UX |
| Partial | 28 Saving |
| Pending | 27 Audio and music, 29 Balance, 30 Accessibility, 31 Localization, 32 Steam integration |

## 11. Revision history

| Version | Date | Change |
| --- | --- | --- |
| 0.1.0 | 2026-12-17 | Consolidated the initial decisions, proposals, and open questions. |
| 0.1.1 | 2026-12-17 | Defined the default opening hand of 8 cards and allowed upgrades to change its size. |
| 0.1.2 | 2026-12-17 | Set the five-card play limit, default plays and discards, and run defeat conditions. |
| 0.1.3 | 2026-12-17 | Confirmed automatic hand refills after plays and discards. |
| 0.1.4 | 2026-12-17 | Set the default discard range to 1–5 cards, with an upgradeable maximum and a fixed cost of one discard action. |
| 0.1.5 | 2026-12-17 | Confirmed a full reshuffle before each score challenge while preserving deck modifications. |
| 0.1.6 | 2026-12-17 | Confirmed immediate run defeat if the score remains below the target after the last play. |
| 0.1.7 | 2026-12-17 | Allowed play to continue without refills after the draw pile runs out. |
| 0.1.8 | 2026-12-17 | Fixed the minimum at 1 card per play and confirmed an adjustable maximum of 5 by default. Each play costs one action. |
| 0.1.9 | 2026-12-17 | Defined which played cards score by default and how upgrades, abilities, or artifacts can extend scoring to extra cards. |
| 0.1.10 | 2026-12-17 | Adopted traditional poker rankings for hand selection and allowed effects to change the selection or score multiple combinations. |
| 0.1.11 | 2026-12-17 | Counted shared cards once per play by default while allowing special effects to repeat their points. |
| 0.1.12 | 2026-12-17 | Set base values for all 13 ranks across all four suits. |
| 0.1.13 | 2026-12-17 | Apply the multiplier to the sum of card points and the combination bonus. |
| 0.1.14 | 2026-12-17 | Approved initial bonuses and multipliers for all ten poker hands. |
| 0.1.15 | 2026-12-17 | Added combination multipliers by default and allowed special effects to multiply them instead. |
| 0.1.16 | 2026-12-17 | Defined separate permanent and run levels for each poker hand category. |
| 0.1.17 | 2026-12-17 | Defined three sources of permanent hand XP and allowed bonuses from skills and other modifiers. |
| 0.1.18 | 2026-12-17 | Defined six sources of Run Level progression and clarified which gains reset after each run. |
| 0.1.19 | 2026-12-17 | Capped Permanent Level at 100 per hand category and allowed unlimited optional prestige and uncapped Run Levels. |
| 0.1.20 | 2026-12-17 | Approved seven reward types for hand category prestige, including dedicated upgrade trees and milestone rewards. |
| 0.1.21 | 2026-12-17 | Set the post-prestige Permanent Level to 1 and approved progressive retention of level bonuses. |
| 0.1.22 | 2026-12-17 | Approved progressive prestige requirements for hand categories and possible skill-based reductions. |
| 0.1.23 | 2026-12-17 | Restricted hand category prestige to the main menu between runs. |
| 0.1.24 | 2026-12-17 | Approved saving excess permanent XP for the next prestige and converting a portion into permanent resources. |
| 0.1.25 | 2026-12-17 | Defined independent XP curves for permanent and run levels, with possible prestige and skill modifiers. |
| 0.1.26 | 2026-12-17 | Awarded both types of play XP to each scoring combination and allowed skills and artifacts to reward other combinations. |
| 0.1.27 | 2026-12-17 | Defined seven factors for XP gain per play and limited the influence of score. |
| 0.1.28 | 2026-12-17 | Combined automatic point gains with multiplier increases, ability unlocks, milestone choices, and special rewards. |
| 0.1.29 | 2026-12-17 | Defined permanent upgrade trees with paid point redistribution and temporary choices with paid rerolls. |
| 0.1.30 | 2026-12-17 | Set the number of temporary upgrade rarity tiers to 10. |
| 0.1.31 | 2026-12-17 | Recorded provisional names, order, and colors for the ten temporary upgrade tiers. |
| 0.1.32 | 2026-12-17 | Made all ten tiers available from the first run and defined how progression, luck, events, and challenges affect rewards. |
| 0.1.33 | 2026-12-17 | Defined the six components of the hybrid luck system. |
| 0.1.34 | 2026-12-17 | Approved unlimited luck with adjustable soft caps and diminishing returns. |
| 0.1.35 | 2026-12-17 | Clarified that dealing is automatic and players have no manual draw action. |
| 0.1.36 | 2026-12-17 | Defined card selection followed by a single click on Discard. |
| 0.1.37 | 2026-12-17 | Added descending hand order and a live combination preview. |
| 0.1.38 | 2026-12-17 | Defined escalating battle rewards and bonuses for unused actions. |
| 0.1.39 | 2026-12-17 | Added three temporary shop upgrades and a per-visit purchase limit. |
| 0.1.40 | 2026-12-17 | Documented the Esc menu and single local run save prototype. |
| 0.1.41 | 2026-12-17 | Added remaining deck visibility and per-challenge card history. |
| 0.1.42 | 2026-12-17 | Added the Poker Hands reference table with scoring examples. |
| 0.1.43 | 2026-12-17 | Defined three prototype battles, fixed passives and future random passives. |
| 0.1.44 | 2026-12-17 | Added the first visual battle prototype with a sidebar, enemy portraits and a fanned hand. |
| 0.1.45 | 2026-12-18 | Added classic faces, twelve double-ended court designs and the infinity card back. |
| 0.1.46 | 2026-12-18 | Added hover details, animated selection and scoring highlights. |
| 0.1.47 | 2026-12-18 | Added animated discards and a pile that reflects the remaining deck. |
| 0.1.48 | 2026-12-18 | Added attack animation and shared refill behavior. |
| 0.1.49 | 2026-12-18 | Replaced the deck table with illustrated cards and status labels. |
| 0.1.50 | 2026-12-18 | Added the victory panel and animated reward breakdown. |
| 0.1.51 | 2026-12-18 | Added the Game Over panel and final battle summary. |
| 0.1.52 | 2026-12-18 | Recorded the eight approved progression system names and their intended roles. |
| 0.1.53 | 2026-12-18 | Defined five progression card types and deferred the separate equipment system. |
| 0.1.54 | 2026-12-18 | Defined default Artifact slots and shared consumable slots for Spells and Constellations. |
| 0.1.55 | 2026-12-18 | Clarified that Forbidden Magic takes effect immediately when revealed and uses no consumable slots. |
| 0.1.56 | 2026-12-18 | Defined Blessing pricing, availability, and effect duration. |
| 0.1.57 | 2026-12-18 | Clarified when a Blessing offer expires and how it changes between worlds. |
| 0.1.58 | 2026-12-18 | Defined random Blessing selection at the start of each world. |
| 0.1.59 | 2026-12-18 | Defined which purchased Blessings can appear again and stack during a run. |
| 0.1.60 | 2026-12-18 | Documented shop-exclusive Artifacts, the proposed shop layout, and open questions about packs. |
| 0.1.61 | 2026-12-18 | Confirmed that Blessings never appear in packs. |
| 0.1.62 | 2026-12-18 | Confirmed individual and pack availability for four card types and defined how Runes appear on playing cards. |
| 0.1.63 | 2026-12-18 | Defined four separate pack categories, four choice formats per category, and three cosmetic wrapper variants per format in each category. |
| 0.1.64 | 2026-12-18 | Named the four pack formats Basic, Standard, Premium, and Ultimate. |
| 0.1.65 | 2026-12-18 | Added Playing Card Packs and the option to skip any opened pack without a refund. |
| 0.1.66 | 2026-12-18 | Confirmed that Playing Card Packs can offer unmodified cards and any combination of Runes, Enchantments, and Essences. |
| 0.1.67 | 2026-12-18 | Added tier-based modifier odds and a guaranteed modified card in Premium and Ultimate Playing Card Packs. |
| 0.1.68 | 2026-12-18 | Applied increasing odds of higher-rarity cards to all five pack categories. |
| 0.1.69 | 2026-12-18 | Set default shop capacity to two individual cards, one dedicated Blessing, and two packs, with room for future expansion. |
| 0.1.70 | 2026-12-18 | Limited paid rerolls to individual card offers. Packs and Blessings remain unchanged. |
| 0.1.71 | 2026-12-18 | Set the starting shop reroll price to 5 per world, with increases after each use. |
| 0.1.72 | 2026-12-18 | Set the shop reroll price increase to 1 per use. |
| 0.1.73 | 2026-12-18 | Limited card sales to owned Artifacts, Spells, and Constellations. |
| 0.1.74 | 2026-12-18 | Set resale prices to half the original card price, rounded down with a minimum of 1. |
| 0.1.75 | 2026-12-18 | Allowed card sales at any time during a run, including during battles. |
| 0.1.76 | 2026-12-18 | Restricted duplicate Artifacts to special effects that explicitly allow duplication. |
| 0.1.77 | 2026-12-18 | Allowed players to reorder Artifacts at any time to control effect activation order. |
| 0.1.78 | 2026-12-18 | Allowed duplicate Spells and Constellations up to the available consumable slot limit. |
| 0.1.79 | 2026-12-18 | Defined Buy & Use eligibility, target requirements, and storage checks for generated Constellations. |
| 0.1.80 | 2026-12-18 | Placed route selection before the shop and defined the opponent preview for the chosen route. |
| 0.1.81 | 2026-12-18 | Required a specific Blessing to unlock individual playing card offers, including rerolls. |
| 0.1.82 | 2026-12-18 | Made Forbidden Magic exclusive to packs until its Blessing unlocks rare individual offers and rerolls. |
| 0.1.83 | 2026-12-18 | Documented the five prototype Blessings and the temporary one-world run. |
| 0.1.84 | 2026-12-18 | Defined Forbidden Magic activation on individual purchase or pack confirmation and added Dark Pact. |
| 0.1.85 | 2026-12-18 | Made Ultimate picks sequential and preserved confirmed rewards when skipping. |
| 0.1.86 | 2026-12-18 | Added Playing Card Packs, Open Market and run deck growth. |
| 0.1.87 | 2026-12-18 | Defined independent hand levels and one Constellation per combination. |
| 0.1.88 | 2026-12-18 | Defined 18 card-targeting Spells and persistent deck changes. |
| 0.1.89 | 2026-12-18 | Added Duplicate to individual offers and Spell Packs. |
| 0.1.90 | 2026-12-18 | Added four Economy Spells, payout previews and zero-gain checks. |
| 0.1.91 | 2026-12-18 | Added four Creation Spells and defined inventory requirements for stored use and Buy & Use. |
| 0.1.92 | 2026-12-18 | Planned three Enhancement slots per playing card, one unlocked by default, with reusable visual layers. |
| 0.1.93 | 2026-12-18 | Let players choose which Enhancement to replace when all unlocked slots are full. |
| 0.1.94 | 2026-12-18 | Defined stacking eligibility separately for each Enhancement. |
| 0.1.95 | 2026-12-18 | Confirmed stacking rules for all seven planned Enhancements. |
| 0.1.96 | 2026-12-18 | Set initial Crystal, Golden and Lucky values and clarified independent Lucky rolls. |
| 0.1.97 | 2026-12-18 | Confirmed that Crystal breakage destroys the scoring card for the rest of the run. |
| 0.1.98 | 2026-12-18 | Implemented Empowered and Arcane with layered card art and a replacement preview. |
| 0.1.99 | 2026-12-18 | Implemented Golden and Steel, fractional multipliers and a separate Golden payout on victory. |
| 0.1.100 | 2026-12-18 | Implemented Crystal and Lucky and separated guaranteed previews from random play outcomes. |
| 0.1.101 | 2026-12-18 | Added Prismatic and Wild, completing the seven initial Enhancements. |
| 0.1.102 | 2026-12-18 | Set a limit of one Rune per playing card, independent of Enhancement slots. |
| 0.1.103 | 2026-12-18 | Confirmed Spells, Forbidden Magic and pre-marked cards in Playing Card Packs as Rune sources. |
| 0.1.104 | 2026-12-18 | Required a comparison and player confirmation before replacing a Rune. |
| 0.1.105 | 2026-12-18 | Defined Echo as one extra activation of the scoring card and its individual effects. |
| 0.1.106 | 2026-12-18 | Defined two independent Crystal breakage rolls when Echo reactivates the card. |
| 0.1.107 | 2026-12-18 | Linked Wisdom rewards to the winning play's poker hand. |
| 0.1.108 | 2026-12-18 | Defined how Wisdom and Mystic handle rewards that exceed consumable capacity. |
| 0.1.109 | 2026-12-18 | Implemented Wealth, Mystic, Rune stamps and replacement previews. |
| 0.1.110 | 2026-12-18 | Implemented Wisdom rewards and Echo reactivation, completing the four initial Runes. |
| 0.1.111 | 2026-12-18 | Outlined four planned Essences for playing cards and Artifacts. |
| 0.1.112 | 2026-12-18 | Limited each playing card and Artifact to one Essence. |
| 0.1.113 | 2026-12-18 | Restricted Abyssal to Artifacts and excluded it from Playing Card Packs. |
| 0.1.114 | 2026-12-18 | Confirmed that Essences can come with cards and Artifacts or be applied through Spells and Forbidden Magic. |
| 0.1.115 | 2026-12-18 | Defined random and dedicated Essence Spells, including relative prices and rarity. |
| 0.1.116 | 2026-12-18 | Required confirmation for Essence replacement and protected Artifact capacity when replacing Abyssal. |
| 0.1.117 | 2026-12-18 | Defined Essence activation on scoring cards, Echo retriggers, and player-ordered Artifact resolution. |
| 0.1.118 | 2026-12-18 | Specified that each Artifact applies its own effect before its scoring Essence. |
| 0.1.119 | 2026-12-18 | Documented playing card Essences and their scoring order in v0.0.51. |
| 0.1.120 | 2026-12-18 | Documented Artifact Essences, battle layout and shop selection in v0.0.52. |
| 0.1.121 | 2026-12-18 | Documented the five Essence Spells, eligible targets and provisional balance in v0.0.53. |
| 0.1.122 | 2026-12-18 | Documented shop and pack Essence probabilities, persistence and capacity rules in v0.0.54. |
| 0.1.123 | 2026-12-18 | Documented four Forbidden Magic cards, random target selection and penalties in v0.0.55. |
| 0.1.124 | 2026-12-18 | Reserved the ten rarity tiers for future equipment and clarified the scope of pack tiers and temporary upgrades. |
| 0.1.125 | 2026-12-18 | Documented 24 suit Artifacts, stacking, scoring interactions and provisional prices in v0.0.56. |
| 0.1.126 | 2026-12-18 | Documented 30 rank Artifacts and overlapping rank groups in v0.0.57. |
| 0.1.127 | 2026-12-18 | Documented 60 poker hand Artifacts and combination matching rules in v0.0.58. |
| 0.1.128 | 2026-12-18 | Set the default balance eligible for Banker interest to 25 coins. |
| 0.1.129 | 2026-12-18 | Defined additive Investor discounts and a minimum product price of 1 coin. |
| 0.1.130 | 2026-12-18 | Allowed Gambler discounts to stack with Bargain and reduce reroll costs to zero. |
| 0.1.131 | 2026-12-18 | Defined independent coin rolls for each Prospector and Scavenger variant. |
| 0.1.132 | 2026-12-18 | Added victory bonuses, shop rounding and independent Prospector rolls on Echo. |
| 0.1.133 | 2026-12-18 | Defined nine stacking Support Artifacts, sale rules and reward interactions. |
| 0.1.134 | 2026-12-18 | Documented Amplifier prices, cumulative factors and left-to-right scoring. |
| 0.1.135 | 2026-12-18 | Added 12 suit multipliers and their interactions with Wild and Echo. |
| 0.1.136 | 2026-12-18 | Added 30 poker hand multipliers with variable prices and one activation per matching Artifact. |
| 0.1.137 | 2026-12-18 | Set the v1.0 launch goal at 300 Artifacts. |
| 0.1.138 | 2026-12-18 | Defined individual growth rules, optional caps and progress resets for unique evolving Artifacts. |
| 0.1.139 | 2026-12-18 | Documented growth for the first six planned evolving Artifacts. |
| 0.1.140 | 2026-12-19 | Added prices, progress persistence and Crystal interactions for six evolving Artifacts. |
| 0.1.141 | 2026-12-19 | Documented eight Risk & Reward Artifacts and their battle, scoring and shop interactions. |
| 0.1.142 | 2026-12-19 | Documented eight Rule Modifier Artifacts, scoring subsets and Chameleon rank selection. |
| 0.1.143 | 2026-12-19 | Documented ten Retrigger Artifacts, activation order, preview and independent roll rules. |
