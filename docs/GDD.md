# Deckfinity — Game Design Document

**Version** 0.1.51 · **Started** 2026-12-17 · **Phase** Pre-production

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

**Temporary upgrade choices.** At selected Run Level milestones, players choose one of three random upgrades by default. Upgrades come in different rarities. Players can pay to reroll the options. Skills can increase the number of choices and improve their quality. Selected upgrades last until the run ends.

**Temporary upgrade rarity.** Temporary upgrades have 10 rarity tiers. The following names, order, and color treatments are provisional.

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

**Rarity acquisition.** All ten temporary upgrade tiers can appear from the first run, although the highest tiers may be extremely rare. Higher difficulty increases the odds of higher tiers, and later worlds offer better rewards. Skills, artifacts, and prestige can improve luck.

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

**Victory panel.** A centered panel over the arena counts the base reward, unused play bonus and unused discard bonus into the displayed earnings and balance. Players can enter the shop before the tally ends. Restored victories show the completed tally. Final victory offers a new run or the main menu.

**Run coins.** The first battle victory awards 3 base coins. The base increases by 1 per battle (3, 4, 5, and so on). Each unused play adds 3 coins and each unused discard adds 1. A victory pays once, including the final battle. Defeat grants no reward. Coins carry over between challenges and reset when a new run starts.

**Shop prototype.** The upgrade system is due for a broader design review. The rules, effects, and prices below describe the working v0.0.18 prototype and remain provisional.

After each intermediate victory, players can buy each upgrade once per visit or continue without purchasing. Each purchase deducts coins immediately. Benefits stack across visits, apply from the next challenge, and expire at the end of the run.

| Upgrade | Benefit per challenge | Provisional price |
| --- | --- | ---: |
| Extra Play | +1 play | 10 coins |
| Extra Discard | +1 discard | 5 coins |
| Bigger Hand | +1 card in the opening hand and refill target | 8 coins |

Refreshing world choices costs resources. Later hand category prestiges require permanent currency and materials. Other currencies, materials, upgrade costs, card purchases and sales, and economic balance remain open.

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
