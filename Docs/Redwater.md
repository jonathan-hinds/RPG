# Redwater encounter plan

Players arrive around level 7 after Oathfire’s 19 quests. Redwater should carry them to 10. The scene contains the enemies and routes below. See the [Redwater playtest guide](Redwater-implementation.md) for the implemented quest chain and gear rewards.

![Terrain, roads, enemy levels and Embercrest placements](Redwater-encounters.png)

## What to borrow from Durotar

[Joana’s Classic route](https://www.joanasworld.com/horde-1-12-durotar.php) leaves the Valley of Trials around level 5, picks up work in Sen’jin and Razor Hill, and groups objectives by trip. Tiragarde Keep gives players reasons to fight outside before pushing inside to reach the lieutenant. The same faction can span several levels. Durotar’s [Razormane Quilboar](https://classicdb.ch/?npc=3111) are 6–7 and its [Battleguards](https://classicdb.ch/?npc=3114) are 9–10.

Here, the first Redwater hunts start at 7. A player following the road can see the new wildlife before taking a fight. Short hunts lead into longer trips, and the hardest targets sit behind easier ones. A level 10 target shows orange to a level 7 player under the existing difficulty rules.

## Planning trips from the crossroads

Distances are one-way Unity navigation paths from X 1060, Z 1120 to spawn positions. They exclude combat and detours. The suggested order leaves room for players to choose between north and west.

| Suggested player level | Destination | Enemies | One way | Future objective ideas |
|---|---|---|---|---|
| 7 | East pass and foothills | 7 | 140–482 m | Introduce Embercrests on the way in. Send players back for scales or a short hunt. |
| 7 | Reedmere approach | 7–8 | 115–189 m to Embercrests | Pair a shoreline survey with the first hunt. |
| 7–8 | Redwater range and Supply Trail | 7–9 | 217–649 m | Hunt wolves on the near trail, then follow the supply route north. |
| 7–8 | Tusk flats and Dry wash | 7–8 | 222–537 m | Start with boars, then scout the west road. |
| 8–9 | Cinderhook Hollow | 8–10 | 584–682 m | Pair the toll cut and freight. Save the ledger and lodge for a second trip. |
| 9 | Western probes and Spear line | 9–10 | 547–706 m | Track the scouts to the Bristleback line. |
| 9 | Furnace and chamber | 9–10 | 655–743 m | Work through the canyon guards before entering the chamber. |

**Spiralhorn grazing areas**

Both varieties roam and retaliate when attacked. Their meat works in Spiralhorn Jerky and Sage-Roasted Spiralhorn. Each can be skinned. They are optional hunts and do not count toward other wildlife objectives.

| Area | Spiralhorn | Rustmane Spiralhorn | Route from town |
|---|---|---|---|
| East pass and southern plains | 6 at level 7 | — | 163–312 m |
| Redwater range | 2 at level 7 | 1 at level 7 and 2 at level 8 | 183–403 m |
| Supply Trail | 2 at level 8 | — | 291–315 m |
| Tusk flats and Dry wash | 4 at level 8 | 3 at level 8 | 281–470 m |
| Furnace scrub and Dry Falls ridge | — | 4 at level 9 | 426–674 m |

The four Embercrest groups each have five enemies. The east pass and foothills are level 7. Reedmere has three level 7 and two level 8. The Tusk approach has two level 7 and three level 8. All 20 start more than 28 m from mapped road centerlines. Their base aggro plus roam radius is 19.5 m.

For future kill objectives, use the enemy definition in the encounter report. Some scene object names retain their original level. A quest tied to a shared definition can count kills elsewhere. Use a local interaction or another location requirement when the trip itself matters.

## Difficulty and XP

Cinderhook retains eight Outrunners, six Mystics and four Roadmen. The camp keeps its weapons, loot and layout. The equipped weapon and attack power drive physical swings. The figures below come from the loaded identities before combat modifiers.

| Enemy | Level | Health | Attack power | Armor |
|---|---|---|---|---|
| Outrunner | 4 → 8 | 130 → 235 | 40 → 76 | 34 → 64 |
| Mystic | 5 → 9 | 158 → 265 | 47 → 88 | 38 → 68 |
| Roadman | 6 → 10 | 186 → 320 | 54 → 104 | 42 → 80 |

All four progression assets use the same 16,400 XP total from 7 to 10. Oathfire’s 19 quests list 9,610 base turn-in XP. As a first playtest budget for Redwater, allow about 40% of each level for combat. Count incidental kills and repeat trips toward that share.

| Step | Required XP | Same-level XP per kill | Kills at full credit for about 40% | Remaining turn-in XP |
|---|---:|---:|---:|---:|
| 7 → 8 | 4,500 | 125 | 14 | 2,750 |
| 8 → 9 | 5,400 | 145 | 15 | 3,225 |
| 9 → 10 | 6,500 | 160 | 16 | 3,940 |

That leaves 9,915 XP for turn-ins, or about 496 each across 20 quests. Level 10 enemies award 175 base XP. Level differences, party sharing, starting XP and optional kills change actual totals. The global XP curve is unchanged.

## Verification and playtest

With the world open in Edit Mode, run **Tools → Classic Study → Redwater → Validate encounters**. The check validates profiles and paths and writes `Library/ClassicStudy/RedwaterEncounters.tsv`. The scene contains 67 level 7, 83 level 8, 81 level 9 and 10 level 10 enemies. The encounter image predates the Spiralhorns. It stops at the near edges of Dry Falls ridge and Orchard steppe.

Before fixing rewards, test a fresh level 7 character in typical Oathfire gear, then a level 9 return to the lodge. Measure kills per trip, time spent recovering, and how often a pull brings a second enemy. Repeat with a party to check shared XP and respawn availability. The lodge is the tightest cluster. If players cannot pull its guards separately, adjust local spacing or aggro before weakening the entire region.
