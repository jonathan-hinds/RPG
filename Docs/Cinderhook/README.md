# Cinderhook Hollow

## Full-size grove trees

[Gate approach](Earthworks/HollowGate.jpg) · [Counting house](Earthworks/HollowCounting.jpg)

The eight trees in **08 Roadworks and banks** now use the standard grove prefabs at unit scale. Their trunk positions stay fixed as the canopies and colliders return to full size. Use the original, full-size Scenic Trees specified in [the project instructions](../../AGENTS.md). Never shrink trees or substitute smaller models to fit a space. The older terrain gallery below predates this correction.

Run **Tools → Classic Study → Cinderhook → Check fort routes** after saving and baking navigation. The [current Hollow report](Earthworks/HollowRoutes.txt) includes the source and scale checks for all 13 trees across the fort and nearby banks. [The Breach](Breach.md) has a separate route report.

[Compare the terrain pass from eight fixed cameras](Road.html) · [Current route checks](Road/Routes.txt) · [East approach](Road/NewApproach.jpg)

![Looking east from the counting house after the terrain pass](Road/NewDown.jpg)

## Fitting the fort to the Highlands

The old fort passed its structural footing checks, but the ground gave little sense of where its builders had cut into the bank or where the gang still worked. At the east gate the wall ended on a flat clay apron. On the hill the counting house sat on a bare mound. Below it, the last course of the freight bridge stopped squarely at the dirt. From the south, repeated house fronts were more legible than the route between them.

The [visual review](Road.html) relates those views to the six composition references and explains the changes. The view from the water shows the intended order of importance. The open arches establish the two levels, the counting house marks the climb and the stair and gate sit off to its right. The bright dirt runs through the middle of the traffic lanes. Darker ground, grass and broken masonry gather at their margins. The repeated gates have different amounts of surviving paving. Fuel under four smokery eaves ties the loading spaces to their use.

### Editing the current scene

- Find **11 Cinderhook Hollow → 08 Roadworks and banks** in the Highlands scene. The existing structures, spawns and quest objects keep their transforms. The group holds eight local scenic trees, buried ochre ledges and 41 individually placed mesh sections in [Roadworks.asset](../../Assets/Experimental_ClassicInspiredWorld/Cinderhook/Roadworks.asset). Those sections total 24,434 triangles before distance culling, excluding reused vegetation and ledges. The thin paving and loose facing stones follow the ground visually. The terrain still provides the walking surface there.
- The sculpt, four-layer paint and detail cells live in the existing Highland terrain. Local banks rise by up to 2.3 m at the perimeter. Rebuild navigation after changing the sculpt or solid geometry. Hiding the group alone leaves the painted terrain and navigation in place.
- **Tools → Classic Study → Cinderhook → Bake local soil wear** regenerates the linear [wear mask](../../Assets/Experimental_ClassicInspiredWorld/Cinderhook/SoilWear.png) from the scene and the freight bends in [HollowWear.cs](../../Assets/Experimental_ClassicInspiredWorld/Editor/HollowWear.cs). The Highlands material samples it over a 320 m square starting at world X 240, Z 736. The 2048-pixel mask resolves wheel wear, hearth soot and contact at roughly 16 cm intervals. The existing layer map still controls the main roads and verges. The wear strength defaults to zero for other materials using the shader.

### Checks after the terrain pass

The [saved route report](Road/Routes.txt) supersedes the earlier fort measurements below. All 137 lane segments, 42 guard homes and 11 objectives connected. Both bridge probes measured 48 m, both bank exits connected and all three tower climbs completed. Both original doorways kept 61 of 61 samples free. The spawn capsule survey found no obstructions. A full-density terrain detail check found no plants inside either bridge footprint or above the 30° slope limit in the inspected district.

| Walking distance | Earlier fort | Terrain pass |
| --- | ---: | ---: |
| East gate to toll roll | 59.1 m | 59.1 m |
| Toll roll to manifest | 169.0 m | 167.0 m |
| Departure list to counterseal | 151.4 m | 153.0 m |
| Shortest three-crate sequence | 86.2 m | 86.2 m |

These are editor observations and baked navigation distances. Performance, camera clearance in combat and multiplayer traversal still need a connected player-build pass.

## Earlier fort study

[Compare guard posts](GuardPosts.html) · [Open the field gallery](Gallery.html) · [Blender source](../../ArtSource/Cinderhook/Hollow.blend) · [Surface references and prompts](../../ArtSource/Cinderhook/Prompts.md)

