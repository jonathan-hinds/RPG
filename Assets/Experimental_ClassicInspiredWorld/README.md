# Razorcrag Highlands · The Oathfire valley

**Building standard** — Use each structure at its approved world scale with its working collision and entrances intact. Adapt the lot, terrain, approaches and adjacent yards to the structure. A different size requires a separately authored asset. See the [building scale and collision standard](../../Docs/Sailwatch-environment.md#building-scale-and-collision-standard-for-all-settlements).

For the corrected town, open **Tools → Classic Study → Sailwatch → Inspect**. The four views cover the exchange, millers' lane, stillhouse and southern yard. **Check building access** tests every house in the saved Highlands scene.

[Starting valley](Review/Valley.png) · [Gallery](Review/Gallery.html) · [World atlas](Review/Atlas.png) · [Encounters](Review/Pulls.png) · [Unity overhead](Review/20%20Highlands.jpg)

Open **Experimental_ClassicInspiredWorld.unity** alone in Edit Mode. Use **Tools → Classic Study → Tour** to jump around in Scene view. Try **Smithy patio**, **Armoury interior**, **Council interior**, **Tailor interior**, **School interior**, **Rune mill**, **Scout post**, **Ash cut**, **Outrider**, **East pickets**, **Den** and **Command cache**. **Go to start** restores the opening camera angle. The tour enables lighting and fog and hides gizmos.

The [Oathfire release and rollback notes](../../Server/RAZORCRAG.md) describe the deployed release 11 client and server. That release predates this wildlife pass. Play Mode connects to the real service. Use the editor tour for the new placements until matching client and server builds are available.

## Wildlife

The [wildlife map](Review/Wildlife.png) marks individual homes. Try **East den grazing grounds**, **Redwater hunting grounds** and **Sunscale near the pickets** in the tour. Wolves predominate around the den and the supply trail. Boars spill out of the eastern meadow into wolf country. Level 4–5 Orjin share the outer valley and the pass with both. Level 7–8 Sunscales start over a kilometre from Oathfire and range along the more distant ridges. The ash and Bristleback camps keep their guards, with occasional animals on the approaches.

| Wildlife | Homes | Levels |
|---|---:|---|
| Boars | 163 | 2, 4, 5 |
| Wolves | 147 | 2 |
| Orjin | 112 | 4, 5 |
| Sunscale Orjin | 117 | 7, 8 |

Across 31,550 open-ground samples, the share within 80 m of wildlife rose from 22.8% to 87.5%. Median distance fell from 237 m to 40 m. The survey sampled a 9 m grid on low, clear ground near the navigation mesh, excluding settlement cores, road centres, camps and protected interactions. These are horizontal distances to homes. Sight lines, roaming and walking routes vary. At 462 of 539 homes another species lives within 80 m. At 227 all three share that range, counting both Orjin skins as one species.

## One home for the first 19 quests

In [Joana’s Classic Durotar guide](https://www.joanasworld.com/horde-1-12-durotar.php), players visit the Den around 42,68, hunt close to home and work toward the cave approach around 45,57. That leg spans roughly 3% of the map width and 11% of its height. Those are route landmarks, not surveyed valley boundaries. Several errands overlap on the way there. The guide sends players home after the cave before the trip to Sen’jin. Here, the equivalent milestone is the ledger. The exit over the pass stays open.

Oathfire has two timber halls and two smaller houses. Korga receives visitors inside the east hall, across from the tailor in the west hall. The mage teaches inside the school by the practice yard. The warrior trainer works inside the armoury. Outside, the smith tends a forge under the covered patio of the original HouseTest3 model. A side arch connects the two workplaces. The other town contacts remain outside around the square. Stone boundaries enclose household plots. The canopy stalls, cooking fire, well, supply carts and unfinished north barricade remain in use. All three trainers and all four vendors are here, along with seven quest givers. Rakka and Vesha are the two field contacts.

## A route to try

The [quest catalog](Quests.csv) lists exact dependencies and rewards. These are suggested combinations. Players can take independent quests in a different order. Distances below are approximate navigation paths from the spawn unless marked otherwise.

| Outing | Existing quests | Geography and dependencies |
|---|---|---|
| Home and west trail | Stones That Remember → Hammer the Line → Words for the Warchief | Mahka’s four shards lead 150–269 m west to the first mill. Repair five posts 62–72 m from home on the next outing. Find Korga inside the hall, roughly 45 m from spawn. |
| Pelts and raiders | Scraps for the Stores → Bristleback Pressure → Charms of Challenge | Start with the eastern boars as close as 85 m. Return to Gorrek between stages. A first western camp is about 266 m away, with two more along the same spur. Save deeper territory for the charm run. |
| Wolf woods | Meat for the Weaponmaster · Wolves at the Palisade | After Charms, take Torak’s hunt alongside Krul’s meat order. Fourteen of the 36 valley wolves are within 267 m. The woodland trail eventually reaches Vesha. |
| Ash cut | Find the Canyon Scout → Cores in the Ash → Cool the Vents | Finish both Charms and Words first. Pick up Korga’s parallel hunt before leaving. Meet Rakka 289 m out at a lookout by the pass mill. Collect cores from the same beasts, then come back to Rakka for the gourd. Three vents follow the foot of the cliff, 377–468 m out. |
| Korga’s hunt | Break the Ash Line → Trophies for Doubters → Report to the Warchief | Also requires Charms and Words. All five Ash Stalker kills can overlap the core run. Return to Korga, then revisit the eastern boars for tusks. Report at the hall. |
| Mill circuit | A Turn of the Blades | Torga’s four repair points are 259–331 m from home. The [suggested loop](Review/Circuit.txt) covers about 1.4 km from Torga and back. The rune trail, pass fork, open rise above the wolf trail and end of the meadow road each have a mill. Players can repair them on other errands. Sailwatch keeps its own working mills. |
| Enemy line | Plans Behind the Tusks | Roka’s five plans sit at guarded posts 413–532 m out. The southern picket rewards leaving the direct cave road. Combine this outing with the horn hunt. |
| Cave | Break the First Wave → The Horn That Calls → Orders in the Ash | Return to Torak after Wolves. Break the pickets west of the cave and report to Vesha, 352 m from home. She handles both the horn and the ledger. Press past the guards to the cache 581 m from home, then return to her. |

The three western camps have **22 ordinary aggressive Bristlebacks**. The northeastern line has **24 armoured invaders**. They count for different quests. At their home positions, the closest guards are 8–11 m from plans and about 11 m from the ledger. The closest hostile to each mill starts at least 39 m from its repair point. [Pull ranges](Review/Pulls.png) show possible overlaps before movement or terrain changes an encounter.

The level 5 ash beasts remain dangerous when the level 2–3 assignments open. The ash cut holds 11, with room to approach from the side. The boars still drop tusks despite the quest dialogue mentioning raiders. The existing map also marks eligible creatures beyond the valley. Loot rolls and five-minute respawns can require another pass. No rewards, quest gates, drop rates, creature stats or mechanics have changed.

## The road beyond the pass

| Place | Intended use | Road from the previous settlement |
|---|---|---|
| Oathfire | Opening chapter, levels 1–5 or 6 | Local return point |
| Redwater | Future second hub, levels 5–8 or 9 | 1,380 m through the pass |
| Sailwatch | Future regional centre, levels 8–12 | 1,927 m along the supply road |

The [road survey](Routes.csv) measures existing centre lines. Redwater’s well, the Furnace, Sailwatch’s market, its mill district, the War Vault and the northern line remain for expansion. Only the eastern cave in the valley holds the command cache. No breadcrumb has been added. Level bands are planning targets.

## Checks

- [Navigation and scene audit](Review/Audit.txt) covers 19 roots, 670 creatures including six training dummies, 16 NPCs and 22 quest objects. All 708 positions have paths from spawn. Long routes use connected road points and verified local paths. All 891 road samples and all three cave traversals passed.
- [Walks](Review/Walks.tsv) gives distances to people and interactables. [Encounters](Review/Encounters.tsv) lists the 670 homes in spawn order. The 222 established homes stayed in place. Both preview Orjin kept their IDs and moved into the wild. Another 446 animals joined them.
- [Quest map audit](Review/Maps.txt) checks the existing objective and turn-in marker provider and projections on both maps. The valley count uses X 1600–2600 and Z 320–865 as a survey window. It creates no gameplay boundary. All 19 quests have local targets and recipients. All 1,095 projections passed. The new population still needs a live playthrough and performance testing.
- The original scene and quest and enemy definition files matched their pre-revision hashes. The only terrain edits for the houses were local changes to the original three detail layers on the experimental terrain. The Unity source checks passed. On an immediate editor reopen the NPC heads can briefly render pink until character visuals refresh. The final surface inspection found no missing visible materials. The gallery uses that refreshed view.

[House checks](Review/Homes.txt) cover the new indoor placements, six doorways and terrain details at project and full density. The clearance samples use the actual player capsule dimensions and step height. The navigation proximity count reports samples within 60 cm of the baked surface, which can cut across stairs. The NPC route check separately tests full paths from spawn.

## Asset notes


The existing project contains CharacterSelection, SampleScene and OrcishStarterValley. The world uses seven 520 × 520 terrain tiles in a 1,560-unit bounding square with a narrower southern end, elevations spanning roughly 0–347, 215 terrain trees plus scenic models, ambient dust, a volume, linear fog, directional sun and baked navigation. The starting marker and original Bristleback marker are only about 203 units apart in plan. No water body was necessary for the dry uplands. The new footprint is 3,072 × 3,072 with one independent 2,049-sample heightfield, 2,048-square paint and detail maps, four existing terrain layers and a local variant of the triplanar slope shader. The player profile also defines 4.1 reverse, 5.4 strafe, 1.55 jump height and a 55° grounding probe cap. The player capsule has a 50° slope limit.

[Inventory.csv](Inventory.csv) lists project assets with GUIDs and sizes. The usable environment set includes the house models, separate towers built from platforms and canopies, mills, well, forge, fountain, carts, stone fences, barricades, crates, pike and ordinary barrels, drying and equipment racks, buckets, cauldrons, four bone forms and the cave. No huts are used. Six weathered shelf meshes share the project cliff texture. All trees use the three optimized scenic prefabs from the original starter scene, at unit root scale with trunk collision. Placement uses the bark profile of each model. The lowest bark vertices sit 9.71–18.35 units below their local terrain. The three painted layers on the original starter tile supply Grass 01 and Bush 01 and 03. The Highlands copies those exact detail prototypes, wind and terrain settings. Patch size is 16 with 1,136 cells across the map to match the original grid spacing. The original slope filter and a check on the scattered instances keep foliage off steep faces. [Ground cover checks](Review/GroundCover.txt) include the painted layers on each original tile. Wind strength and amount are both 0.25. Detail density is 0.36 at a distance of 220. See the [foliage comparison and root checks](Review/Foliage.txt). There is no new flower or water system. Equipment, animation, spell and UI assets stay in their existing systems.

## Authoring files

The saved scene and its referenced assets are sufficient for inspection. Python is unnecessary for the tour. The Editor directory contains the survey, lens, construction, finish, grading, prompt and review tools. The Python sources use NumPy, SciPy, Matplotlib and PyYAML for the terrain design, map and inventory. The scene includes manual finishing work. Re-running generation is unnecessary and does not guarantee identical IDs or placements. Construction refuses to overwrite the candidate. Use the tour and capture entries for review. The other entries are authoring operations.

The experiment uses Library/ClassicStudy as a disposable local working directory for raw rasters, model tests, placement lists, screenshots and diagnostics. It is outside the asset database. The saved route samples are also in [Centerlines.tsv](Review/Centerlines.tsv). [SourceSurvey.txt](Review/SourceSurvey.txt) records model extents, vertex counts and materials from the original survey. Inventory and survey references to unused models do not place those assets in the scene.


