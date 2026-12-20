# CONTEXTO DO PROJETO

## 1. Regras para a IA
- Leia APENAS os arquivos citados na tarefa atual (evite varrer o projeto inteiro).
- Mantenha a arquitetura atual, nomes de classes, sinais e padrões C# do Godot 4.
- Responda de forma direta e enxuta.
- Mantenha código, interface e documentação técnica em inglês. Converse com o usuário em português.
- Documente e teste cada etapa. Aguarde a validação do usuário antes do commit e do push para o GitHub.

## 2. Arquitetura e Scripts Principais
- `Scripts/MainMenu.cs` -> Controla o menu inicial, nova partida, continuação, coleção e saída.
- `Scripts/Game.cs` -> Coordena a partida, a mão, a seleção, a reposição automática e as transições de estado. Os arquivos `Game.*.cs` complementam a classe parcial `Game`.
- `Scripts/ScoreChallenge.cs` -> Define `ChallengeState` e reúne as regras de batalha, moedas, recompensas e progresso na classe parcial `ScoreChallenge`.
- `Scripts/Campaign.cs` -> Defines the worlds, encounters, enemy templates, and portrait mapping.
- `Scripts/Enemy.cs` -> Defines the enemy passive catalog, action limits, and contextual damage resolution.
- `Scripts/Game.Map.cs` -> Renders the campaign map, connected encounter choices, completed routes, and encounter details.
- `Scripts/Card.cs` -> Representa uma carta individual em batalha, com rank, naipe, Enhancements, Rune e Essence.
- `Scripts/PlayingCard.cs` -> Representa os dados persistentes de cada carta do baralho da partida e cria as instâncias de batalha.
- `Scripts/Deck.cs` -> Mantém a pilha restante, embaralha e distribui cartas na ordem da pilha.
- `Scripts/Game.Discard.cs` -> Anima o descarte, aplica seus efeitos e inicia a reposição da mão.
- `Scripts/HandEvaluator.cs` -> Identifica a combinação de poker, os padrões e as cartas que pontuam.
- `Scripts/ScoreCalculator.cs` -> Calcula a pontuação base e define `ScorePreview`.
- `Scripts/RewardCalculator.cs` -> Defines the per-battle base reward and the unused-action and Golden Card coin rates.
- `Scripts/RetriggerArtifacts.cs` -> Define `ActivationPlan` para as ativações e repetições das cartas pontuadas.
- `Scripts/PlayEffects.cs` -> Resolve efeitos da jogada, incluindo resultados aleatórios.
- `Scripts/Game.Attack.cs` -> Coordena a animação, a aplicação do dano e o consumo da jogada.
- `Scripts/Shop.cs` -> Gera e controla as ofertas da loja.
- `Scripts/Consumable.cs` -> Define o catálogo, preços, compra e uso de Spells e Constellations.
- `Scripts/CreationSpells.cs` -> Controla criação de recompensas, histórico de Echoes e escolhas de Divination, Discovery e Genesis.
- `Scripts/ArtifactCollection.cs` -> Organiza a coleção por categoria, página e informações ao passar o mouse.
- `Scripts/RunSave.cs` -> Grava, carrega, valida e remove a partida salva em `user://run.json`.
- *(Adicionar novos scripts principais aqui em 1 linha cada)*

