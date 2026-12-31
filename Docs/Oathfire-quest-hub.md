# Oathfire quest hub

## Site audit

The four buildings, the opening view between the watch platforms and the long view back to the school give Oathfire a clear plan. The strongest existing landscape features are the four mature trees behind the roofs. Keep these sightlines and the open gathering space between the cooking fire and the dispatch shelter.

The original height survey sampled the court every five metres. Across most of X 2020–2120 and Z 410–475 the ground was level to a tenth of a metre, at about Y 49.39. The pattern continued past the garden walls. Timber, crates, cooking gear and guard posts met a broad expanse of the same earth. The road read clearly beyond the watch but it was hard to see where to turn for the council, trade or training.

| View | What the supplied references show | Decision for Oathfire |
|---|---|---|
| Waterfront, images 1–3 | A continuous walk connects several doors. Smaller landings explain the change of grade. Tree trunks, a rock and the hill overlap different parts of the repeated houses. | Run worn fieldstone between the stalls and out to the principal stairs. Give the well a separate apron. Bring the local ochre rock through the banks behind the houses. |
| Enclosure, image 4 | The road enters a low point and the perimeter climbs on either side. The distant silhouette is visible through the opening. | Keep the centreline and distant valley visible. Use the original towers to frame the road. Let dirt tracks replace paving as they leave the settlement. |
| Hillside workshops, image 5 | Walls follow the grade. A particular trade is legible at several distances through the building, the outdoor work area and the goods. | Carry cloth from the western roof to the balcony and the folded stock inside. Give the east side a dispatch book and hitching rail. Protect the smithy stairs and the side arch. |
| Gate, image 6 | The formal entrance has paired lights. Soft irregular banks and ground cover interrupt the repeated wall bases. | Reserve the paired porch lamps for the council. Stagger the banks and planting behind the garden walls. Leave the yard entrances and guard routes clear. |

The two-storey halls shared the same porch, balcony and storage vocabulary. The cramped merchant court also had a crate at Runa's live position (2054, 459). The original scene preview understated activity here. Five vendors and seven profession trainers gathered at the western canopy when the session started, leaving the shops empty. The graveyard and Spirit Healer appeared only during play. The gate used two stacked timber platforms and roofs without a walkable route to the top.

## Authoring choices

- The main pavement widens between the stalls. Broken edges, earth tracks, darker footings and wheel marks reflect traffic. Secondary routes use less stone. The terrain material blends back to the zone outside the court.
- The banks rise on the sheltered sides of plots. The flat floors, door approaches, opening spawn and exercise yard remain usable. Clumps of the zone's existing scrub sit against these banks and in protected pockets behind rails.
- The market keeps its two measured post layouts. Braced timber, masonry feet, plain woven cloth and ironwork tie the stalls to the painted timber of the houses. Three loose internal barricades became hitching rails. The outer repair line is unchanged. No heraldic banners were added.
- The merchant's crate moved to the dispatch shelter. Indoor stock sits on existing cases, keeping the circulation space free. The residents keep their existing jobs, quests and patrol schedules.

## Review and maintenance

Open the build scene `Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity` alone in Edit Mode. The new group is under **02 Settlements → 01 Oathfire → Market and doorways**. The original two canopy and three internal hurdle instances remain disabled. The baked scene, terrain, navigation, materials and models ship without running any editor tool.

**Tools → Classic Study → Oathfire → Check court and capture views** writes camera views and access results to `Library/ClassicStudy/Hub`. It also runs the existing doorway and garden checks. **Tools → RPG Clone → NPCs → Check Highland patrols** exercises the patrol routes.

The checked-in ground map is linear control data. Rebuild with `python ArtSource/Oathfire/Court.py` from the project root using NumPy and SciPy, then use **Import ground channels** in the Oathfire menu. The model source is `ArtSource/Oathfire/Market.py` for Blender 5.1. The one-time construction command targets the original level site and rejects an already-built court.

## North road and burial ground

Both towers retain their original positions. Enter from town under the arch. Two flights, broad landings and a guarded gallery give a view back to the market and out along the road. The corner piers carry the timber frame and the window slots follow the stair. The roof tiles, masonry, plaster and wood use the house materials. The west lookout is Korga’s duty station. The supply stack outside the entry distinguishes this side of the gate.

Each tower has one renderer per level of detail, 3,856 triangles near and 1,736 far, with 31 box colliders. The Bristleback reference measures 5,322 and 2,530 with 39 boxes. The walking surfaces use two inclined boxes under the visible treads. **Rebuild north watch** in the Oathfire menu regenerates the shared prefab.

The burial path turns east off the north road. A roofed bell over the original memorial marks the far side of the enclosure. From release, the player faces the healer with the east tower to the right. The open west end leads back to the road. Arrival, healer position, death rules and interaction distance are unchanged. The grave markers and fence retain their decorative, passable behavior.

## Finding people in Edit Mode

The **Highland patrols** scene root contains the seven profession trainers, banker, weapons merchant, seven walkers at stops along their routes and the mailbox. The session reuses these bodies. The schedule and visibility range determine the walkers’ live positions. **Oathfire graveyard** contains the Spirit Healer, visible in Edit Mode and to nearby spirits during play. Existing quest givers and shopkeepers remain under **04 People → Oathfire**. Korga keeps all five offers.

| Workplace | Occupants | X, Z |
|---|---|---|
| West lookout, upstairs | Warchief Korga | 2057.76, 488.28 |
| West shop, indoors | Velara, tailor | 2034.15, 459.6 |
| Northwest cart | Nema, herbalism | 2046.6, 466 |
| West stall | Sella, tailoring · Tavra, leatherworking | 2053.5, 457.7 · 2048.3, 453.2 |
| West trail | Roka, huntsman | 2046, 448 |
| Well | Velra, alchemy | 2052.6, 436.8 |
| Cauldron | Morga, cooking | 2061, 451.7 |
| School forecourt | Ilyra, enchanting | 2067.5, 423.8 |
| Forge | Durgan, inside · Runa Ironhand, outside | 2099.1, 435.25 · 2094, 443 |
| Dispatch shelter | Grakka, supplies · Kavra, skinning | 2078, 457 · 2082.3, 457.6 |
| East turn | Branna, banker · mailbox | 2078, 466 · 2078, 469 |

For fixed service changes update the sites in `MMOPatrolWorld` and use **Align shops and trainers** in the Oathfire menu. **Review north watch** checks both staircases, Korga’s interaction position, the release path and the scene residents. The two installation commands target earlier scene states and are unnecessary on this scene.

## Saved scene checks

Unity reopened the scene with 26 roots and zero broken references. Both towers and the cemetery have complete navigation paths in both directions. A controller using the player prefab’s settings reached both galleries, descended and walked between the burial ground and gate. The largest error at any waypoint was 0.155 m. All six doorway sweeps were clear. The largest measured step was 0.363 m against the player's 0.42 m allowance.

All four patrol checks passed with zero obstructions in 26,183 samples. The wider scene audit reached 862 of 862 actors and interactables, including paths through verified intermediate anchors. Six road samples were outside the 1.5 m navigation tolerance on Canyon Road and Quarry Descent. Those areas lie outside the six changed navigation tiles. These are editor checks. They do not measure player-build frame times or validate a connected session.
