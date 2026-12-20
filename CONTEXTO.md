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
- `Scripts/Card.cs` -> Representa uma carta individual em batalha, com rank, naipe, Enhancements, Rune e Essence.
- `Scripts/PlayingCard.cs` -> Representa os dados persistentes de cada carta do baralho da partida e cria as instâncias de batalha.
- `Scripts/Deck.cs` -> Mantém a pilha restante, embaralha e distribui cartas na ordem da pilha.
- `Scripts/Game.Discard.cs` -> Anima o descarte, aplica seus efeitos e inicia a reposição da mão.
- `Scripts/HandEvaluator.cs` -> Identifica a combinação de poker, os padrões e as cartas que pontuam.
- `Scripts/ScoreCalculator.cs` -> Calcula a pontuação base e define `ScorePreview`.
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
- `ChallengeState` -> `Playing`, `ChallengeCleared`, `Shopping`, `Victory` e `GameOver`. O menu inicial é uma cena separada.
- `ScoreChallenge.Evaluate(...)`, `AwardVictory(...)` e `Advance()` -> Avaliam a batalha, concedem a recompensa e avançam a partida.
- `Campaign.WorldCount`, `BattleCount`, `WorldNumber(int battle)`, `BattleInWorld(int battle)` and `OpponentAt(int battle)` expose the campaign structure. `ScoreChallenge.Number` is the global one-based encounter index.
- `ScoreChallenge.Coins`, `Opponent` e `CurrentShop` -> Expõem saldo, inimigo atual e loja para a interface.
- `Card.RunCopy()` e `PlayingCard.CreateCopy()` -> Convertem entre a instância em batalha e os dados persistentes da carta.
- `Deck.Cards`, `Shuffle()` e `Deal(int count)` -> Consultam, embaralham e retiram cartas da pilha restante.
- `ScoreChallenge.ScoreHand(...)` -> Retorna `ScorePreview`. O total é `decimal.Truncate((CardPoints + HandBonus) * Multiplier)`. `Enemy.Resolve(...)` determina o dano contra o oponente.
- `ScoreChallenge.TryBuy(...)`, `CanUse(...)` e `TryUse(...)` -> Controlam compra, validação e uso de consumíveis. Spells com escolha usam `TryChooseSpell(...)`.
- `RunSave.Exists`, `RunSave.Load()`, `Write()` e `RunSave.Clear()` -> Controlam a persistência. Acrescente novos valores ao fim dos enums serializados para preservar os IDs dos saves.
- *(Listar apenas métodos/variáveis que outros sistemas precisam acessar)*

## 4. Status Atual
- **Pronto:** Deckfinity v0.0.92, publicada no GitHub no commit `ac77bdd`. Batalhas por turnos, avaliação de mãos, gatilhos, descarte com reposição automática, loja, pacotes, coleção e salvamento. A coleção tem 480 cartas: 300 Artifacts, 80 Spells, 30 Constellations, 40 Blessings e 30 Forbidden Magic.
- **v0.0.93 (user-approved):** Three worlds, four encounters per world (two normal, one elite and one boss), and eleven shops. Existing enemies and portraits are reused. HP is provisional and increases across encounters:
  - World 1: 300, 500, 650, 800.
  - World 2: 1000, 1250, 1600, 2000.
  - World 3: 2500, 3200, 4000, 5000.
  - Campaign progress is shown in battle, shop, victory and defeat screens. The saved global encounter index determines world progress. Legacy third-battle saves resume at the first world boss (battle 4).
  - Validation: .NET build passed with zero warnings and errors. An integration check against the compiled assembly covered all twelve battles, progression, victory and defeat states, rewards, eleven shops, portrait mapping, JSON round trips and legacy migration. In-engine visual validation remains pending.
- **Next step:** Map and path selection (v0.0.94), followed by an expanded enemy roster and difficulty/economy balancing. Equipment and its ten rarities are planned for a later stage.
