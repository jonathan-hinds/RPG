# Sailwatch in Razorcrag Highlands

Start with Factor Sorra after **The Next Three Wagons**, or follow the north road to Nesk at the Relief Post at level 9. Rell's three-range hunt opens at 10 by the stable. The long westward journey becomes available at 11, and the Vault assault at 12. The last delivery goes to Hesk at North Gate.

The [design ledger](Sailwatch.md) describes the quest graph, assumptions and encounter budgets. The saved scene and the [quest definitions](../Assets/_Project/Configs/Quests/Sailwatch) determine the actual sites and dialogue. In the field, Deka's supplies mark the cookfire, the crew leaves messages on bread jars and the witness signs the weighing register. These use the finished props in the project.

## Town and routes

![Projected quest travel in the saved Highlands, with the earlier route projection in the inset](Sailwatch-travel.png)

The map predates the five field-party changes and shows the original destinations. The main map samples 64 routes per quest, favoring roads and lower gradients. The inset combines those routes with the earlier 44-quest survey. Flattening the navigation mesh for this map hides the stair ascent and the cave roof. The Unity path checks cover both locations separately.

- The five North Watch towers replace the old platforms and spiked roofs. Twenty Cinderhook curtain sections cover the exposed edges. The market uses the Oathfire cloth roofs, rails, ledgers and stock. At the exchange, Nima and the post share a covered outdoor counter to keep both accessible at grade.
- Dava and Bel sell supplies. Seli stocks reagents. Marn, Ena and Hurn cover armor, and Desh sells weapons. Borr, Veil and Ruun use the existing class lessons. Seven profession teachers, the banker, mailbox, six guards and sixteen other residents use the same runtime placement and session systems as the other towns.
- Five contacts in and around the eastern and southern routes are Nesk, Pella, Torren, Deka and Iri. Tekk and Bera serve the western camps. Varda, Rell and Oren work inside town.
- The Breach uses the same tower stairs for a second-floor pickup, 6.49 m above ground. The Vault objective drops from the ledger rack at 104 m to the inner peg at 92 m. The approaches to each camp can be traveled separately from the public road.
- Sailwatch adds 157 homes, removes 77 earlier placements and relocates the Ash General and eleven Trog Casters with their original IDs. The [Breach expansion](Cinderhook/Breach.md) adds another 31 guards, giving 877 living homes and six training dummies. The 24 new level definitions share 20 population-specific loot tables. Sharing visual definitions does not grant credit. The three wolf packs have separate counters, and the upper defenders at the mills do not drop cord.
- Fifteen quest-only items have separate source images in [Art/Sailwatch](../Assets/_Project/Art/Sailwatch). Only the level 10 Sailcloth Embercrest rolls for Waxed Cord Bundles while a character needs them for **Threadbare**. Both roll eligibility and claim eligibility are checked. Salvagers and Signalmen carry a guaranteed personal tool while needed. Field pickups use distinct saved instance IDs.

## Guarded sites

The first six arrival triggers have become physical targets. Each original X/Z pair remains in the corresponding checklist. New pickups are within 25 m horizontally of the original centre. The other 60 quest definitions, existing creature homes, prerequisites and payouts stay unchanged.

| Quest | Original anchor X/Z | Field action |
| --- | --- | --- |
| The Fourth Axle | 1452/1934 | Take a prybar from the salvage crew and lever the brand off the rear axle. |
| Borrowed Warmth | 2455/2207 and 2512/2361 | Take three eggs, settle one in each warm cradle, and redirect the exhaust at Sail 3. |
| A Sail at Rest | 2082/2502 | Collect the wrench and three mirrors, including one upstairs, then jam the original receiver. |
| One Pair of Boots | 1668/1880 | Recover linen and a brace, fit them at Deka’s bedding and speak to him. |
| Six Steps Between Calls | 1606/2384 | Collect three mallets, sound the call on the stretched hide and take the reply to Tekk. |

Right-click each tool in the bag before targeting its site. The brace and mallets require all earlier pickups. Eggs leave the inventory one by one. Placement credit counts toward the number collected after reconnecting. The original Flap Hook is issued by Pella. Old discovery credits cannot satisfy the replacement objectives. Completed quest IDs remain intact.

Test each cast while under attack, with a full bag, with a second player at the same site and after a disconnect between egg placements. Verify the signal response only plays for the player who received credit. The scene authoring command **Tools / Classic Study / Sailwatch / Refresh field parties** rebuilds just these sites on a saved Highlands scene. Bake study navigation after changing structure positions.

## Economy and progression

Run `python Tools/SailwatchRoutes.py` to replay the [seven legs](Sailwatch.md#whole-journeys-and-the-leveling-check) with current quest assets. The script groups encounters by level within each leg, then pays the hand-ins in sequence. This changes some level crossings by a few fights compared with the design estimate. The previous quests still pay 23,792 base XP. The new 21 pay 19,800 XP and 1,200 copper before personal drops.

| Entry | XP earned per player | Projected exit | Warrior minutes with outdated / ordinary / exceptional gear |
| --- | ---: | --- | --- |
| Fresh 10 | 30,510 | 13 + 4,010 | 137 / 126 / 119 |
| Earlier quests, solo | 30,089 | 13 + 10,131 | 137 / 126 / 119 |
| Earlier quests, pair | 25,687 | 13 + 1,499 | 121 / 113 / 109 |
| Earlier quests, five | 22,813 | 12 + 5,920 | 106 / 102 / 100 |

These are route projections. The model assumes 107 contacts, 19.4 km of travel and continuous party eligibility. Holding the older 563 copper loot estimate constant for comparison and 675 for Warrior lessons, buying ten, seven or four supplies at 20 copper leaves 888, 948 or 1,008 copper. Buying a 350 copper catch-up weapon reduces each by 350. Exceptional gear halving supply use saves 100, 60 or 40 copper respectively. Party collection time, deaths and time spent waiting for spawns require connected measurements.

The level gap continues to affect the shared combat rolls, armor and XP calculations. No player-dependent spawns, special Sailwatch damage multipliers or new class ranks were introduced. Protocol 61 introduced the Sailwatch scene catalog. Protocol 62 introduced the [terrain revision](Sailwatch-environment.md). Protocol 63 updated the buildings, courts and navigation. Protocol 64 changed how conversations complete. Protocol 65 revised objectives, spawns and collision. The new Breach terrain and garrison require protocol 66 on both client and server. Earlier clients still have the box colliders that blocked access to interiors.

## Verification

Run the Unity Edit Mode tests for `MMOSailwatchTests`, `MMORegionalCreatureTests`, `MMOHighlandPatrolTests`, `MMOWandTests` and `MMORedwaterQuestTests`. The saved scene is the authoring source. The initial installation pass requires the older scene and refuses a second install. `ClassicStudy.Sailwatch.Review` checks the current saved scene, including the player-build quest validator, interaction rays, stair access, road paths and patrol collisions.

Before releasing, use real connected sessions for the party, reconnect, corpse, inventory and difficulty cases in the [acceptance checklist](Sailwatch.md#acceptance-before-any-build).
