# Redwater playtest guide

At level 6 take **The Road to Redwater** from Warchief Korga in Oathfire and speak to **Factor Sorra** in the Trading Hall for 112 base XP. At level 6, Mava offers **Copper in the Canvas** (405 XP) and Kanruk offers **Loose Reins** (382 XP) even if you skipped the introduction. The three quests pay 899 XP before kills. They retain quest level 7 for difficulty and reward scaling.

Visit **Lodgekeeper Mava** in the Wayfarers Lodge for hunting and scouting, **Watch Captain Kanruk** for road security and **Sorra** for freight and evidence. **Dren Packstrap** sells general goods, including food, water and a bag. **Throk Ironhand** trains warriors, **Izra Cinderlight** trains mages and **Naru Reedwalker** trains shamans.

Cross the Trading Hall courtyard and go through the arch opposite the entrance. Right-click **Vessa, Banker** behind the registry desk to open your [bank](Oathfire-bank.md). The [mailbox](Oathfire-mail.md) is outside the rear arch, beside the short stone steps. Both towns use the same character bank and inbox.

## Unlocks and pacing

The other 22 quests require level 7. After the two opening hunts, return to Sorra for A Crooked Mile at level 7. Each later row requires all the main quests from its prerequisite rows. The later trips use quest levels 8 and 9 for difficulty and XP scaling. Side trips are optional throughout.

| Trip | Opens after | Main quests | Side trip |
|---|---|---|---|
| A · East pass | First two at 6, rest at 7 | Copper in the Canvas, Loose Reins, A Crooked Mile | A Tanner’s Bet |
| B · Reedmere and Supply Trail | Level 7 | Bootprints in the Reeds, Between the Packs, A Driver’s Last Delivery | Flash of Gold |
| C · Flats and wash | A and B | Rooted in the Ruts, Iron in the Dust, The Other Road | The Long Patrol |
| D · Cinderhook toll cut | C | An Unlawful Toll, Paid Twice, Leave the Cargo | The Cook’s Share |
| E · Spear line | D | Eyes on the Road, Blind the Lookouts | High Ground |
| F · Furnace | D | Glass in the Ash, Douse the Signal | A Better Lens |
| G · Cinderhook lodge | E and F | The Men Behind the Toll, The Next Three Wagons | — |

The 18 main quests award 10,441 base XP. The six side trips add 4,050. Level 7 to 10 takes 16,400 XP, so kills matter. Record level and XP at each return to town, especially before the Furnace and after the last two turn-ins. Compare a solo route with a party where kill XP is split. Each kill objective requires at least five kills. An Unlawful Toll requires five Outrunners and five Mystics. The Men Behind the Toll requires five Mystics and five Roadmen. High Ground accepts five kills in any combination of Flint Wolves, Reed Orjins and Sunscale Orjins. The ridge lookout remains a separate discovery.

