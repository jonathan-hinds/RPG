# Sailwatch · The price of a clear road

**Razorcrag Highlands / Third settlement / Design proposal**

The [implementation notes](Sailwatch-implementation.md) and [projected travel map](Sailwatch-travel.png) cover the saved scene, final field props and measured navigation checks. The proposal below records the original design and estimates.

[Open the interactive route atlas and pace model](Sailwatch.html) · [Existing quest heat map](Razorcrag-Quest-Travel.png) · [Town before development](../Assets/Experimental_ClassicInspiredWorld/Review/19%20Sailwatch%20aerial.jpg)

**Give the player responsibility for getting a wagon through.** At Oathfire they mended a fence. At Redwater they proved who diverted the freight. In Sailwatch they find out what the stolen food bought, interrupt a single mustering order and put their name on a public tally. When the first wagon rolls north, the next problem belongs to the people on the far side of the pass.

Recommend **21 quests**, a level **9** road handoff, first combat commissions at **10**, ordinary hostiles **10–13** and an exit useful at **12–13**. Budget **120–128 minutes** for an informed solo clear with ordinary gear, before mistakes and competition. Reserve 2½ hours for a first visit and expect some runs to exceed it. The highest risk is a party finishing short of 13. Make the first northern contracts playable at 12. Keep a traveler free to leave before finishing the campaign.

All additions, routes, names and balance figures below are proposals. Evidence comes from the saved Highlands, current definitions, runtime and existing measurements. No connected Sailwatch run exists.

## Why this scale