## 3. Contratos e Sinais Importantes
- Sinais locais do Godot: `Pressed` aciona os botões e `Toggled` atualiza a seleção das cartas. A partida usa chamadas diretas entre sistemas, sem sinais globais personalizados de jogada, pontuação ou moedas.
- `ChallengeState` -> `Playing`, `ChallengeCleared`, `Shopping`, `Victory`, `GameOver` and `Map` (appended to preserve serialized values). O menu inicial é uma cena separada.
- `ScoreChallenge.Evaluate(...)`, `AwardVictory(...)` e `Advance()` -> Avaliam a batalha, concedem a recompensa e avançam a partida.
- `ScoreChallenge.CalculateReward(int battle, ...)` shares the reward schedule between the map, victory screen, and payout; existing legacy encounters retain their original schedule. `RerollPrice` increases per reroll and resets to `StartingRerollPrice` when a new shop is created.
- `Campaign.WorldCount`, `BattleCount`, `WorldNumber(int battle)`, `BattleInWorld(int battle)`, `EncounterAt(int world, int node)` and `ConnectionsFrom(int node)` expose the campaign structure. `ScoreChallenge.Number` is the global one-based battle index.
- `ScoreChallenge.Route` stores the ordered, world-local node IDs. `ChoiceBattle`, `AvailableEncounters()` and `TryChooseEncounter(int node)` govern the next route selection. `NextOpponent` becomes available after a valid choice.
- `ScoreChallenge.Coins`, `Opponent` e `CurrentShop` -> Expõem saldo, inimigo atual e loja para a interface.
- `Card.RunCopy()` e `PlayingCard.CreateCopy()` -> Convertem entre a instância em batalha e os dados persistentes da carta.
- `Deck.Cards`, `Shuffle()` e `Deal(int count)` -> Consultam, embaralham e retiram cartas da pilha restante.
- `ScoreChallenge.ScoreHand(...)` -> Returns the player's unmodified `ScorePreview`. `Enemy.Resolve(ScorePreview, BattleContext, playedCount, scoringCount)` returns the adjusted `EnemyHit`, shared by selection preview and actual attack. Damage is truncated after applying the enemy passive to the final card score. `Enemy.PlayLimit(...)` and `DiscardLimit(...)` apply resource penalties after upgrades, with minimums of 1 play and 0 discards.
- `BattleContext` captures pre-attack damage, previous plays and combination, remaining actions, and whether a discard occurred. HP phase checks use the health at the start of the attack; free and recycled discards count for Nightmare's passive.
- `ScoreChallenge.TryBuy(...)`, `CanUse(...)` e `TryUse(...)` -> Controlam compra, validação e uso de consumíveis. Spells com escolha usam `TryChooseSpell(...)`.
- `RunSave.Exists`, `RunSave.Load()`, `Write()` e `RunSave.Clear()` -> Controlam a persistência. Acrescente novos valores ao fim dos enums serializados para preservar os IDs dos saves.
- *(Listar apenas métodos/variáveis que outros sistemas precisam acessar)*

## 4. Status Atual
- **Pronto:** Deckfinity v0.0.92, publicada no GitHub no commit `ac77bdd`. Batalhas por turnos, avaliação de mãos, gatilhos, descarte com reposição automática, loja, pacotes, coleção e salvamento. A coleção tem 480 cartas: 300 Artifacts, 80 Spells, 30 Constellations, 40 Blessings e 30 Forbidden Magic.
- **v0.0.93 (published on GitHub, commit `2c84bbf`):** Three worlds, four encounters per world (two normal, one elite and one boss), and eleven shops. Existing enemies and portraits are reused. HP is provisional and increases across encounters:
  - World 1: 300, 500, 650, 800.
  - World 2: 1000, 1250, 1600, 2000.
  - World 3: 2500, 3200, 4000, 5000.
  - Campaign progress is shown in battle, shop, victory and defeat screens. The saved global encounter index determines world progress. Legacy third-battle saves resume at the first world boss (battle 4).
  - Validation: .NET build passed with zero warnings and errors. An integration check against the compiled assembly covered all twelve battles, progression, victory and defeat states, rewards, eleven shops, portrait mapping, JSON round trips and legacy migration. In-engine visual validation remains pending.
