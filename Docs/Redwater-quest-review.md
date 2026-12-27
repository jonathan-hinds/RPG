# Redwater • The missing wagons

**Historical proposal for levels 7–10.** See [current rewards and route projections](Progression-validation.md) for the implemented version.

I’d offer **24 quests across seven trips**. Eighteen tell the story. Six let players explore farther, catch up on XP, or earn something useful. A solo player who fights through the camps should reach 10 around the last turn-in. A player who slips past guards should have interesting work left to do.

## 1. Fix quest credit first

The game already knows **which object** a player used. The quest log loses that detail. All 22 Oathfire interaction points have individual IDs and a 30-second respawn. Repairing one mill four times increments the same counter. Picking up five copies of one battle plan fills an ordinary item stack. Both can currently look complete.

**Keep respawning separate from personal credit.** Respawn answers “can anyone interact with this now?” The quest answers “does this character still need this particular thing?” Changing a timer cannot answer the second question.

### Three rules an author can choose

| Rule | What counts | Example | What a repeat does |
|---|---|---|---|
| Any N | Successful interactions or units of an interchangeable item | Repair any 5 damaged fence posts | A new repair after genuine damage or respawn counts. Replaying the same transaction never does. |
| N different | First N distinct members of an allowed pool, in any order | Mark any 3 of 6 freight crates | The same crate can’t count twice. Any three finish the job. |
| All named | One credit for each required logical target | Repair the four mills or take all five field orders | The same mill or order stays checked off after respawn, logout and restart. |

Use the rule as a setting on an objective. Avoid separate quest types for “repair a mill”, “repair a fence” and “mark a crate”. Keep **action**, **which targets qualify**, **how many**, **who gets credit**, and **whether the object disappears** independently configurable.

### Apply the rules to Oathfire

| Quest | Recommended behavior |
|---|---|
| **A Turn of the Blades** | All four mills, any order. Checklist labels proposed from their positions — Rune Road, Raider Road, Wolf Run and East Meadow. Verify names in-world. Using the first repair line four times still shows 1/4. |
| **Hammer the Line** | Any five valid repairs, including a newly damaged post at an old location. Keep the current five posts. A repaired post must first become damaged again. |
| **Plans Behind the Tusks** | One order from each of the five camps. Give the orders short labels such as Scouts, Supply, Patrol, Reserves and Command. Show a single dossier with five checked pages. Do not fill five bag slots. |
| **Cool the Vents** | All three vents. Each vent is a separate hazard. |
| **Stones That Remember** | Recommend any four interchangeable shards. If the story becomes pieces of a particular inscription, identify the four pieces explicitly. |
| **Orders in the Ash** | One specific command cache. Keep this a single pickup. |
| **Ordinary pelts, meat and tusks** | Continue counting what is in the bags. Losing or spending an item lowers progress when the quest requires delivery. |

Only the mill, fences and plans reflect the requested distinctions. The other classifications are recommendations for review.

### What should change in the quest system

**Before Redwater**

1. **Keep target identity through completion.** Validate the actual instance when the cast starts and again when it finishes. Map the instance to a durable target key such as `mill.wolf_run`. Two clickable parts of one mill share that key. Store a set of completed keys per character, active quest and objective ID. Derive the count from the set. Never trust a client-supplied count.
2. **Separate evidence from inventory.** Make the plans a personal dossier recorded in quest progress. A player can inspect a copy even if someone else just did. If a physical item is required, grant it and its source credit together, check bag space first and provide a way to recover a lost item without extra credit. Keep ordinary deliveries inventory-backed.
3. **Update the tracker and map together.** Pin only unfinished named sites. Show “Wolf Run mill repaired · 2/4” with an expandable list. For a pool show “Crates marked · 2/3” and keep the four unused crates eligible until completion. For repeatable resources show an area and a count. No sparkle, cast or shared cooldown for an already-credited personal target.
4. **Scope kills to the job.** Allow a creature family or list of eligible definitions plus a spawn group or area. Match the assigned spawn group, so dragging a wolf across a boundary does not change credit. The same filter should drive map pins and progress. An Oathfire wolf or a wolf at Dry Falls must not count for the Supply Trail.
5. **Set group rules deliberately.** Share eligible nearby kills and coordinated sabotage with nearby party members on the same objective. Check each member’s eligibility and missing keys independently. Keep personal documents, deliveries, discoveries and conversations personal. A shared kill does not create a free item for each player.

**Add two actions for variety**

- **Inspect or operate an object directly.** Read a ledger, open a cage or take a rubbing without inventing a disposable quest item. Keep tool use for jobs where the tool matters.
- **Discover a location.** Award once when the server confirms a living character entered the intended area. Use a small volume with height limits so walking on the roof cannot credit the room below. Show a search circle, then remove it.

