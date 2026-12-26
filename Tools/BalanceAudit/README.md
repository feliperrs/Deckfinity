# Deckfinity Balance Audit

Double-click `Run-BalanceAudit.cmd` at the repository root to run the default audit. The console stays open so you can read the result and find the reports. For custom runs, use PowerShell and the .NET 10 SDK.

```powershell
.\Tools\BalanceAudit\Run-BalanceAudit.ps1 -Runs 108
.\Tools\BalanceAudit\Run-BalanceAudit.ps1 -Runs 324 -Seed 153 -Difficulty 1 -Deck Standard
```

The script rebuilds the game before running the audit. Changes to the game catalog and effects are picked up from the new build. The default output is a new folder under `Tools/BalanceAudit/Reports`. Use `-Output` to choose a directory. Reports with the same names in that directory will be replaced.

| Report | Contents |
| --- | --- |
| `summary.md` | Completion rate, first shop, and results by battle for each profile |
| `battles.csv` | Individual battle results with plays, discards, damage relative to HP, coin balance, and shopping |
| `enemies.csv` | Results by enemy and battle, including win rate and median damage on defeat |
| `usage.csv` | Catalog coverage and the game's recorded counters by profile, category, and identity |

`usage.csv` includes rank and suit, Artifacts, Spells, Constellations, Blessings, Forbidden Magic, equipment, stones, enhancements, runes, and essences. Filter by category and identity, then compare draws, plays, scoring activations, retriggers, discards, shop appearances, pack appearances, and equipped hands. Unobserved catalog entries have zero counts. A newly added item can have no appearances in a small run, particularly if it is rare or requires a specific interaction. Damage in associated hands includes the whole hand's damage. Multiple rows can credit the same hand, so summing those rows does not measure damage attributable to the items.

The audit runs Classic with the chosen deck and difficulty. The fresh profile starts without permanent bonuses. The advanced profile holds player level 25, deck level 20 with Power II and Fortune I, passive Power II, six Rare level-15 items, and level-5 cards from ten through ace. Neither profile is loaded from disk or progresses between battles. The simulation does not open, modify, or save a real player profile.

Both profiles use the same decision policy and paired route, event, and draw seeds. The game retains its own randomness for shops, packs, and some effects, so reruns with identical options may still differ. The policy chooses hands by previewed damage and buys and uses a subset of the store options. It does not execute battle-only spells or generated-card choices, reroll, or equip loot. The chosen deck can be tested independently of profile unlocks. Run more than one batch when evaluating rare interactions. These reports measure the simulated policy and do not estimate human win rates.