![The rebuilt east gate in Highlands](Gate.jpg)

## The old toll road

The Cinderhooks moved into a fort built to collect tolls on both crossings. They keep records high enough to see the traffic, break down stolen loads in a roofless hall, send rations across the low bridge and keep the lodge above the road. Fresh red cloth, stacked supplies, meat racks and pitch show what the gang still maintains. Ruined rooflines, fallen blocks and the break in the curtain wall show which parts they abandoned. The existing counting house and lodge are the two administrative landmarks. The red hanging has patched seams and no crest. The bell was removed.

I treated the original shelf as the boundary and missed the usable basin behind it. Expanding the working bounds from roughly 235 × 130 m to 269 × 232 m brings the route to the mountain wall. These are bounding rectangles, including rock and water. [The south yard](South.jpg) now has a postern, bunkhouses, a smoke yard, a broken cross-wall and a stair approach. A winding lower road joins it to the two crossings. The direct climb from the east gate leads to the toll roll. The manifest is now at the south distribution camp. [Before](Before.jpg) and [after](After.jpg) look from the same coordinates in the playable Highlands scene. All field images are editor camera views. Character appearance is assembled at runtime, so some faces lack their in-session detail.

![The two roads and the water cut](Spans.jpg)

## Design decisions to reuse

1. **Survey the active build scene first.** Record fixed landmarks, NPC homes and IDs, quest positions, door widths, road grades and protected routes outside the perimeter. Compare the work from the identical camera on both passes.
2. **Choose the route before placing the walls.** Water sits at elevation 40. The low freight road crosses at 50 and the upper bridge at 60. The counting house bench reaches 69 and the lodge 79. Dropping into the cut trades a shortcut downhill for a walk back around the ends. The broken parapets leave room to fall. Keep a clear swimming line under the arches and conspicuous dry tracks at the ends.
3. **Set foundations from the entire footprint.** Sample both faces, corners and braces along a wall. Extend the buried wall foot under the low side and bring rock and dirt up the high side. Seat outcrops in the bank. Carve level door aprons separately from the road ramps. Remove plants from floors, steps, working yards and the spill. Check the result from below.
4. **Cluster by occupation.** Five bunkhouses, six smokeries and six open sheds form smaller yards around the existing camp. Reuse local carts, barrels, meat racks, armour stands and tent canopies. Leave the centre of each through-route empty. The bunkhouses have a tall open interior and decorative upper windows. Their roofs and upper windows are inaccessible. Wide doors, paired openings and simple stair slopes give returning enemies a clear line through.
5. **Measure the shortest legal objective sequence.** Check the easiest three crates as well as the most scenic route. Preserve the freedom to avoid the lodge during the early quests. Sample the bank exits, even when no quest sends a player there.
6. **Budget at street distance and at the far ridge.** Review individual silhouettes in neutral light, then check the structure at player height in the actual zone light. Compare full-resolution UV detail, wall contacts and distant silhouettes. Keep one independently authored image per surface.

## Influence and surface scale