- **v0.0.94 (published on GitHub, commit `0091d69`):** Each world has eight fixed encounter nodes arranged in four stages (2 normal, 3 normal, 2 elite, 1 boss). Six valid routes per world produce 216 complete campaign routes. Each run still contains 12 battles and 11 shops.
  - The map opens before the first battle and after each non-final victory. The player chooses a connected encounter before entering the next shop; the shop previews the chosen enemy. The map displays enemy name, category, HP, passive and base reward, and highlights complete, available, locked, and skipped nodes. Completed world maps remain inspectable.
  - Alternative encounters reuse the existing Slime and Goblin templates and the HP and reward of their respective stage. The default routes retain the v0.0.93 enemies and progression. Each boss is the Skeleton King.
  - Campaign save format version 2 stores the selected route and map state. Version 1 saves continue along the default route; existing shop selections and active battles are preserved. Version 0 saves keep the previous boss migration.
  - Validation: .NET build passed with zero warnings and errors. Integration tests against the compiled assembly exercised all 216 paths, all 24 encounters, 12 battles and 11 shops per route, invalid choices, rewards, selected portraits, save loading in all four resumable states, and migrations from both previous campaign formats. In-engine visual validation remains pending.
- **v0.0.95 (published on GitHub, commit `3d46448`):** 24 distinct enemies and passives across The Fallen Kingdom, The Arcane Citadel, and The Abyss, including 21 new enemies, six elites and three bosses. The approved HP, rewards, and branching topology remain in place.
  - Enemy passives adjust the final score, multiplier, damage or action limits. Conditions include played/scoring card counts, hand combinations, attack history, discard history, remaining plays, and HP thresholds. The map, battle and shop expose enemy details. Three existing portraits are reused as temporary artwork.
  - Save format version 3 remembers the legacy encounter prefix. Saves from versions 0–2 preserve all previously selected opponents (including an active battle and a selected shop opponent); new choices use the expanded roster.
  - Validation: .NET build passed with zero warnings and errors. Tests covered all 24 enemies and passives, thresholds and action limits, 216 campaign paths, save migrations, 21,600 scoring cases across all 300 Artifacts, and representative battle Spell, Rune and Essence interactions. In-engine visual validation remains pending.
- **v0.0.96 (user-approved):** Balanced HP by encounter stage and economic rewards. The four stage HP values are:
  - World 1: 300, 450, 600, 800 (Goblin Warlord: 550 due to the reduced play limit).
  - World 2: 950, 1250, 1550, 2000.
  - World 3: 2400, 3000, 3800, 5000 (Infernal Dragon: 3600 due to unconditional 25% damage resistance).
  - Base rewards by world: 5/6/8/12, 8/10/13/17, and 12/15/20/25. The first eleven battles provide 126 base coins, and the full campaign provides 151. Unused plays grant 2 coins, unused discards 1, and held Golden Cards 3. Existing card prices, discounts, and card reward effects are preserved.
  - The reroll base cost is 5 coins (3 with Bargain), increases by 1 per reroll, and resets at the next shop. Free Trade and Gambler effects still apply.
  - Campaign save format version 4 preserves the previous roster, HP and reward schedules for encounters already selected. Existing shop prices and credited rewards are retained when loading; subsequent choices and shops use the new balance.
  - Validation: .NET build passed with zero warnings and errors. Integration checks covered 24 HP values, 216 complete paths, reward totals, rerolls, economic blessings and Artifacts, and migration from versions 0–3.
  - Automated gameplay sample: 216 planned routes, 72 per purchasing policy (conservative, balanced, economy-focused). 191 cleared World 1, 164 cleared World 2, and 97 completed the campaign (44.9%). Completion by policy: 34/72, 37/72, and 26/72. The sample recorded 2040 battle wins, 2847 purchases, 1262 packs, 530 rerolls, 1061 Constellation upgrades, and a peak balance of 257 coins. The simulation used the real scoring, passives, shops, rewards, and card effects, with a heuristic hand search and purchase policy; it did not model every manual card or battle Spell decision. These figures describe one randomized simulation sample. In-engine and human gameplay validation remain pending.
- **Next step:** Equipment system and its ten rarities (v0.0.97).
