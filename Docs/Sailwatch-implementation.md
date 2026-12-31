# Sailwatch in Razorcrag Highlands

Start with Factor Sorra after **The Next Three Wagons**, or follow the north road to Nesk at the Relief Post at level 9. Rell's three-range hunt opens at 10 by the stable. The long westward journey becomes available at 11, and the Vault assault at 12. The last delivery goes to Hesk at North Gate.

The [design ledger](Sailwatch.md) describes the quest graph, assumptions and encounter budgets. The saved scene and the [quest definitions](../Assets/_Project/Configs/Quests/Sailwatch) determine the actual sites and dialogue. In the field, Deka's abandoned cookfire marks the tracks, the crew leaves messages on bread jars and the witness signs the weighing register. These use the finished props in the project.

## Town and routes

![Projected quest travel in the saved Highlands, with the earlier route projection in the inset](Sailwatch-travel.png)

The main map samples 64 routes per quest, favoring roads and lower gradients. The inset combines those routes with the earlier 44-quest survey. Flattening the navigation mesh for this map hides the stair ascent and the cave roof. The Unity path checks cover both locations separately.

- The five North Watch towers replace the old platforms and spiked roofs. Twenty Cinderhook curtain sections cover the exposed edges. The market uses the Oathfire cloth roofs, rails, ledgers and stock. At the exchange, Nima and the post share a covered outdoor counter to keep both accessible at grade.
- Dava and Bel sell supplies. Seli stocks reagents. Marn, Ena and Hurn cover armor, and Desh sells weapons. Borr, Veil and Ruun use the existing class lessons. Seven profession teachers, the banker, mailbox, six guards and sixteen other residents use the same runtime placement and session systems as the other towns.
- Five contacts in and around the eastern and southern routes are Nesk, Pella, Torren, Deka and Iri. Tekk and Bera serve the western camps. Varda, Rell and Oren work inside town.
- The Breach uses the same tower stairs for a second-floor pickup, 6.49 m above ground. The Vault objective drops from the ledger rack at 104 m to the inner peg at 92 m. The approaches to each camp can be traveled separately from the public road.
- The scene adds 140 homes, removes 77 earlier placements and relocates the Ash General and eleven Trog Casters with their original IDs. This gives 829 living homes and six training dummies. The 20 new level definitions share 16 population-specific loot tables. Sharing visual definitions does not grant credit. The three wolf packs have separate counters, and the upper defenders at the mills do not drop cord.
- Seven quest-only items have separate source images in [Art/Sailwatch](../Assets/_Project/Art/Sailwatch). Only the level 10 Sailcloth Embercrest rolls for Waxed Cord Bundles while a character needs them for **Threadbare**. Both roll eligibility and claim eligibility are checked. The other six come from quest acceptance or the loft.

## Economy and progression

Run `python Tools/SailwatchRoutes.py` to replay the [seven legs](Sailwatch.md#whole-journeys-and-the-leveling-check) with current quest assets. The script groups encounters by level within each leg, then pays the hand-ins in sequence. This changes some level crossings by a few fights compared with the design estimate. The previous quests still pay 23,792 base XP. The new 21 pay 19,800 XP and 1,200 copper before personal drops.

| Entry | XP earned per player | Projected exit | Warrior minutes with outdated / ordinary / exceptional gear |
| --- | ---: | --- | --- |
| Fresh 10 | 29,429 | 13 + 2,929 | 131 / 120 / 115 |
| Earlier quests, solo | 29,060 | 13 + 9,102 | 131 / 120 / 115 |
| Earlier quests, pair | 25,088 | 13 + 900 | 116 / 109 / 106 |
| Earlier quests, five | 22,509 | 12 + 5,616 | 103 / 100 / 98 |

These are route projections. The model assumes 96 contacts, 19.4 km of travel and continuous party eligibility. At the design estimate of 563 copper from kills and 675 for Warrior lessons, buying ten, seven or four supplies at 20 copper leaves 888, 948 or 1,008 copper. Buying a 350 copper catch-up weapon reduces each by 350. Exceptional gear halving supply use saves 100, 60 or 40 copper respectively. Party collection time, deaths and time spent waiting for spawns require connected measurements.

The level gap continues to affect the shared combat rolls, armor and XP calculations. No player-dependent spawns, special Sailwatch damage multipliers or new class ranks were introduced. Protocol 61 introduced the Sailwatch scene catalog. Protocol 62 introduced the [terrain revision](Sailwatch-environment.md). The corrected buildings, courts and navigation require protocol 63 on both client and server. Earlier clients still have the box colliders that blocked access to interiors.

## Verification

Run the Unity Edit Mode tests for `MMOSailwatchTests`, `MMORegionalCreatureTests`, `MMOHighlandPatrolTests`, `MMOWandTests` and `MMORedwaterQuestTests`. The saved scene is the authoring source. The initial installation pass requires the older scene and refuses a second install. `ClassicStudy.Sailwatch.Review` checks the current saved scene, including the player-build quest validator, interaction rays, stair access, road paths and patrol collisions.

Before releasing, use real connected sessions for the party, reconnect, corpse, inventory and difficulty cases in the [acceptance checklist](Sailwatch.md#acceptance-before-any-build).