[Sam Didier’s account of the original art direction](https://madmadelabel.com/article/architect-of-azeroth) informed the heavy shapes, colour breaks and exaggerated proportions. [Fanny Vergne on painting materials](https://80.lv/articles/the-strings-of-environment-design) informed the warm edge lights, cool recesses and readable grain in the colour maps. [Matt McDaid on stylized art](https://80.lv/articles/matt-mcdaid-mastering-the-stylized-art) informed the choice to emphasise a few large forms at distance. The latter interviews describe later art practice. They are useful guidance for this study. Durnholde and Northwatch informed the broad idea of old defences on multiple levels. The building geometry and layout are original. The surfaces combine existing game materials with individually authored textures.

![Original counting house on the left and new bunkhouse on the right](Pair.jpg)

The first pass used oversized painted courses and fit some long braces to a fixed UV rectangle. Holding the UV span constant as the beam grew made the grain stretch. The new meshes share the actual Stone, Wood, Roof and Clay materials with the existing houses. Each beam follows a longitudinal grain axis. Each face uses world dimensions for the second axis as well. The arched cuts and larger coping stones use a continuous fine-grained stone surface, separate from the mortar pattern. Shorter wall runs limit scaling even around the outer corners. Terrain keeps its existing Highland ground shader and path treatment. Its ground and trail maps repeat over a different physical area than architectural maps.

**Tools → Classic Study → Cinderhook → Measure materials** writes `Library/Basin.txt`. Compare [the detailed measurements](Materials.txt) on an imported mesh of each type, after transforms, material tiling and texture import limits. Values below are medians by mesh surface area in pixels per metre at the highest imported mip level, excluding degenerate and tiny triangles. The relief maps and lighting also matter. These figures describe the base colour map.

| Structure | Wood | Stone | Clay | Roof |
| --- | ---: | ---: | ---: | ---: |
| Existing counting house | 252 | 252 | 252 | 101 |
| Existing lodge | 284 | 320 | 320 | 114 |
| Bunkhouse | 284 | 288 | 297 | 112 |
| Gatehouse | 284 | 288 | – | 111 |
| Signal watch | 284 | 288 | – | 112 |

The stretch measure is the ratio of largest to smallest local texel density. At the 90th percentile, wood went from 5.8 to 1.0 on the bunkhouse and from 4.8 to 1.0 on the gate. Wall sections have some remaining variation around corners. The torn cloth is intentionally fitted. Pitch uses a separate Local Meshy bake with its own UVs, a 512 pixel import limit and a 1 m source profile scaled to 0.65–0.89 m in the scene.

[Blender 5.1 source generator](../../ArtSource/Cinderhook/fort.py) exports the near models from the project root and packs the study. [Distance models](../../ArtSource/Cinderhook/distance.py) use the same dimensions with simplified courses and stairs. [Jar profile](../../ArtSource/Cinderhook/props.py) supplies the existing-mesh texture workflow. [Hanging study](../../ArtSource/Cinderhook/banner.py) renders the cloth separately. The imported FBXs and shared Unity materials are the scene dependencies. The Blender study includes presentation lighting.

## Imported geometry

| Model | Placed | Near triangles | Far triangles | Material slots near / far |
| --- | ---: | ---: | ---: | ---: |
| [Gatehouse](Tollgate.png) | 2 | 5,620 | 2,236 | 6 / 6 |
| [Timber-braced curtain wall](Curtain.png) | 35 | 1,864 | 792 | 4 / 3 |
| [Breached curtain wall](Breach.png) | 12 | 916 | 420 | 4 / 3 |
| [Broken watchtower and stair](SignalWatch.png) | 3 | 8,600 | 2,142 | 6 / 6 |
| [Stone arch bridge](Spillway.png) | 2 | 2,584 | 1,608 | 4 / 3 |
| [Ruined customs hall](CustomsRuin.png) | 3 | 2,752 | 1,430 | 6 / 5 |
| [Drying shed](DryingShed.png) | 6 | 1,820 | 1,356 | 5 / 5 |
| [Smokery](Smokery.png) | 6 | 2,872 | 1,780 | 6 / 6 |
| [Bunkhouse](Bunkhouse.png) | 5 | 3,552 | 2,284 | 6 / 6 |
| [Collapsed masonry and timber](FallenPier.png) | 19 | 824 | 192 | 2 / 2 |
| [Pitch jar](PitchJar.png) | 36 | 540 | Culled | 1 / – |

[Unmarked hanging](Hanging.png) is included in the structure counts. The kit totals 207,704 triangles if every new model renders at full detail simultaneously and 85,048 at the distance level with jars culled. These sums exclude terrain, reused props, characters, foliage and water. The counts do not measure frame time, draw calls or memory on a crowded server. Profile the six-slot gate and towers under player traffic first.

## Route and quest checks

Run **Tools → Classic Study → Cinderhook → Check fort routes** on the saved Highlands scene. The editor reopens the scene and writes `Library/HollowAudit.txt` and `Library/Footings.txt`. **Validate saved camp** checks spawn capsules, equipment and thresholds in `Library/cinderhook.txt`. The [saved route report](Routes.txt) records the final bake. The [footing report](Footings.txt) measures wall and building vertices within 6 cm of local grade or below it. For props the check projects the lowest bounds plane across mesh points in the bottom 17 cm. Three crates are stacked and six jars sit on decks. These are intentional offsets. The script flags gaps above 9 cm on the tested structure vertices and 8 cm on unraised props. Bridges span open water and are checked separately for crossing. The samples cannot detect every possible overhang.

- Unity reopened the scene with 22 roots and zero missing prefabs. The 18 existing Cinderhooks kept their IDs and positions. Adding 24 regular prefab instances brought the total to 42 guards and 756 distinct spawn IDs across the Highlands. Their homes and all 11 objective positions had complete paths from Redwater. Five existing wildlife spawn points moved outside the perimeter, three to the southern approach and two to the eastern verge. All five have paths from Redwater. Two existing scenic trees moved clear of the crossing and smokery. Combat, roaming code and network authority are unchanged.
- Both original house entries had 61 of 61 floor samples with no capsule obstructions. The largest sampled step was 0.31 m at the counting house and 0.24 m at the lodge. Each new interior connected through. Both bridge probes were 48 m across including the landings. The three climbs measured 30.9–31.2 m. Both north and south bank probes connected. All 137 short [lane segments](Lanes.txt) completed. The longest path relative to the direct distance was 1.54×. Some direct hillside cuts remain steep. The nearest straight-line sample on the approach to the southern stair reaches 44° near the side bank. The navigation mesh follows the gentler line.
- **An Unlawful Toll** requires five Outrunners and five Mystics. The bandits cover the gate, yards and watches. **Paid Twice** separates the roll on the north tower from the manifest in the southern camp by 169.0 m of walkable route. **Leave the Cargo** retains any three of six. The shortest ordered three-crate path measured 86.2 m from first centre to last, excluding approach and interaction range. The western crates sit on different levels. Their walking route is considerably longer than their straight-line separation.
- The existing ration book, departure list and counterseal followed their cooking and records locations. The two proof locations are 151.4 m apart on the navigation mesh. Only position fields changed in the four quest definitions. The NPC counts, target IDs, required counts, quest texts, prerequisites, rewards and party rules are unchanged.

## Guard coverage

[Compare the original and current positions](GuardPosts.html). The 26 level 8 Outrunners have a 6 m roaming radius. Ten level 9 Mystics and six level 10 Roadmen have 3 m. The seven new eastern guards cover the yards and bridge approaches. Eight cover the southern road and rear buildings. Nine fill the western ruins and lodge approaches. All use the existing five-minute respawn. No new guards start on the bridges, the stair flights or either recovery bank.

Median distance to the nearest guard in three dimensions fell from 35.7 m to 26.3 m. The new posts are at least 24 m from another home. Placement required a clear standing capsule, a complete path from Redwater, and at least four reachable nearby destinations sampled in eight directions. At level 7 no guard starts inside another hostile's detection radius. That check uses full 3D distance and ignores walls, as the controller does. It cannot rule out multi-pulls during movement. Check the original east yard first in a live trip.

The saved scene passed all 10 targeted EditMode cases in MMOCinderhookTests and EveryHighlandsSpawnResolvesToACombatBuild. The scene survey found all weapons and clothing and no blocked spawn capsules. The spawning, reward and combat code is unchanged.

## Trip estimates and limits

For a level 8 comparison, the three early turn-ins total 1,823 XP and 345 copper per eligible player. Model a 1.65 km return trip including the east approach, records and minimum freight stops, about 228 seconds running at 7.25 m/s. Allow 45 seconds for interaction and turn-in, then ten required fights. The illustrative solo budgets per enemy are 30, 20 and 14 seconds for outdated, ordinary and exceptional gear. For sensitivity, scale combat time to 65% for two and 35% for five. This simple model excludes adds, gathering the group, respawns, competition, looting and recovery. Five level 8 kills at 85 XP and five level 9 kills at 89 XP give 870 XP before party sharing per the [progression standard](../Progression.md).

| Eligible players | Outdated | Ordinary | Exceptional | Personal XP including kills | Guaranteed copper |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 9m 33s | 7m 53s | 6m 53s | 2,693 | 345 |
| 2 | 7m 48s | 6m 43s | 6m 04s | 2,303 | 345 |
| 5 | 6m 18s | 5m 43s | 5m 22s | 2,068 | 345 |

As a sensitivity check, an extra two Outrunners on the same route would give the following totals. This holds distance and recovery time constant to isolate the additional fights. Guaranteed copper excludes random loot.

| Eligible players | Outdated | Ordinary | Exceptional | Personal XP including kills | Guaranteed copper |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 10m 33s | 8m 33s | 7m 21s | 2,863 | 345 |
| 2 | 8m 27s | 7m 09s | 6m 22s | 2,397 | 345 |
| 5 | 6m 39s | 5m 57s | 5m 32s | 2,116 | 345 |

These are projections. Connected player-build runs remain necessary to measure actual pursuit and leash behaviour, shoreline recovery after falls, party congestion, play time, earnings and rendering performance. The navigation tests exercise baked routes and geometry. They cannot prove every fall or live combat situation is safe.
