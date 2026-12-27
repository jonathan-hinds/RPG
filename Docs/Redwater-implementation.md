# Redwater playtest guide

At level 7 take **The Road to Redwater** from Warchief Korga in Oathfire and speak to **Factor Sorra** in the Trading Hall for 125 base XP. A character who comes straight to town can pick up the first two bundles without the introduction.

Visit **Lodgekeeper Mava** in the Wayfarers Lodge for hunting and scouting, **Watch Captain Kanruk** for road security and **Sorra** for freight and evidence. **Dren Packstrap** sells general goods, including food, water and a bag. **Throk Ironhand** trains warriors, **Izra Cinderlight** trains mages and **Naru Reedwalker** trains shamans.

Cross the Trading Hall courtyard and go through the arch opposite the entrance. Right-click **Vessa, Banker** behind the registry desk to open your [bank](Oathfire-bank.md). The [mailbox](Oathfire-mail.md) is outside the rear arch, beside the short stone steps. Both towns use the same character bank and inbox.

## Unlocks and pacing

Each row opens when all the main quests in its prerequisite rows have been turned in. The character must be at least level 7. The later trips use quest levels 8 and 9 for difficulty and XP scaling. Side trips are optional throughout.

| Trip | Opens after | Main quests | Side trip |
|---|---|---|---|
| A · East pass | Arrival | Copper in the Canvas, Loose Reins, A Crooked Mile | A Tanner’s Bet |
| B · Reedmere and Supply Trail | Arrival | Bootprints in the Reeds, Between the Packs, A Driver’s Last Delivery | Flash of Gold |
| C · Flats and wash | A and B | Rooted in the Ruts, Iron in the Dust, The Other Road | The Long Patrol |
| D · Cinderhook toll cut | C | An Unlawful Toll, Paid Twice, Leave the Cargo | The Cook’s Share |
| E · Spear line | D | Eyes on the Road, Blind the Lookouts | High Ground |
| F · Furnace | D | Glass in the Ash, Douse the Signal | A Better Lens |
| G · Cinderhook lodge | E and F | The Men Behind the Toll, The Next Three Wagons | — |

The 18 main quests award 11,600 base XP. The six side trips add 4,500. Level 7 to 10 takes 16,400 XP, so kills matter. Record level and XP at each return to town, especially before the Furnace and after the last two turn-ins. Compare a solo route with a party where kill XP is split. Compare the [current route projections](Progression-validation.md) for solo, duo and five players.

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

Use a matching protocol 46 dedicated realm and client for this revision. In Unity, **Tools → RPG Clone → Dedicated → Validate World Quests** checks quest references in the open Highlands scene.

- On a fresh attempt, revisit a mill, a vent and a battle plan after relogging. Each should stay checked off. Two characters can copy the same order independently. Old attempts with partial numeric progress retain their counters for that attempt.
- Check the approach to the last two battle plans and the command cache on foot. Ground-level sightlines exist, but the navigation mesh has a gap on the approach from Redwater.
- Wait for a repaired fence post or salvage bucket to respawn. A fresh interaction counts again. Reusing a marked freight crate does not count.
- Kill a wolf off the Supply Trail, then a Supply Trail wolf. Only the second advances Between the Packs.
- Cut a flag with two nearby party members at different progress counts. Check each character’s missing sites and repeat with one character out of range. Check the inner beacon with both players carrying flasks.
- Check that a full inventory blocks a gear turn-in without losing progress. Make space, retry and verify the selected item, its appearance and XP after reconnecting.