Use existing prerequisites for multi-trip stories. Multiple objectives in one quest can already express “do both”. Require an order only where it matters, such as obtaining a seal before opening a strongbox. Defer escort AI, timed defenses and repeatable contracts until the basic credit rules work reliably.

### Save safety and acceptance tests

The realm should save the credited keys with the normal character checkpoint and send the owner the same state on reconnect. Keep shared depletion in world state. Preserve completed quests and already-ready turn-ins. Older partial counters cannot identify visited sites. Offer those active characters a one-time finish under their original rules, then use the new rules on new accepts. Do not guess which sites they visited.

| Check | Expected result |
|---|---|
| Reuse a mill after 30 seconds, then reconnect | Same one mill checked. Three remain on the map. |
| Take the same order five times, or use a second clickable copy | One page. Collecting the other four in any order finishes the dossier. |
| Open a personal order alongside a stranger | Each eligible player can read it immediately and earn one credit. |
| Repair the same post after fresh damage | Another repair counts. Duplicate completion messages from the first repair do not. |
| Interrupt a cast, move out of range or fail a physical pickup with full bags | No credit or lost shared object. Retry succeeds once. |
| Group a player at 2/3 with one at 0/3 | Each receives only eligible missing targets. A distant group member receives nothing. |
| Restart the realm, reorder objectives, or move a prop without changing its key | The right boxes remain checked. A fresh attempt starts empty if abandonment is added. |

**Implementation notes.** The five current actions are quest-item collection, ordinary collection, creature kills, tool use and speaking. In `MMORealmCommandRouter` and `MMOQuestWorldInteractable.TryRealmInteraction`, the server resolves an instance and checks range and readiness. It then passes the object category into `MMOQuestLog`. Tool use increments a number. Collection refresh reads inventory. `MMOQuestRuntimeState` and character saves store progress by list position. The map provider matches the category. These are the places to extend together, including persistence, session copies, owner updates and the dedicated build validation for duplicate or missing targets.

## 2. Give the town a reason to send you back out

**A caravan has gone missing.** The trading hall blames Embercrests. The player finds a turned road sign, then a toll receipt for a road Redwater has never taxed. Cinderhook has been diverting wagons and selling their departure times. The player follows the signal chain, then returns to the lodge to recover the list of future targets.

