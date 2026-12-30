# Regional creatures in Razorcrag Highlands

Protocol 48 groups 726 living creatures into 30 named populations across 52 combat definitions. Six practice dummies remain separate. The [full loot list](Highlands-regional-loot.csv) gives the source, level range, number of placements, areas, chance, quantity and quest conditions for each roll. The [protocol 47 combat audit](Classic-combat.md) documents the starting point.

## Design evidence

[Cutting Teeth](https://classicdb.ch/?quest=788) names a specific boar in Durotar. The [opening boar](https://www.classicdb.ch/?npc=3098) spans levels 1–2. Later [level 6–7](https://classicdb.ch/?npc=3099) and [level 8–9](https://classicdb.ch/?npc=3100) boars have distinct names and drop lists. In Elwynn, [Wolves Across the Border](https://classicdb.ch/?quest=33) directs new players to local wolves. The [young wolf](https://classicdb.ch/?npc=299) carries the quest meat. The [level 5–6 wolf](https://classicdb.ch/?npc=525) and [level 9–10 prowler](https://classicdb.ch/?npc=118) illustrate how the family can span a zone while [ordinary cooking meat](https://classicdb.ch/?item=2672) remains useful across populations.

Those examples informed the names, short level ranges, local quest directions and overlapping materials. The exact ranges, rates, fixed spawn assignments and union of existing gear rolls are design choices for this game. Classic database listings alone cannot establish the underlying loot algorithm.

## Field guide

The [Furnace redevelopment](Furnace/README.md) added 16 Stalkers after Cinderhook added 24 guards. The Highlands now has 766 living creatures plus six practice dummies. Protocol 48 test and shipment counts below describe the earlier release.

| Family | Population, levels and placement count | Location |
| --- | --- | --- |
| Wolves | Briar Wolf 2–3 (38), Crag Wolf 4–5 (62), Flint Wolf 7–9 (47) | Oathfire, outlying ranges, Redwater and its northern trail |
| Boars | Thistle Boar 2–3 (22), Bramble Boar 4–5 (24), Ridgeback Boar 4–5 (61), Ironhide Boar 7–9 (56) | Opening meadows, Oathfire outskirts, northern uplands, Redwater |
| Green Orjins | Orjin 4–5 (33), Shale Orjin 4–5 (36), Reed Orjin 7–9 (43) | Oathfire, northern uplands, Redwater |
| Gold Orjins | Dawnscale Orjin 7–8 (95), Sunscale Orjin 7–9 (22) | Outer ranges, Redwater including Reedmere and Furnace scrub |
| Spiralhorns | Dun Spiralhorn 7–8 (14), Rustmane Spiralhorn 7–9 (10) | Redwater grazing grounds. The unused 4–5 Spiralhorn definitions retain their own pool. |
| Ogres | Orchard Ogre 5 (8), Falls Ogre 5 (7) | Bone Orchard and Dry Falls |
| Bristlebacks | Bristleback 3 (22), Bristleback Forager 3 (4), Bristleback Scout 3 (9) | Local attackers, docile scavengers, northern scouts |
| Bristleback troops | Bristleback Invader 4 (24), Bristleback Guard 4 (17), Bristleback Lancer 9–10 (5) | Opening camps, northern redoubt, Redwater spear line |
| Canyon | Ash Stalker 5 (11), Furnace Stalker 9–10 (22), Ash General 7 (1) | Ash cut, Furnace and chamber, last picket |
| Other wildlife and casters | Embercrest 7–8 (20), Trog Caster 5 (11) | Redwater and the Breach |
| Cinderhooks | Cinderhook Outrunner 8 (26), Cinderhook Mystic 9 (10), Cinderhook Roadman 10 (6) | The three roles keep their separate rewards along the toll road. |

The same name can cover several fixed spawn levels. Respawning preserves each placement's level. No player scaling or random rerolls were introduced. Ten of the opening wolves and eight boars now spawn at level 3. The 62 outlying former level 2 wolves split into 32 level 4 and 30 level 5 Crag Wolves. New levels use their own health, armor, attack, core attributes and XP. The other 646 creatures keep their levels. The positions and stable IDs stay intact.

| Newly authored level | Health | Base armor | Base swing damage | Base XP |
| --- | ---: | ---: | ---: | ---: |
| Briar Wolf 3 | 72 | 22 | 5–8 | 60 |
| Thistle Boar 3 | 78 | 38 | 5–8 | 60 |
| Crag Wolf 4 | 86 | 54 | 7–10 | 65 |
| Crag Wolf 5 | 100 | 85 | 9–12 | 70 |

## Quest routes

- **Scraps for the Stores** points to the 38 Briar Wolves near Oathfire. Each can drop a Matted Pelt at the original 45% rate. The quest takes five. The old offer erroneously suggested bristlebacks. **Wolves at the Palisade** accepts kills from both levels, including eligible party credit. **Meat for the Weaponmaster** guides players to the same packs. Wolf Meat remains a common cooking ingredient and previously collected meat still counts.
- **Trophies for Doubters** directs players to 22 Thistle Boars. Each keeps the original 40% Cracked Tusk roll. More distant boars and ogres no longer supply this trophy.
- The opening War Charm roll stays on the 22 local aggressive Bristlebacks. Only the 24 opening Invaders supply the Signal Horn. The Ash Stalkers supply the gated Ember Core roll. The Ash General retains its own bonus drops. The world-object rune objective stays tied to the stones.
- **Between the Packs** and **The Long Patrol** accept all 47 Flint Wolves. Each requires five kills. The Long Patrol also requires discovery of the patrol camp.
- Redwater pass, flats, ridge and Furnace objectives name their local species. High Ground accepts any combination of Flint Wolves, Reed Orjins and Sunscale Orjins. All 44 quest IDs, objective IDs and objective positions within the save data remain unchanged.

## Reward rules and maintenance

Each population owns one loot asset. It includes each formerly eligible item once, with no per-level exclusions. Currency quantity still scales with enemy level. Required equipment levels remain in force. A lower-level enemy can now drop equipment the player will grow into. Several independent rolls can succeed at once.

The 4–5 Oathfire Orjins already had the same eligible drops. Their pool includes Mender's Slippers, Bitterroot Gloves, Ironshod Marchers and the Mistcaller's Drape. The 7–9 Reed Orjin pool adds all four of its own former level-specific weapon rolls to each level. No Redwater gear moved into the opening pool. Wolf Meat overlaps across all three packs. Only Flint Wolves supply Wolf Ribs. These existing material and vendor drops are more common in specific populations. The table shows the old and new chances per kill.

| Population | Drop | Previous | Current |
| --- | --- | ---: | ---: |
| Crag Wolf | Dull Wolf Fang | 22% | 27.5% |
| Ridgeback Boar | Stiff Bristles | 41% | 51.25% |
| Shale Orjin | Torn Orjin Fin | 24% | 30% |
| Dawnscale Orjin | Golden Sap | 18% | 22.5% |
| Bristleback Scout | Straight Quills | 23% | 28.75% |
| Bristleback Guard | Straight Quills | 27% | 33.75% |
| Falls Ogre | Dented Pewter Cup | 34% | 42.5% |

## Quest authoring

When adding a level, use the same `populationId`, display name and loot asset as its local peers. Give a new population a separate ID and loot asset. Keep the model family and skinning references in sync. For each kill counter, set `requiredCreature` to one enemy definition from the target population. All placements and levels sharing its nonempty `populationId` count. Set `alternativeKillPopulations` for additional populations sharing the counter. Use separate objectives when each population needs its own quota. The Highlands build checks that every selection exists in the scene and that no population appears twice on the same counter.

Use the population name in the summary. Give directions in the offer text. For a required visit, add a separate discovery objective. Use a distinct population with its own name for a hunt unique to one area. Check quest credit, map markers, hover text and eligible party members together.

Inventory objectives still count the actual item. A creature reference limits map and hover guidance, and the loot table controls where it drops. Legacy destructive starter generators rebuild older content, so author Highlands changes on the current assets and run `MMORegionalCreatureTests`.

## Validation

The pre-change comparison matched all 726 placements. All 114 distinct enemy drop items, including 67 equipment items, remain available. No previously eligible equipment roll lost a source or had its chance reduced. Another 733 spawn and item combinations are eligible across 27 items. The only source removals were the five local trophies and quest items described above. All 96 targeted Unity EditMode tests, 20 server tests and 10 creature planner tests passed.

Both shipped packages passed direct checks of all 726 serialized spawn-to-definition references, the 52 combat profiles, 30 population tables, every item reference, quantity, chance and quest gate. The 44 quests and six starting profiles were also checked in both builds. Client and server matched across 1,579 methods in 50 classes. The Windows startup check used batch mode without signing in.

Protocol 48 is deployed to the Highlands realm. After the switch, all 732 navigation agents were on the navigation mesh. The realm reported 50 world objects and 15 patrols. Login enforcement and database integrity checks passed. Authenticated play still needs a human session.

For a quick playtest, track Scraps for the Stores at Oathfire. Check that the map stays local and both levels of Briar Wolf show the pelt while it is needed. At Redwater, compare Between the Packs with The Long Patrol. The five wolves at the start of the trail should disappear from the latter quest's markers while the camp remains visible.