**Hunting locations.** All 22 Sunscale Orjins count for Flash of Gold and A Better Lens. All six Cinderhook Roadmen count for The Men Behind the Toll. The map and hover text follow the same [population rules](Regional-creatures.md#quest-authoring) as kill credit. Surveying both banks and comparing the two molds still require visiting those sites.

### Route projections

The 44 quests award 23,792 base XP, down from 26,435. Each reward was multiplied by 0.9 and rounded to the nearest integer with ties to even. Existing level penalties apply at hand-in. The 19 Oathfire quests pay 9,189 XP. Copper and items are unchanged.

Running [HighlandsRoutes.py](../Tools/HighlandsRoutes.py) with the [original assumptions](Progression-validation.md#xp-economy-and-routes) gives these per-player estimates. Oathfire uses 1,000 samples per party size. Redwater starts at exactly level 7 and includes the introduction.

| Players | Median Oathfire XP | Below level 7 | Redwater main, 50 kills | Main plus 17 extra kills | All quests, 87 kills |
|---:|---:|---:|---:|---:|---:|
| 1 | 12,308 | 0% | 14,875 XP | 16,330 XP | 21,963 XP |
| 2 | 11,208 | 48.9% | 12,933 XP | 13,740 XP | 18,704 XP |
| 5 | 10,414 | 100% | 11,755 XP | 12,163 XP | 16,685 XP |

The median five-player group arrives 786 XP per member short of level 7. When carrying actual sampled XP into Redwater at level 6 or higher, 999 of 1,000 five-player groups reached 7 by turning in the introduction and both hunts on the shortest route. One needed two extra kills. No solo or duo samples needed extra kills. A level 6 arrival may need a second trip for A Crooked Mile.

For a five-player group exactly 786 XP short, ten level 7 kills at 22 XP each plus both hunts give each player 1,007 XP and 175 copper. Adding the introduction brings that to 1,119 XP and 200 copper. These are estimates for eligible party members. With the sampled starting XP and all six side quests, the median five-player group finishes 493 XP short of 10 on this fixed route. Extra encounters, drops and route choices will change the result. Measure that travel separately in connected play. These projections assume shared eligible kills and available spawns. They exclude waiting time. See the [Cinderhook trip estimates](Cinderhook/README.md#trip-estimates-and-limits) for gear, time and coin comparisons.

## Reward choices

Armor values below are in cloth, leather and mail order. Each body armor quest offers all three. The Long Patrol instead offers a choice of four cloaks. A Driver’s Last Delivery guarantees a Brown Leather Satchel.

| Quest | Reward | Armor | What changes |
|---|---|---|---|
| Loose Reins | Reinbinder’s gloves | 11 / 29 / 57 | Familiar Razorcrag visuals, armor only |
| Between the Packs | Packrunner’s boots | 12 / 32 / 63 | Familiar Trailbreaker visuals, armor only |
| The Other Road | Wayfinder’s legs | 16 / 41 / 80 | Heatherwind, Reedbank and Bogiron visuals, armor only |
| Paid Twice | Tollkeeper’s chest | 20 / 52 / 100 | First attribute bonuses |
| Blind the Lookouts | Signalbreaker’s gloves | 14 / 35 / 68 | Two different attributes |
| High Ground | Ridgeline gloves | 14 / 35 / 68 | Same armor and two points allocated differently |
| Douse the Signal | Kilnforged legs | 19 / 49 / 95 | Stamina with intellect or strength |
| The Next Three Wagons | Caravan Guard’s chest | 22 / 56 / 108 | Final four-point reward |

## Multiplayer checks

Use a matching protocol 57 dedicated realm and client for this revision. In Unity, **Tools → RPG Clone → Dedicated → Validate World Quests** checks quest references in the open Highlands scene.

- On a fresh attempt, revisit a mill, a vent and a battle plan after relogging. Each should stay checked off. Two characters can copy the same order independently. Old attempts with partial numeric progress retain their counters for that attempt.
- Check the approach to the last two battle plans and the command cache on foot. Ground-level sightlines exist, but the navigation mesh has a gap on the approach from Redwater.
- Wait for a repaired fence post or salvage bucket to respawn. A fresh interaction counts again. Reusing a marked freight crate does not count.
- Kill a Flint Wolf off the Supply Trail, then one on the trail. Both advance Between the Packs. Briar and Crag Wolves give no credit. Check that one Sunscale kill advances both active hunts and leaves both discovery counters unchanged.
- At level 5 check that no Redwater quests are available. At 6 check Korga, Mava and Kanruk separately. At 7 verify the rest of A and B appear even without the introduction.
- Cut a flag with two nearby party members at different progress counts. Check each character’s missing sites and repeat with one character out of range. Check the inner beacon with both players carrying flasks.
- Check that a full inventory blocks a gear turn-in without losing progress. Make space, retry and verify the selected item, its appearance and XP after reconnecting.