- The reported 60 minutes in Oathfire and 90 in Redwater work out to about 3.2 and 3.6 minutes per quest. The new route averages 5.7–6.1. Most of that change comes from field expeditions and the distance between settlements. The Breach alone is a 1,703 m road west before searching either yard or coming back.
- Classic opens [Conscript of the Horde](https://classicdb.ch/?quest=840) at 10 for a level 12 errand worth 460 XP. [Plainstrider Menace](https://classicdb.ch/?quest=844) also opens at 10, pays 900 at quest level 12 and leads into a long hunting sequence. [The Forgotten Pools](https://classicdb.ch/?quest=870) lets a level 10 visitor investigate a level 13 site for 675. [Disrupt the Attacks](https://classicdb.ch/?quest=871) opens at 9, asks for 19 kills across three roles and pays 900. These are individual community database records. They support early offers, parallel investigations and field chains. They cannot establish a universal completion time or ideal quest count.
- Our 450 XP road lead, 650–950 XP field jobs and larger multi-site payments average 943 XP. The 1,400–1,450 rewards are deliberate exceptions for three ranges and a defended interior. Keep only one long hunt. Three copies of the Classic attrition example would crowd out exploration.
- [The project standard](Progression.md) centers levels 10, 11 and 12 at 40, 44 and 48 minutes, about 132 total. The [class curves](../Assets/_Project/Configs/Progression) need 7,600 + 8,800 + 10,100 = **26,500 XP** to go from fresh 10 to fresh 13. Our baseline from fresh 10 pays 29,405, of which 67% is quest XP. The earlier 44 now pay **23,792** base XP combined. This is a substantial increase per hand-in. Preserve that only if the travel and combat still warrant it. [Earlier route audit](Redwater-implementation.md) · [Classic curve comparison](Progression-research.md)
- A traveler who completed all 44 may already be near 11. Give them a harder second option at the Relief Post. A party barely at 10 can take the mill road first. Put the most dangerous positions off the public road. The route should remain legible even when a player ignores the quest log.

## Town plan

**Build a grain exchange at a pass.** Sailwatch takes grain from four windmills, measures it in public, issues bonded loads and feeds the north watch. An arriving driver can stable a team, contest a short weight, eat, repair harness and sleep while the next load is made up. A newcomer follows flour dust to the exchange, hammering to the armory and the line of departing animals to the north gate.

The [scene](../Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity) already has four house shells, an armory and forge, canopies, a well, cart, barricades, platforms and three practice dummies at this site. Keep their relationships. The core sits on a roughly 104 m bench. Target a developed envelope about **210 × 200 m** around the crossroads, with two short residential lanes and the mills beyond. Compare the [Oathfire core](../Assets/Experimental_ClassicInspiredWorld/README.md) and [Redwater wards](Redwater-environment.md). Make the silhouette and the number of occupied doors visibly larger even with all nameplates hidden.

| District and existing anchors (X, Z) | Proposed buildings, uses and people |
|---|---|
| South arrival, gap near 1930,2256 | Keep both barricade ends. Add a roofed scale, fenced team yard, trough and stable with a loft. Rell, the herd keeper, pins hoof casts beside the feed bins. General merchant Dava supplies rations, water and bags at the inbound gate. Wheelwright Bel sells field tools and general supplies beside the return lane. |
| Exchange, stalls 1936,2327 and 1989,2306 | Keep the middle open. Use the northwest two-story house at 1920,2348 as the bonded hall. Factor Varda faces the scale on its public porch. Banker Nima works inside behind a grille. Put the mailbox outside the separate exit under a blue awning. Reagent merchant Seli works under the western canopy. |
| West forge, 1916,2303 and 1924,2298 | Extend the existing armory with a quench yard, ventilated smith bay and tack shed. Marn sells mail and shields, Desh sells weapons. Warrior trainer Borr drills in the nearby open yard with a sightline to the practice targets. Watch commander Oren keeps muster records in the west gatehouse, away from the civilian hall. |
| East cloth lane, cart 1990,2332 and house 2002,2345 | Put a sail loft and cloth armor shop below living quarters. Ena sells cloth armor. Leth teaches Tailoring by the drying frames. Jessa teaches Enchanting in a quiet back room with Mage trainer Veil next door. Keep the loading face on Mill Road. |
| Southeast yards, house 1999,2277 and dummies 1980–1990,2280–84 | Retain all three targets and clear their firing lane. Put curing frames outboard, with raw hides arriving directly from the south. Vork teaches Skinning and Sava Leatherworking. Hurn sells leather armor between the racks and market. Keep waste downhill from the well. |
| Well 1979,2337 and north house 1977,2367 | Make this the inn and public kitchen. A cookfire, stacked sacks and bread oven belong on the cart side. Uma teaches Cooking. Beyond the well, Shaman trainer Ruun tends the listening stones. Herbalist Adra and alchemist Keth teach Herbalism and Alchemy in adjoining garden and stillhouse. Keep the well approach clear. |
| North exit and rear courts | Add a twin-bin granary, weigh clerk’s window, raised lookout, guard bunkroom, two terraces of four inhabited homes, a shared bake yard and a quiet burial plot outside the working lanes. Let one stair offer a view of the mills, with an at-grade path to every service. Hesk receives the outward tally at the far pass. |

**Population budget** — 21 fixed town contacts (7 merchants, 3 class trainers, 7 profession trainers, banker, 3 quest contacts), 6 guards and 16 other residents = **43 in town**, plus eight field contacts. The guards work in three pairs. One pair changes over between the armory and west gate, one walks the granary perimeter, one covers the mill turn and stable. Stagger their pauses. Give each pair a different vantage rather than marching six actors in file. They provide presence. No combat assistance is budgeted.

Six workers carry on visible trades at the scales, oven, stable, forge, sail loft and granary. Ten move on offset schedules. Two porters shuttle cart to bins, two drovers bring teams to water, a messenger visits registry and gate, a stable hand carries straw, a baker brings meals to the watch, a mender takes cloth to the loft and two residents share a well-to-courtyard walk. Give them time to unload, sit, talk and turn. Example exchange at the well — “The north team’s back early.” “Count the sacks before you call that good news.” Avoid synchronized departures or quest givers wandering off.

Use local timber, clay tile, ochre footings and a few pale flour-washed boards. Reserve blue canvas for correspondence and red stitching for public measures. Show patched sails becoming awnings, mismatched shutters, garden tools, washing, half-eaten meals and boots by occupied thresholds. Extend stone foundations into slopes. Keep a 6 m wagon lane from south to north and 3 m clear around service queues. Put poles, carried loads and conversations out of both. Goal from the scale is a 20-second run to bank, food or any armor class, with two ways back to the main road. Verify door collision, camera and floor space before fixing building outlines.

## Quest ledger

Numbers stand for stable proposed IDs `sailwatch_01` through `sailwatch_21`. Level is **minimum / displayed challenge**. A star marks an independent side reward. The Orchard chain 08–10 is also independent of the war story. G2 means Sorra’s `redwater_g2`, *The Next Three Wagons*. No changes to old prerequisites. Each required predecessor must be turned in. All required items are new quest-only items. Existing materials and trash never count. The two level 9 introductions involve observation and conversation only.

| ID | Quest | Level | After | Offer → return | What the player does and learns | XP | Copper |
|---|---|---|---|---|---|---:|---:|
| 01 | The Fourth Axle | 9/10 | G2 | Sorra → Nesk | Visit the stripped rear wagon at Ransacked Convoy. Report to the Relief Post. Its fourth axle bears the old stolen brand under fresh tar. | 450 | 25 |
| 02 | Flour Under the Wax | 9/10 | — | Nesk → Varda | Take the post’s sealed sample to the market weighhouse. Talk to Varda. Flour under an intact seal means someone repacked a load before sealing it. | 600 | 35 |
| 03* | Where the Herd Won’t Go | 10/12 | — | Rell → Rell | Kill 5 Sicklefur Wolves along Mill Road, 5 Marrow Wolves off Fossil Track and 5 Whistling Wolves on the Redoubt cut. Rell plots a grazing route through the gaps. | 1400 | 90 |
| 04 | An Empty Sacking | 10/10 | 02 | Varda → Pella | Check the split sack at Sail 1, then find the miller at Sail 2. The thread is gone. Grain still fills the sack. | 650 | 40 |
| 05* | Threadbare | 10/10 | 04 | Pella → Pella | Retrieve 3 **Waxed Cord Bundles** from Sailcloth Embercrests. The miller splices a sling to take her father down the steep side. | 800 | 50 |
| 06 | Borrowed Warmth | 10/11 | 04 | Pella → Torren | Compare the cold nest by Sail 2 and the occupied leeward hollow above the east bend. Divert the exhaust flap at Sail 3 with Pella’s hook. Report at Sail 4. | 1100 | 65 |
| 07 | A Sail at Rest | 10/11 | 06 | Torren → Varda | Take a sighting at North Watch and copy the shutter stops there. Even with the sails tied down, a glass flash marks each departure. | 850 | 50 |
| 08 | One Pair of Boots | 10/11 | 02 | Nesk → Deka | Find the boot prints on Fossil Track and the splinted driver beside the Great Kill. He followed the empty patrol’s fire pits south. | 800 | 45 |
| 09 | Wages in Marrow | 10/11 | 08 | Deka → Deka | Kill 5 Knuckle Trogs and inspect the meat trough on the upper shelf. The small hands cut the blocks and get first pick of the marrow. | 950 | 60 |
| 10 | The Downhill Team | 10/12 | 09 | Deka → Nesk | Use a wheel spike to pin two different loaded drags, one below Bone Orchard and one at the Bleached Giant. Flag the empty uphill channel for Deka’s escape. | 1150 | 70 |
| 11* | Under the Jaw | 10/12 | — | Iri → Iri | Compare the carved socket under the giant’s jaw with the untouched seam up the Old Pack Trail shoulder. Take two distinct impressions. Both beat, even through bare rock. | 900 | 50 |
| 12 | Six Steps Between Calls | 10/11 | 07 | Oren → Tekk | Trace the sightline from First Orders, then locate Tekk behind the rise short of Hidden Line. The short call tells the scouts to count axles. | 850 | 50 |
| 13 | Silencing the Runners | 10/11 | 12 | Tekk → Tekk | Defeat 5 Redoubt Bristlebacks along the outer relay. Copy the dispatch interval from the hide at Hidden Line. | 950 | 55 |
| 14 | The Other Half of the Call | 10/12 | 13 | Tekk → Oren | Find the listening blind above the Redoubt cut and compare its tally with the forward rack at Banner Hill. The long call buys a clear road west. | 1050 | 65 |
| 15 | Bread for Two Crews | 11/12 | 14 | Varda → Bera | Follow the double flour issue past Horn Sentries. Find the baker’s field oven east of Broken Barricade. The missing ration page covered a second unloading shift. | 850 | 55 |
| 16 | A Clean Break | 11/12 | 15 | Bera → Bera | Defeat 5 in any mix of Cinderhook Factors and Cinderhook Glasskeepers. Compare the toll punch and the Bristleback ration mark at the exchange table. | 1050 | 65 |
| 17 | The Buyer’s Copy | 11/13 | 16 | Bera → Oren | Make a rubbing of the pay chest lid at Final Picket and lift the buyer’s counterfoil from the sorting loft. The Vault owes passage for a grain delivery tonight. | 1250 | 80 |
| 18* | Names in the Oven | 11/12 | — | Bera → Nesk | Recover any 3 different crew tags from 6 bread tins in the two yards. Each carries a driver’s scratched message. Nesk posts survivors’ names. | 950 | 55 |
| 19 | A False All Clear | 12/13 | 17 | Oren → Tekk | Use the captured interval to set the dummy shutters at First Orders and Banner Hill. Return along the hidden road to Tekk. | 1050 | 65 |
| 20 | No Grain for the Column | 12/13 | 19 | Tekk → Oren | Defeat 5 Vault Invaders or Vault Lancers in any mix. Pull the muster pegs from Ledger Guards and the inner Vault table using Tekk’s bar. Bring the cancelled muster back. | 1450 | 90 |
| 21 | The First Honest Load | 12/13 | 20 | Varda → Hesk | Witness the weighing of the first open load, then deliver its public tally to Hesk on the near side of North Gate. One wagon is going beyond the pass. | 700 | 40 |

**Offer flow.** A first visitor gets 02 at the post even if they missed Sorra. Nesk asks them to see him again on the way to the lower trail. After the weighing, only 03 and 04 are available inside town. Leave 03 in the log while doing other work. Anyone arriving directly in town can take 03 at 10 and gets directions to the post from the gate. A player who skipped G2 can still learn that the stolen stamp was real from the sample wrapper. Never assume they possess old consumed items.

**Field contacts.** Put Nesk in a pull-off on the Relief Post road. Pella shelters under the second mill’s dead sail. Torren watches through a split door at the fourth. Deka’s boot lies in the path before his splint is visible behind the ribs. Iri is a stone listener with a string of vibrating bowls on the south side of the giant. Tekk is a former captive and road guide in a shallow blind with a view of Hidden Line. Bera bakes on a cold side of the west road, a trail of burnt loaves betraying her position. Hesk is the gate clerk. Keep them stationary and out of acquisition range even during maximum roam. Use smoke, prints and the shape of each shelter to lead the eye. Allow 11 and 18 without entering their regional chain.

**Discovery and credit.** Use existing NPC offers. Physical evidence leads to people. No new dropped-item starter system is assumed. Use distinct per-player targets for different impressions, pegs, tins and shutters, with a short vertical tolerance to prevent credit through roofs. For 18 any three of six unique tins work. For 20 both pegs must be used. Tools are issued on acceptance and recoverable on reacceptance. The order of field stops is recommended unless a separate prerequisite enforces it. A remote speaker can provide the next step immediately.

## What the earlier quests pay off

Reviewed [all 44 current definitions](../Assets/_Project/Configs/Quests) including their offer, progress, completion, level and prerequisite fields. Keep the following distinctions in dialogue.

| Existing evidence | Sailwatch response |
|---|---|
| Mahka’s Stones That Remember, Hammer the Line and Words for the Warchief establish the oath and a practical defense. Rakka’s Find the Canyon Scout, Cores in the Ash and Cool the Vents leave a pulse after the heat subsides. | 11 compares carved and unworked stone. Iri hears the same interval after the signal glass has been removed. Keep the underground source open. Do not imply the player failed to cool the vents. |
| Scraps for the Stores, Bristleback Pressure and Charms of Challenge lead through Wolves at the Palisade to Break the First Wave, The Horn That Calls and Orders in the Ash. Roka’s five copies in Plans Behind the Tusks show the vulnerable posts. | In 12–14, Vesha’s march intervals match the relay. Roka’s exposed posts are being bypassed to capture shipments. In 19–20 the player uses that knowledge to cancel the column before it forms. |
| A Turn of the Blades, Meat for the Weaponmaster, Break the Ash Line, Trophies for Doubters and Report to the Warchief tie ordinary labor to trust. The Road to Redwater sends help when supplies stop. | Use mill maintenance knowledge to choose the safe side of a sail. This time the player can explain how to prevent the next failure. Rell’s herd problem has value even to a player uninterested in the campaign. |
| Copper in the Canvas, Loose Reins, A Crooked Mile and A Tanner’s Bet separate animal damage from a deliberate diversion. Bootprints in the Reeds, Between the Packs, A Driver’s Last Delivery and Flash of Gold establish the survivor, seal and watering problem. | 04–06 explain the torn seams. 08 pays off the lone driver. Deka saw the redirected teams before taking refuge. No evidence implicates wildlife in the theft. |
| Rooted in the Ruts, Iron in the Dust, The Other Road and The Long Patrol trace grain, pulled pins, hooked brands and an abandoned watch. An Unlawful Toll, Paid Twice, Leave the Cargo and The Cook’s Share establish two sets of records and a second crew. | 01 shows a reused axle. Deka recognizes the dismantling technique in the drags. In 15–18 Bera identifies the shift unloading stolen food. Her oven kept drivers alive. Preserve the distinction between hostages and paid guards. |
| Eyes on the Road, Blind the Lookouts, High Ground, Glass in the Ash, Douse the Signal and A Better Lens expose the ridge signals and a manufactured lens. The Men Behind the Toll and The Next Three Wagons secure a forged seal and three safer routes. | The old three wagons keep their safe departures. 07 uncovers an independent receiving station. 16–17 prove the bargain. Cinderhook gets passage through the lines in return for grain and departure times. The Bristlebacks control the march. The Furnace’s optics exploited an existing disturbance. |

**Closing scene.** No timed escort. After 20, Varda breaks an empty wax mold and weighs the sacks in front of the drivers. “Sorra counted three that would get home. You’ve bought us the right to send a fourth.” A standing wagon at the gate has its load uncovered. Hesk checks the public tally and asks, “The folk down the other side pay in salt. Ever seen where they get it?” End 21 on the Highlands side. Use [Briarwind’s southern approach](../Assets/Zones/Briarwind/README.md) as a possible continuation. It is a working-name terrain study. Do not require an unbuilt crossing. The military blow and surviving drivers are resolved locally. The resonance and the destination of earlier consignments remain open.

## The five territories

Heights below are meters in Unity, rounded from the saved [Highland terrain](../Assets/Experimental_ClassicInspiredWorld/Highland.asset) at the [reference points](Razorcrag-Quest-Gaps.csv) or from saved road bends. The terrain grid is 2,049² samples at 1.5 m spacing and 400 m vertical scale. A check against the 772 scene homes gave about 4 cm median absolute difference at the nearest sample. Buildings, bridges and the cave floor need separate collision checks. [Road survey](../Assets/Experimental_ClassicInspiredWorld/Routes.csv) lengths refer to full center lines. Trips below include detours and are estimates.

**Arrival.** The north road from Redwater starts near 33 m and goes by Abandoned Watch. It crests near 103 m above the wreck, dips to 95 m at the Relief Post and climbs back onto the 104 m town bench. The 1,927 m road takes 4m26s at 7.25 m/s before stops. Face the wreck’s turned axle toward the climb. Keep a road-width escape lane on the inside of the bend. A traveler coming from The Long Patrol should see the same wreck from the upper end of the Supply Trail. Verify the connection on foot. Avoid a high-level guard at the old camp or a forced fight on the road.

### 4 · North Mills / The warm side of the sail

The four mills belong to Sailwatch. The Embercrests occupy the mill country as territorial animals. Mava already found copper scales in torn canvas. Use the existing Embercrest silhouette and claw marks, with torn fibers and sap caught in warm machinery. Their proposed behavior is inferred from arrangements of nests and the material in their mouths. No talking camp or organized raiding party is needed.

Follow the 1,410 m mill loop from Sail 1 toward the southern bend. Sail 1 at 2164,2260 (108 m) is the first sign of damage. At Sail 2, 2430,2193 (123 m), the workers have cut the cloth loose. Climb to the 132 m east bend to look down on two sheltered cradles. The exposed road offers a longer, safer approach while the hollow cuts through protective adults. Sail 3 at 2455,2506 (116 m) vents warm air across the path. Turn its flap toward the empty shelter. Sail 4 at 2227,2530 (105 m) frames the return to North Watch. Put the sighting above the treeline on a platform if the terrain masks the shutter. No trigger from the ground below. Keep a dry footway back to town.

### 5 · Bone Orchard / The downhill team

Use the **Fossil Track**, not a direct drop over the dark ridge from the mills. Its western junction is 103 m. The track falls to 60 m, rises to 71 m at the Great Kill (1973,1832), then descends past Bone Orchard (2109,1717, 69 m) to the Bleached Giant (2262,1625, 53 m). This is a working haul. Show small tool marks and stacked wedges above, two broad drag furrows below and marrow portions set aside at the exchange point. The ogres move the bones. Trogs split them with lightning and receive meat and marrow. Both protect the exchange.

Deka’s safe side overlooks the first drag. Break the caster’s line with leaning ribs, then pull the slow hauler away from the next pair. A steep shortcut reaches the trough first but leaves little room to retreat. The empty return lane on the opposite bank runs back toward Deka and makes a useful escape. The vibrating socket under the jaw pulls curious players south to Iri. The southern trail reaches toward old Oathfire country. Leave a visible warning, an unoccupied turnaround and a low-contact return. Keep level 12s away from the southern opening quests.

### 3 · The long hunt / Three pack ranges

Rell hands over three pieces of wool with different burrs in them. “If all I wanted were dead wolves, I’d set a trap behind the stable. Show me which way I can take a lamb.” Put **ten homes per range**, broken into four loose knots of 2, 3, 2 and 3. Separate knots by roughly 90–180 m along the ground, packmates by 30–45 m with offset approaches. Avoid continuous combat on the walking line.

- Sicklefur Wolves follow broken fences from the east paddock to the Mill Road turn, then North Watch. Leave the mill doorways clear.
- Marrow Wolves shadow the Relief Post’s southern wash, the Fossil Track descent, the steppe and the approach to the Great Kill. Leave the ogres’ feeding floor empty of wolves.
- Whistling Wolves range from the western tree line above the convoy to the wind gap west of First Orders, the shoulder of Hidden Line and the ascent toward Horn Sentries. Keep them out of the military yards.

Three separate five-kill counters guarantee that waiting at a single spawn never finishes the contract. A single 15-kill union plus three visits would allow exactly that shortcut. No forced second visit to a cleared knot. Send players to the next range through tracks and carcasses. Credit the hunt throughout 04–14. Turn in on any later visit. Watch for players abandoning a nearly complete range because the markers only show dead homes.

### 1 · The Breach / A second payroll

The Hollow seized shipments. The Breach converts them into rations and passage. Follow the western road over the 115 m shoulder near X794. The Broken Barricade at 601,2429 (111 m) and Final Picket at 431,2506 (110 m) are **almost level**. Use the bank and human construction for cover here. Do not invent a mountain between the yards.

Bera’s oven is downwind on the approach, reachable from the road without crossing the camp. Lay out a receiving lane, open tally bench and flour yard behind the broken gate. Continue by a narrow guard walk or a longer freight ramp to a raised sorting loft above the rear yard. An overturned set of measures hides the lower exit. A Cinderhook guard can see one approach at a time. Face the lens toward the road relay. A matching ration notch and paid counterfoil explain the political bargain. Never gate the documents behind a single respawning rare. Make this the long absence from town, with a place to eat by the oven and a different return through Redoubt cut.

### 2 · War Vault / Orders run downhill

Retain the [existing camp kit, trails and sightlines](Bristlebacks/README.md). First Orders sits in a dip at 84 m. The 789 m Redoubt cut curls behind the front at Hidden Line (102 m) and crests near 112 m before Horn Sentries (103 m). Banner Hill (91 m) leads into Ledger Guards (104 m). The last 140 m Vault cut **drops** to the entrance at 1316,2663 (92 m). The player sees the posts before they can see the interior. Use separate triggers for the upper muster rack and the lower table. Confirm the rock roof blocks unintended interaction from above.

Keep the first expedition at the listening posts. On the later westward trip the same sentries flank a road the player already knows. The final approach reverses the relay with false shutter settings. Basic troops carry drags, scouts watch the side road, Invaders guard supplies and Lancers hold the descent. Leave one single-pull route along the stores, with a more exposed direct run past the Lancers. Staged spears, unevenly filled ration sacks and an empty line of harnesses tell the player the column has yet to leave. The victory is stopping it without another round trip to the Den.

## Encounter and identity ledger

### What is on the ground now

The active scene contains 766 living placements and six dummies. The [regional combat ledger](Highlands-regional-combat.csv) predates later placement increases. Use its profiles and the [current field guide](Regional-creatures.md) with the scene, especially for the 42 Hollow guards and 22 Furnace Stalkers. North of Z1900, a scene scan found 38 Crag Wolves, 56 Ridgeback Boars, 34 Shale Orjins and 84 Dawnscale Orjins. A mill-country rectangle (2050 < X < 2650, 2090 < Z < 2660) alone holds 14 Ridgebacks, 15 Dawnscales, 6 Crag Wolves and 3 Shale Orjins. Adding a second full population on top would crowd the approaches.

1. Replace selected low-tier homes on the routes below, starting with the 38 in mill country. Retain lower pockets at the edges of the biome and by the southern roads. Exchange like for like where practical. Move excess conflicted homes only after checking their loot sources, approach routes and the earlier quest map. Treat counts here as **target totals in the affected footprints**. Never bulk-level every animal past a latitude.
2. The Vault network currently holds **9 level 3 Scouts and 17 level 4 Guards**. Reuse their defensible sites, splitting the 26 jobs across the 30 proposed troops. Leave all 22 opening Bristlebacks, 4 Foragers, 24 opening Invaders and 5 Redwater Lancers intact. The level 5 Orchard Ogres stand in two groups of four around the Great Kill and Giant. Rework these eight as haulers. Leave the seven Falls Ogres at Dry Falls.
3. The Breach already has **11 level 5 Trog Casters and the level 7 Ash General**. Preserve the original General and a small original Trog pocket on a marked, optional outer spur toward Dry Falls, keeping their old IDs and drops available. Survey that spur outside the lookout route first. Reassign the vacated work sites to Cinderhook. Use fresh Trog definitions for the Orchard. Do not silently retire General’s Red Cape, old skinning or other exclusive sources. Check levels and drop reachability against the [original pools](Highlands-regional-loot.csv).
4. Protect a 35 m minimum buffer from every service, field contact and old interaction to a hostile home, increasing it on slopes or where a leash crosses the approach. Walk both directions at levels 6, 9, 10 and 13. Check older hunts and road traffic before accepting moved homes.

### Fixed levels and variants

Use one new definition and profile per listed **population × level**. Proposed key pattern is `<populationId>_l<level>` in distinct definition and profile directories, with one `<populationId>_loot` shared by that population only. The 16 proposed populations span 20 level definitions and 140 target homes including replacements. Each row lists fixed home counts at each level. No respawn rerolls. Total armor includes Agility. Natural damage below is the whole pre-mitigation swing. The three human rows give equipped weapon rolls and **total AP** instead. Where two levels appear the values are in ascending level order.

| Proposed display name · populationId | Level × homes | HP | Armor | Attack, seconds and special | Purpose and objective |
|---|---|---:|---:|---|---|
| Sicklefur Wolf · `sicklefur_wolf` | 10×10 | 204 | 274 | 14–22 / 2.1 | Mill fringe, 03a |
| Marrow Wolf · `marrow_wolf` | 10×5, 11×5 | 208/229 | 274/293 | 14–22 / 2.1, 16–23 / 2.1 | Southern wash, 03b |
| Whistling Wolf · `whistling_wolf` | 11×10 | 225 | 293 | 15–24 / 2.1 | Western wind gap, 03c |
| Sailcloth Embercrest · `sailcloth_embercrest` | 10×12 | 218 | 353 | 16–23 / 2.3 | Two feeding patches and the Sail 2 outbuildings, 05 only |
| Hearthguard Embercrest · `hearthguard_embercrest` | 11×6 | 250 | 377 | 17–25 / 2.3 | Three upper hollows, optional defenders of 06 |
| Knuckle Trog · `knuckle_trog` | 11×10 | 215 | 182 | 11–17 / 2.5, Bolt with 28 spell power | Splitters by trough and wedges, 09 |
| Marrowcart Ogre · `marrowcart_ogre` | 11×4, 12×4 | 275/300 | 254/270 | 22–33 / 2.8, 24–36 / 2.8 | Upper and lower drag crews, avoidable on 10 |
| Redoubt Bristleback · `redoubt_bristleback` | 11×10 | 232 | 334 | 18–26 / 2.4 | Ordinary troops spread over the outer relay, 13 |
| Redoubt Scout · `redoubt_scout` | 11×6 | 220 | 293 | 15–23 / 2.1 | Side approaches at First Orders and Hidden Line, no 13 credit |
| Vault Invader · `vault_invader` | 12×8 | 265 | 448 | 15–22 / 2.5, Clap at 116 AP | Two each at Banner and Horn, four at the ledger, 20 |
| Vault Lancer · `vault_lancer` | 13×6 | 293 | 502 | 16–24 / 2.5, Clap at 124 AP | Three on cut, two at entrance, one inside, 20 |
| Cinderhook Factor · `cinderhook_factor` | 11×8 | 266 | 293 | 4–7 / 2.1 + 94 AP | Outer scales and east approach, 16 |
| Cinderhook Glasskeeper · `cinderhook_glasskeeper` | 12×6 | 275 | 194 | 6–9 / 2.9 + 54 AP, Bolt with 32 spell power | Bench, glass racks and stairs, 16 |
| Cinderhook Axleguard · `cinderhook_axleguard` | 13×4 | 352 | 376 | 8–12 / 3.3 + 114 AP | Heavy upstairs guards, optional for 17, no 16 credit |
| Scree Orjin · `scree_orjin` | 10×8, 11×6 | 215/237 | 312/334 | 16–23 / 2.3, 17–25 / 2.3 | Pass verges, then high orchard edge, incidental |
| Huskback Boar · `huskback_boar` | 10×8, 11×4 | 231/255 | 417/445 | 16–23 / 2.3, 17–25 / 2.3 | Feed spills outside pens and remote grain terraces, incidental |

Use the wolf, Embercrest, Trog, ogre, corresponding Bristleback, human bandit, Orjin and boar rigs respectively. Preserve each family’s animation, locomotion, skinning compatibility and weapon visual. Give the Glasskeeper the Mystic’s staff posture, the Axleguard the Roadman’s stance. Distinguish packs at a distance through the places they den and the freight they guard. Keep their full population names on hover, combat log, map and quest text.

**Credit contract.** Follow [population matching](../Assets/_Project/Scripts/Runtime/Quests/MMOQuestObjectiveDefinition.cs). Each of 03a–c, 09 and 13 uses one required population. 16 and 20 each have one required and one alternative population, exactly as listed. A Vault Lancer cannot advance Eyes on the Road, a Factor cannot advance An Unlawful Toll and a new wolf cannot advance any old hunt. Never compare mesh GUIDs, partial names or family IDs. A level 10 and 11 Marrow Wolf both advance only 03b. Preserve distinct stable placement IDs on respawn. Preserve existing IDs on retained placements and allocate fresh ones for genuinely new homes.

**New quest items only.** No material, vendor trash, existing inventory item or old quest drop satisfies any Sailwatch objective. Give each new item its own `MMOItemDefinition`, GUID and item ID, type `Quest`, no sale value, no recipe, no mail or trade, and no participation in shared loot. Reserve it for its single owning quest. Recheck ownership, active quest and remaining need on the authority before award.

| Quest | New quest-only item and ID | Source and removal |
|---|---|---|
| 02 | Sealed Flour Sample · `sw_sealed_flour_sample` | Nesk gives one on acceptance. Varda takes it on completion. |
| 05 | Waxed Cord Bundle · `sw_waxed_cord` | Sole random enemy quest drop. Roll one per eligible player at 65% on `sailcloth_embercrest` only, with 05 active and fewer than three held. Consume three on turn-in. No stockpiling. |
| 06 / 10 | Miller’s Flap Hook · `sw_flap_hook` / Drag Spike · `sw_drag_spike` | Pella and Deka issue dedicated reusable quest tools. Retire each after its own quest. |
| 17 | Buyer’s Counterfoil · `sw_buyers_counterfoil` | Personal guaranteed quest pickup at the sorting loft while needed. Oren collects it. |
| 19 / 20 | Shutter Key · `sw_shutter_key` / Muster Bar · `sw_muster_bar` | Oren and Tekk issue one reusable tool respectively. Retire it at hand-in. |

All other evidence, including the tin messages, is recorded by distinct world interactions, discoveries or speech. The wolf hunt uses kills alone. No trophy items. Keep new object and instance IDs on the four northern sails. Check abandon, reacquisition, full bags, group members at different counts, competing claims and reconnection. Avoid duplicating tools or destroying unrelated inventory. Require `requiredQuest` and `onlyDropWhileQuestNeedsItem` on the 05 loot entry. Give new enemies fresh tables without legacy Wolf Meat, Embercrest Scale, pelts, charms, horns, tusks, cores or other old quest sources. A kill filter cannot prevent inventory credit. Audit shared bonus rolls as well.

### Why a higher-level pull should hurt

The current [combat resolver](../Assets/_Project/Scripts/Runtime/Combat/MMOCombatResolver.cs) supersedes the old protocol 46 audit. The [current guide](Classic-combat.md), [Rage revision](Warrior-rage.md) and [recovery notes](Recovery-balance.md) matter more than a color label. Flint Wolf 9 has 176 HP, 254 armor and 16–21 every 2.1 s. Embercrest 8 has 168, 258 and 15–20 every 2.3 s. Furnace Stalker 10 has 211, 402 and 19–26 every 2.4 s. Lancer 10 has 217, 438 and 17–23 every 2.5 s plus Clap. Roadman 10 is an unusually durable 320 HP, 310 armor and about 9.7 equipped DPS. Treat it as the heavy endpoint. Preserve the lighter, quick wolf and the slower, more visible road guard.

| Level | Normal HP center | Landed time target | Raw DPS incl. skills | Armor at 18–25% | Normal base XP |
|---:|---:|---:|---:|---:|---:|
| 10 | 213 | 14.60 s | 8.45 | 274–417 | 95 |
| 11 | 235 | 14.86 s | 9.15 | 293–445 | 100 |
| 12 | 258 | 15.12 s | 9.84 | 312–473 | 105 |
| 13 | 282 | 15.38 s | 10.51 | 330–502 | 110 |

Apply the same [fixed-world equations](Progression.md) to all four levels. HP = 28 + 15L + 0.35L², time = 12 + 0.26L, DPS = (0.7 + 0.86L)/(1 + 0.01L), armor = (400 + 85L) × reduction/(1 − reduction). Award 45 + 5L before personal gap and sharing. Keep every listed role on normal XP. No new elite or named premium. The heavier ogres and Axleguards deliberately exceed ordinary HP by about 16–25%. Their high visibility, low counts, lower ogre armor and bypass paths are part of that budget.

- Natural hits already contain their damage. A Factor’s equipped average is 5.5/2.1 + 94/14 = 9.33 DPS. An Axleguard’s is 10/3.3 + 114/14 = 11.17. Never add AP twice. Invader Clap contributes about 37/15 = 2.47 DPS on top of 7.4. Lancer contributes 39/15 on top of 8.0. The slow and opening burst require live pull tests.
- Use the existing 24 m Trog Bolt, 2.2 s cast, 10 mana, 6 s cooldown and 16 + 0.6 × spell power. Give the Trog 120 mana, Glasskeeper 60. A 15 s exposure with two bolts and three swings gives about 7.2 and 7.9 DPS respectively. A third bolt or extra swing raises that. This deliberately discounts ranged uptime and risk of adds. Check the actual cast schedule, especially a second caster.
- At capped skill from the front, equal / +1 / +2 / +3 yield melee miss **5 / 5.5 / 6 / 8%**, dodge **5 / 5.5 / 6 / 6.5%**, parry **5 / 5.5 / 6 / 14%** and white glance segments **10 / 20 / 30 / 40%**. Direct spell miss is **4 / 5 / 6 / 17%**. At +3 an eligible noncritical incoming white hit has a 15% crushing chance for 1.5× damage. Wands use weapon skill. These effects already create a cliff. Do not add a Sailwatch-only damage multiplier.
- Example at player 10, ignoring crits, specials and haste. Front white damage retained before armor falls from 84.5% at equal to 77.5% at +2 and 57.5% at +3 using mean glance severity. At a constant 20% same-level armor target, 213 → 258 → 282 HP plus the armor formula gives about **1.36×** and **2.04×** time relative to equal. Level 13 against a player who has grown to 12 is only +1. Check control and the return to a once-dangerous pull before increasing any base value.
- Start wildlife at 13 m acquisition, 6.5 m roam and 34 m leash. Troops use 14/5/36, ogres 14/5/38, Trog 16/5/38 and Glasskeeper 11/3/39. Keep heavy guards within 3 m of home and factors within 6. Preserve family chase speeds around 8.3–8.7 m/s, 15 s leash grace and 300 s respawn. The [controller](../Assets/_Project/Scripts/Runtime/Enemies/MMOEnemyController.cs) adds the clamped level gap (±4 m) to acquisition. Model overlapping independent pulls. No assumed social call or new pathing AI. Use short roaming lanes for sentries, with a visible pause and an alternate approach. Test collision and aggro through every screen and floor.
- Keep at least one isolated pull at each mandatory entrance. Standard neighbors start 32–42 m apart where space permits. For a guaranteed nonoverlap, exceed **both** acquisition radii including gap and both roam radii combined. For two equal guards this is 38 m, at +2 it is 42 m. Within the compact Vault, stagger by depth, move the second post or reduce roam if a triple pull is unavoidable. Never hide a caster immediately behind the last corner. Occupy only one side of the exit. At five-minute respawn, five required kills on ten sites can serve two independent parties per wave at best. Observe contention before altering spawn speed.

## Whole journeys and the leveling check

Use this as one route through the catalog, including the four starred jobs. A careful player can take the lower road first, mix in half the hunt or defer the dangerous lower drag. The letters are itinerary references only. The [atlas](Sailwatch.html) shows the geography and lets you change the party, starting XP, class, gear and cord luck.

| Trip | Completed jobs in modeled order | Distance | Contacts by level | Quest XP | Solo kill XP¹ | Copper | Minutes¹ |
|---|---|---:|---|---:|---:|---:|---:|
| A · Redwater to the scales | 01, 02 | 2.30 km | 3×9, 2×10 | 1,050 | 433 | 60 | 12 |
| B · Four mills and watch | 04, 05, 06, 07 | 2.25 km | 12×10, 4×11 | 3,400 | 1,432 | 205 | 18 |
| C · Fossil Track, jaw and return | 08, 09, 11, 10 | 3.55 km | 4×10, 12×11, 4×12 | 3,800 | 1,916 | 225 | 22 |
| D · Reconnaissance and last wolf range | 12, 13, 14, 03 | 2.70 km | 13×11, 4×12 | 4,250 | 1,616 | 260 | 18 |
| E · Bread ovens, loft and Relief Post | 15, 16, 17, 18 | 4.65 km | 4×11, 11×12, 4×13 | 4,100 | 1,927 | 255 | 26 |
| F · False call and Vault | 19, 20 | 3.15 km | 4×11, 9×12, 6×13 | 2,500 | 1,852 | 155 | 21 |
| G · North Gate | 21 | 0.80 km | Clear lane | 700 | 0 | 40 | 4 |
| **All** | **21** | **19.40 km** | **96** | **19,800** | **9,176** | **1,200** | **120** |

¹ Solo Warrior with ordinary equipment, entering at the all-44 median. Independently rounded minutes. Distances are route allowances using the surveyed roads plus approach, return and search distances. No recorded player tracks. Do not add the 15 wolves a second time. Five are already inside each of B, C and D. There are 35 required kill credits across all jobs, six assumed cord encounters and 55 more contacts from guards, return paths, wildlife and mistakes. **Those 55 are the largest uncertainty.** Do not fill empty stretches with enemies to force this count.

[HighlandsRoutes.py](../Tools/HighlandsRoutes.py) was rerun against the current assets, seed 154 and 1,000 openings per party size. Its median after all earlier quests supplies the starting XP. For Sailwatch, recalculate recipient level after every fight and turn-in. Use [current scaling](../Assets/_Project/Scripts/Runtime/Quests/MMOExperienceScaling.cs) and [party sharing](../Assets/_Project/Scripts/Runtime/Services/MMOPartyServices.cs) with one, two or five eligible players. Kill XP is rounded before and after sharing. All proposed quests remain within full XP range. No rest, travel, discovery bonus or profession XP. Figures are projections rounded with a simplified numerical model.

| Start | XP relative to 10 | Kill XP each | New XP each | Exit | XP into level | Ordinary minutes, Warrior / Mage / Shaman |
|---|---:|---:|---:|---|---:|---|
| Fresh 10, solo | 0 | 9,605 | 29,405 | 13 | 2,905 | 120 / 128 / 125 |
| All earlier quests, solo | +6,542 | 9,176 | 28,976 | 13 | 9,018 | 120 / 128 / 125 |
| All earlier quests, pair | +2,312 | 5,270 | 25,070 | 13 | 882 | 109 / 114 / 112 |
| All earlier quests, five | −493 | 2,711 | 22,511 | 12 | 5,618 | 100 / 102 / 101 |

**Gate checks.** On this itinerary the full group gets 10 after A, 11 after C and 12 after E. The solo completionist hits 11 after A, 12 during C and 13 during E. That makes the initial jobs easier but preserves the steep approach to the final troops. Avoid moving the whole zone up a level to compensate. The group still needs **4,482 XP** for 13. Offer at least that much personal quest XP in the overlapping level 12–13 entry of the next region, with manageable level 12 targets. A level 13 entrance requirement would strand this group.

**Short routes.** The military path including 01, without the hunt, cords, Orchard or crew tags, pays 12,850 before kills. Only 9,650 of that is available before 19. A fresh 10 needs 16,400 for the level 12 offer. Use Oren’s map table to point to unfinished civilian work when below level. The Orchard pays 3,800 including Iri. The hunt, cords and tags add another 3,150. Full groups skipping all earlier sides may arrive 5,020 short of 10. Highlight Redwater’s open side trips before departure. The two road jobs alone will not cover that deficit. Avoid requiring players to grind the new packs at level 9. A separate future northern road needs low-risk contracts if those groups regularly bypass Redwater. Record abandonment and gate delays before adding jobs.

**Time assumptions.** 19.4 km at 7.25 m/s is 44.6 minutes. Allow 31 minutes total for accepting, finding evidence, shopping, conversations and route decisions, distributed 4/5/5/4/6/5/2. Add 8 seconds per enemy to approach locally and loot. Warrior contact/recovery is 16/4 seconds, Mage 17/8, Shaman 18/5. Recovery means extra stopped time after walking. Use multipliers 1.33 / 1 / 0.83 for outdated / ordinary / exceptional gear on contact plus recovery, then 1 / 0.65 / 0.35 for party size. These multipliers are sensitivity assumptions, following the [Cinderhook experiment](Cinderhook/README.md), not combat simulations. Party coordination and individual gathering time are extra.

| Gear | Solo minutes W / M / S | Duo minutes W / M / S | Five minutes W / M / S |
|---|---|---|---|
| Outdated | 131 / 142 / 137 | 116 / 123 / 120 | 103 / 107 / 106 |
| Ordinary | 120 / 128 / 125 | 109 / 114 / 112 | 100 / 102 / 101 |
| Exceptional | 115 / 122 / 119 | 106 / 110 / 108 | 98 / 100 / 99 |

At 65% for one bundle, three successes require 4.62 kills on average for an individual. With independent rolls until the last member finishes, P10/50/90 counts are **3/4/7 solo, 4/5/8 pair, 5/6/9 five**. Six kills cover about 88%, 78% and 54% of those groups. The fixed six in the comparison holds exposure constant. An extra 20% distance, one 5-minute contested respawn and 8 minutes lost to recovery add roughly 22 minutes. The atlas’s lower-contact route removes 20 incidental fights across A–F (2, 2, 4, 3, 5, 4). With six cord encounters the all-44 solo Warrior saves nine minutes and loses 1,926 XP. A pair finishes just 219 XP short of 13 per person and a full group finishes 5,052 short. For that reason, budget about 5,100 personal XP across the first accessible northern contracts. This is why 2–2½ hours is a useful planning band but a poor completion guarantee.

### Equipment, training and money

Prioritize a weapon floor before stronger enemies. Check Warrior at zero Rage with an old Barracks Maul, a common 6.3 listed DPS two-hander and Bellfoundry at 6.86. At level 10 and 80 AP, those give roughly 10.0 / 12.0 / 12.6 raw white DPS before avoidance. Test shield users and newly trained skill 1 separately. Include Challenge at 10 and Brace at 12 for 300 and 375 copper. Keep Shield Reprisal at 14. [Guardian skills](Warrior-guard.md)

For Mage compare old wand with no spell gear, a level-appropriate wand and rank-two Fireball, then good spell gear with a prize wand. Test partial casts on slopes, Frost Wave space, weapon skill and time drinking. For Shaman compare an outdated weapon, ordinary empowered melee with shocks and a shield, then a good weapon with Intellect and the [trained totems](Shaman-totems.md). Measure Water Shield, heal reserve, planted range and travel with Winged Grace. No class requires a particular drop, trade skill, stance or party buff. Mirror both earlier class catalogs, including free lessons, and price no imaginary new ranks into the route.

- Offer plain cloth, leather, mail and shields by level, common weapon options around 300–450c and food and water near 18–25c per use. Test 10 seconds of restoration against actual equipped pools. Give 07 a guaranteed choice of level 10 weapon types or caster alternative, 10 a boots choice and 20 a level 12–13 class-appropriate weapon or caster upgrade. Preserve item requirements. Target 5–12% landed improvement over the accessible alternative. Avoid eclipsing a fresh exceptional drop. Do not tie necessary upgrades to 05.
- All characters completing the itinerary get **1,200c guaranteed**. For a sample 58 paying kills (24 at 11, 24 at 12, 10 at 13), the existing 55% roll of 1–2 copper per level averages another 563c per eligible member. [Currency scales with level](../Assets/_Project/Scripts/Runtime/Loot/MMOLootTable.cs). Wildlife supplies no loose coin in this estimate. Treat 0–150c resale as a sensitivity range. Gross 1,763–1,913c versus 1,688c for levels 10–12. Review the upper end against the solo completionist’s extra progress. If actual purses run high, adjust guaranteed coin before introducing new sinks.
- For example, use ten / seven / four 20c supplies for solo / pair / five. From 1,763c gross, after 675c Warrior training, ordinary gear leaves 888 / 948 / 1,008c. Buying a 350c catch-up weapon instead leaves 538 / 598 / 658c. A well-equipped Warrior needing half as many supplies, rounded up, keeps 988 / 1,008 / 1,048c. Excludes starting cash, recipes and armor. Budget Mage training separately and sample twice the drink count. Shaman’s free totems do not imply free consumables.

## Acceptance before any build

1. **Map and town.** Block out the west route, mill ascent, bone descent and town with existing thresholds marked. Validate segmented paths from Redwater, Vault ingress and egress via the approach road, cellar versus upper triggers, both travel directions, corpse runs and low-level through traffic. The [existing route checks](Bristlebacks/Routes.txt) demonstrate why one long navigation query is insufficient. Preserve stable homes and quest objects outside the change list. Compare the new projected heat map with the old 44. Check town traffic over a full patrol cycle and a busy simultaneous banking, training and vendor session.
2. **Data and services.** Before and after scene or serialized edits run `Tools/VerifyUnityGitSource.ps1`. Use Unity authoring for scene changes. Reopen the target, confirm roots, GUIDs, console and missing references. Update both catalogs, installation sources, enemy and loot references, quest markers, class trainer offers, vendor stock, profession menus and [bank/mail branches](../Assets/_Project/Scripts/Runtime/Characters/MMOPatrolWorld.cs). Preserve all 44 old quest IDs and objective ordering. Check creation and old characters, export to Creature Inventory and Build Planner and compare packed server and client data. No starter or global XP changes proposed.
3. **Negative tests.** For every population, kill both the earlier and new versions with both quests active. Check required, alternative, unrelated and party counters, hover, map and skinning. Run 05 at counts 0, 2 and 3, then abandon and reconnect with full bags. Old materials and trash must never satisfy it. Try all four southern mills with the new hook and all four northern mills with Torga’s hammer. Verify zero cross-credit. Verify nobody upstairs can trigger the lower table.
4. **Connected tests.** Use [the shared authoritative session](../MULTIPLAYER_REMOTE_PARITY.md), matching player builds and geographically remote accounts. Include one-player network sessions, pairs and five, both races, each class, and old, ordinary and exceptional gear. Test mixed levels, simultaneous object use, death, distance, party changes, delayed results, reconnects and duplicate claims. No player-dependent spawn scaling, editor fallback or private world replacement. Give each player their own evidence and completion dialogue. Keep shared posts usable by the next party.
5. **Tuning decisions.** Record contact, recovery, travel, loot, waiting, deaths, XP and copper by leg. Compare 30 pulls per style and 100 per level band before judging mortality. Investigate equal-level isolated deaths above 2%, +2 kills outside 1.2–1.6× equal time, or unavoidable triples. Test retreat at +3. If all-44 solo players hit 14 before the Vault, inspect actual incidental XP and reward concentration. If groups hit a gate, measure missed offers before raising counts. If the Breach feels empty, improve the road story and sightlines first. If players stand waiting, add a second accessible pocket before lowering a drop rate or changing global respawns.