The useful precedent in [Joana’s Classic Durotar route](https://www.joanasworld.com/horde-1-12-durotar.php) is how Razor Hill bundles work around Tiragarde Keep. Fighting through the grounds leads to evidence deeper inside. Redwater uses that rhythm with a first trip to the toll cut and a later push into the lodge.

**Proposed quest sources.** Use the Trading Hall for freight and ledgers, the Wayfarers Lodge for travelers and hunting, and the town watch for security. These are planning roles only. Start and finish every bundle in Redwater. Hand out its quests together so players can choose the order in the field. Optional jobs never unlock the next trip.

**Reading the plan.** Distances are one-way navigation paths from the crossroads to existing spawns, rounded to meters. The enemies and areas exist. All proposed quest interactions, labels, story props and rewards still need authoring or validation. No new enemies are required.

![Current encounter map](Redwater-encounters.png)

### A · The east pass

**Level 7 · 206–482 m** — Start at level 7. Offer this and trip B on arrival. The jobs overlap in the foothills and pass. Bring the first evidence back to town.

| Quest | Source | Objective | XP |
|---|---|---|---:|
| **Copper in the Canvas** | Lodge | Kill 4 Embercrests in the foothills or pass. Their scales match the ones on the torn wagon cover. | 450 |
| **Loose Reins** | Watch | Kill 3 pass Orjins along the east road. The nine local Orjins qualify, regardless of level. | 425 |
| **A Crooked Mile** | Hall | Use the surveyor’s chalk on both the fork sign and the pass marker. One was turned toward the flats. | 500 |
| Optional · **A Tanner’s Bet** | Lodge | Deliver 3 ordinary Embercrest scales. Old scales count. Take this alongside the hunt and finish later if drops are unlucky. | 450 |

### B · Reedmere and the near Supply Trail

**Level 7 · 115–374 m** — Pair the shoreline search with a short trip up the trail. A toll receipt in the satchel sends the player west. After A and B, offer a choice of a small bag or travel supplies.

| Quest | Source | Objective | XP |
|---|---|---|---:|
| **Bootprints in the Reeds** | Lodge | Discover both the water crossing and the dry bank beyond it. The tracks belong to a fleeing driver. | 400 |
| **Between the Packs** | Watch | Kill 4 Supply Trail wolves. Any of the 21 trail wolves count. Five level 7 wolves are near the southern end. | 475 |
| **A Driver’s Last Delivery** | Hall | Retrieve the driver’s satchel from the marked trail wreck. The receipt inside carries a counterfeit Redwater seal. | 550 |
| Optional · **Flash of Gold** | Lodge | Kill 2 Sunscale Orjins on the Reedmere side of the range and survey both nesting banks. Four level 7 animals live here. | 750 |

### C · Tusk flats and Dry wash

**Level 8 · 222–537 m** — Open after both arrival bundles. Follow the broken axle trail through the flats and back along the wash. The recovered pins have Cinderhook’s mark.

| Quest | Source | Objective | XP |
|---|---|---|---:|
| **Rooted in the Ruts** | Lodge | Kill 5 boars across Tusk flats and Dry wash. All 19 qualify. The nearer flats offer an easier start. | 500 |
| **Iron in the Dust** | Hall | Recover any 4 loose axle pins from the wash. These are ordinary interchangeable salvage, so fresh pickups count. | 500 |
| **The Other Road** | Watch | Take rubbings at the split boulder, the wash bend and the western exit. These three specific marks reveal the toll route. | 525 |
| Optional · **The Long Patrol** | Watch | Separate northern detour from town. Kill 4 wolves on the middle or upper Supply Trail, then find the abandoned patrol camp. Skip the near pack this time. | 800 |

### D · Cinderhook Hollow • the toll cut

**Level 8 · 584–629 m** — Open after C. Approach from the east. Keep the marked cargo and papers in the toll cut and seized freight yard. Leave the counting house and lodge for the return trip.

| Quest | Source | Objective | XP |
|---|---|---|---:|
| **An Unlawful Toll** | Watch | Defeat 3 Outrunners and 1 Mystic in Cinderhook. The entrance and freight yard have exactly that group. Other camp members of those roles count too. | 550 |
| **Paid Twice** | Hall | Copy both the toll receipt roll and the freight manifest. The same document twice proves nothing. The cargo is being signaled north. | 575 |
| **Leave the Cargo** | Hall | Mark any 3 different crates out of 6 in the seized freight yard. Leave the boxes for the recovery team. | 600 |
| Optional · **The Cook’s Share** | Lodge | Optional push to the cook tents. Recover the missing caravan ration book. Take the one marked book. | 700 |

### E · Western probes and Spear line

**Level 9 · 547–706 m** — After D, offer E and F together. Players can choose the order or combine both into a longer northwestern excursion. A signal flag proves who has been watching the routes.

| Quest | Source | Objective | XP |
|---|---|---|---:|
| **Eyes on the Road** | Watch | Defeat 3 Bristleback Invaders across Western probes and Spear line. Only two stand at the probes, so the job takes the player farther up the ridge. | 550 |
| **Blind the Lookouts** | Watch | Cut the flags at both named signal posts on the Spear line. Nearby eligible party members can help. Each post counts once per character. | 575 |
| Optional · **High Ground** | Lodge | Detour onto Dry Falls ridge. Discover the ridge lookout and defeat 3 local wolves or Orjins, including Sunscales. The clear sightline explains the signals. | 850 |

### F · Furnace and inner chamber

**Level 9 · 655–743 m** — Open alongside E. Follow ash from the signal lamps into the canyon. The lamp lenses carry the same maker’s mark as the forged seal.

| Quest | Source | Objective | XP |
|---|---|---|---:|
| **Glass in the Ash** | Hall | Defeat 4 Ash Canyon creatures in the Furnace or chamber. Six qualify. At least one fight is against a level 10. | 550 |
| **Douse the Signal** | Watch | Use a cooling flask on the one beacon inside the chamber. The outer lamps cannot complete this job. A party can put it out together. | 625 |
| Optional · **A Better Lens** | Hall | Defeat 2 level 9 Sunscale Orjins in the Furnace scrub. Compare the two specific lens molds at the outer furnace and quarry path. Seven of these Sunscales live in the scrub. | 950 |

### G · Cinderhook Hollow • the lodge

**Level 9 · 624–682 m** — After E and F, go back for the people who sold the route. Put the final turn-in at the Trading Hall. Offer a class-appropriate weapon or armor choice at the level 10 milestone.

| Quest | Source | Objective | XP |
|---|---|---|---:|
| **The Men Behind the Toll** | Watch | Defeat 2 Mystics and 1 Roadman in Cinderhook. Six Mystics and four Roadmen qualify. The lodge itself has enough, so no named boss or respawn wait is required. | 600 |
| **The Next Three Wagons** | Hall | Copy the departure list at the counting house and recover the counterseal from the lodge strongbox. Require both named pieces in either order. Hand them in together to reroute the next caravan. | 750 |

**Unlocks.** Set the minimum for the arrival quests to 7. Use the listed levels as quest difficulty and the story prerequisites for later bundles. Avoid a hard level 8 or 9 gate while tuning. A group just short of a level should still see what comes next. Surface the side jobs at their respective sources, including a reminder about unfinished work before the two longest trips. Keep them available after the finale.

**Where to watch for congestion.** The first four Cinderhook guards cover the entire entrance objective with no spare. Give the other camp Outrunners and Mystics credit as well. The lodge has three Roadmen close together. Test pulling one in typical level 9 gear before making the strongbox mandatory. Do not require a specific rare kill, every guard, a perfect drop roll or waiting around for respawns. The two field document locations and the strongbox need personal access.

## 3. How many quests does it take?

From the start of level 1 to level 7 takes **11,200 XP**. The 19 Oathfire turn-ins list **9,610 base XP**. Those numbers cannot tell us exactly how much came from combat because reward scaling, optional kills and XP carried into level 7 vary. From a fresh level 7 to level 10 takes **16,400 XP**, about **46% more** across half as many levels.

The first-pass solo budget assumes 30 required kills and 17 more from clearing paths and defending yourself. It puts the level 10 milestone on the last return to town. Treat these numbers as playtest targets.

| Stage | Main quests | Required + incidental kills | Turn-ins | Combat | Total | Needed |
|---|---:|---:|---:|---:|---:|---:|
| 7 → 8 · A + B | 6 | 11 + 3 | 2,800 | 1,750 | 4,550 | 4,500 |
| 8 → 9 · C + D | 6 | 9 + 6 | 3,250 | 2,180 | 5,430 | 5,400 |
| 9 → 10 · E + F + G | 6 | 10 + 8 | 3,650 | 2,883 | 6,533 | 6,500 |
| **Total** | **18** | **30 + 17** | **9,700** | **6,813** | **16,513** | **16,400** |

### What changes the outcome

| Route per character | Quests | Kills witnessed | Projected XP | Result |
|---|---:|---:|---:|---|
| Solo, avoids every extra pull | 18 | 30 | 14,093 | 2,307 short |
| Same player adds Flash of Gold and The Long Patrol | 20 | 36 | 16,414 | Just reaches 10 |
| Solo, typical fights | 18 | 47 | 16,513 | Reaches 10 on G |
| Two players, typical fights, main only | 18 | 47 | 13,518 | 2,882 short each |
| Same pair adds the B, C and E side jobs | 21 | 56 | 16,575 | Reaches 10 on G |
| Five players, typical fights, every job | 24 | 58 | 16,576 | Reaches 10 on G |
| Solo, typical fights, every job | 24 | 58 | 22,236 | Reaches 10 early, during E |

**The main tradeoff.** Completionists will outlevel the last trips if they do every optional quest. That is a deliberate allowance for different routes and party sizes. Keep worthwhile equipment and the story payoff on G. If most solo players hit 10 before the Furnace, shift some optional XP into gear, trade goods or reputation if available. Recheck grouped play before lowering rewards. A single missed fight can erase the modeled cushion.

### Assumptions and playtest

The calculation follows the current character progression assets, `MMOExperienceScaling` and `MMOPartyExperienceRewardService`. It assumes zero XP into level 7, trips A through G, kills before town turn-ins, all players eligible, one set of enemies per party and no outside XP. Base kill XP at levels 7–10 is 125, 145, 160 and 175. Level differences adjust each kill. A duo receives about 55% per player, a five-player group about 28%. Each character gets their own scaled turn-in rewards. Actual credit and party eligibility need a dedicated-server playtest.

The normal kill mix by stage is 14 level 7 enemies, then 1 level 7 / 12 level 8 / 2 level 9, then 3 level 8 / 10 level 9 / 5 level 10. Optional hunts add 2 level 7, 4 level 8, 3 level 9 and 2 level 9 kills on B, C, E and F respectively. The other side jobs reuse the trip. Model totals past level 10 hold the character at 10 for reward calculations. No level cap is proposed.

1. Run a fresh 7 in ordinary Oathfire gear, then a cautious solo route and a duo with separate accounts. Check XP on each return, deaths, time spent traveling and any respawn waits.
2. Aim for level 8 after B, 9 after D and 10 around G on the ordinary route. If over a quarter of testers need unmarked grinding, add an accessible optional lead or increase a late turn-in. If progress is too fast, first check how many extra guards each trip forces players to fight.
3. Repeat with two parties at the mills, document sites and lodge. Check personal credit, interrupted casts, disconnects and the tracker from both clients. Keep Oathfire’s XP and the global level curve unchanged for this pass.

[Existing encounter notes](Redwater.md) · [Full-size map](Redwater-encounters.png)
