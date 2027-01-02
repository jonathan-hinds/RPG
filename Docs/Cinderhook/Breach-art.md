# The Breach · environment review

## Broken Barricade models

[Compare the five models and three street views](Models/Review.html). These pairs isolate the second pass on the receiving yard. The wider settlement comparisons below start before its construction.

In the supplied Classic dock views, the broad changes in the roofline and the weight of the stair supports read from the water. Smaller braces and individual planks become legible at the landing. The camp fence gets much of its character from the broken line of the whole run. In the gate view, the opening stays balanced while the edge conditions differ on either side. The [interview with Blizzard's environment art team](https://www.engadget.com/2013-01-07-detail-oriented-artist-shows-blizzard-how-its-done.html) also stresses the sense of weight that comes from exaggerated proportions. The test here was to identify the weight, break or load in each model at road distance before spending geometry on its surface.

| Piece | Initial reading | Refinement |
|---|---|---|
| Toll frame | Parallel beams and identical diagonal braces made a straight box across the road. Four matching banners covered much of the joinery. | Lift the ends of the truss, give the inner braces a heavy shoulder and key the cloth bars into the posts. Use the hanging ends to frame the road. |
| Road banner | The cloth grid used most of the geometry. The square post ended in a flat plate. | Taper the timber, expose a wedge above the collar and push the cloth away from the pole. Use four vertical intervals and keep the deep cuts at the hem. |
| Broken rail | Individual tilted boards repeated the same widths. From the fork the break looked like a step. | Keep the high brace intact. Drop a rail out of its seat and let the short boards and leaning end post follow the failure. Keep the grain along the timber even on a sloping cut. |
| Flour sacks | The constant neck and repeated circular caps read as pottery. | Let the heel spread and the gathered top pull sideways. Vary the fill and tilt across five bags. Smooth the linen to the tie and turn the mouth inward. |
| Balance | Two shallow dishes hung under a rectangular crosspiece with little indication of how the beam turned. | Fit a visible axle and iron cheeks, taper the arms and lower the laden pan. Keep the scale frame upright and the suspension in tension. |

**Retained geometry.** The paving follows the ground at each corner, with intermittent edges and staggered courses. The retaining walls already step with the banks. Both remain in their original 24 batches. The shed, smokery, hitch rails, ledges, freight and watch equipment are existing pieces. Their silhouettes and construction match the fort, so they retain their shared meshes. No tree changes.

**Production check.** The five FBXs retain their pivots, scene placement, material sets and existing colliders. Small changes to the visible bounds include the wind in the cloth and the ends of the crossbars. At full detail the 17 placements total 11,027 triangles and 19,033 imported vertices, down from 13,004 and 25,340. There are still 48 submesh instances. These are geometry totals before culling or batching. No frame-time gain was measured. [Unity measurements](Models/After/density.tsv) give 284 pixels per metre for wood, iron and linen and 306 for quarry stone. The red banners retain the fort’s fitted artwork. Their median densities are 167 on the gate and 209 on the post.

Run [weighhouse.py](../../ArtSource/Cinderhook/weighhouse.py) with Blender 5.1 from the project root. It checks the per-model triangle ceilings before exporting. **Tools / Classic Study / Cinderhook / Inspect Breach models** writes fresh comparison views, triangle counts and area-weighted texture densities to `Library/BreachModels`. The archived baseline is under `Models/Before`.

## Before the work

The subject is the occupied freight fort at Final Picket. Cinderhook Hollow, further south, supplies the building kit. The strongest feature here is the choice between crossing the high bridge in sight of the watch and taking a wagon down into the dry cut. Keep that choice visible. The lodge should be the reward for looking up from the upper yard. The red gate cloth is the strongest colour accent and the only one the approach needs.

The six supplied Classic views suggest four useful decisions.

* In 1, the gap over the water makes the tower legible against a band of overlapping trees. In 2 and 3 the long boardwalk unifies a row of quite different depths. Stairs, a cart bay and work surfaces widen it only where people stop. A single material can connect buildings without covering a whole square.
* In 4, the palisade climbs over the shoulder and the road takes the low point. The lookout on the distant ridge stays visible between two nearer masses. Uneven ground carries much of the composition even where there is almost no dressing.
* In 5, the stair, retaining edge and bank change places along the curve. The hill explains why the wall starts and stops. The large vessels, sheltered barrels and little workspace read as one occupation across three scales.
* In 6, the opening and heraldry are balanced. The actual ground line is different on each side. Exposed rock, shrubs and loose blocks break the repetition where people see the wall up close.

These are observations of the images. [Ely Cannon’s account of exterior level design](https://www.bluetracker.gg/wow/topic/us-en/16571962-artcraft-level-design-part-3/) describes a later production process in which terrain shape, texture choice and object placement belong to the same design task.

## Diagnosis and proposed treatment

| View in the saved scene | What gives the kit away | Intervention and limit |
|---|---|---|
| Final Picket, looking west | A long, straight seam runs under consecutive wall braces. The barricades sit on an open apron and the distant ridge parallels the gate roof. | Push an ochre shoulder into one end and tuck a lower broken return into the other. Keep the cloth, spikes and clear view through the arch. |
| Drovers’ square and fork | The camera sees an isolated rectangle of paving rising from the dust. The approach, side tracks and empty ground in front of each porch are very similar in value. The counting house sits in the middle of bare soil. | Let the old stone road surface intermittently from the bend to the bridge. Restore darker ground and irregular islands of grass between destinations. Connect porches with short, quieter footpaths. Retain open fighting space. |
| Smokery below the west watch | A cooking pot is tipped down the steep side of the bench. The racks are separated from the fire by an abrupt slope. | Give the hearth level working ground, a worn route to the meat racks and a supply of split wood under cover. Keep the watch stair clear. |
| Dry cut and high toll | The deck stops abruptly on both banks. Two reused sills overlap at the north end. The smooth cut sides go from cliff to wheel track with little intermediate scale. A crate sits in the bank below the bridge camp. | Fit paving directly to each grade, tie the deck edges to short masonry wings and taper the exposed rock into smaller shelves. Move stranded goods up to a working bay. Keep the opening and both lower exits clear. |
| Winter stores and lodge | Repeated porches face a bare incline. The high tent and lodge read as separate pieces on a mound. The back wall repeats between each pair of roofs. | Hold part of the uphill bench with masonry. Use irregular banks and a few overlapping crowns behind the roofs. Give the stores a worn receiving yard, leaving the ascent and lodge door visible. |

Preserve all building positions, guard homes, quest objects, attack routes, navigable stair flights and both crossings. Use the existing quarry stone, autumn foliage, dark soil and pale grit. Review the same cameras after saving and compare the baked route checks against [the original measurements](BreachRoutes.txt).

## Saved result

[Compare the ten fort views](Breach.html#street). The grading keeps the horizontal positions of the structures and guards. Their elevations follow the new ground. Some freight, the old sill pieces and the trees changed position. The walking surface under the fitted paving remains terrain. The retaining walls have collision. The 24 stone sections contain 18,720 triangles before culling.

| Sample | First expansion | Regraded |
|---|---:|---:|
| Exchange road at X 430, Z 2508 | 110.0 m | 110.0 m |
| West kitchen road at X 337, Z 2497 | 114.2 m | 120.8 m |
| South bridgehead | 110.0 m | 113.6 m |
| Freight track at X 360, Z 2574 | 95.6 m | 94.1 m |
| Lodge origin | 127.6 m | 137.2 m |

[The saved route check](Earthworks/Routes.txt) passed 97 lane segments, 22 through routes, both houses, seven watch decks and nine interaction checks. The east freight climb now starts before the turn. Its 17 m horizontal segment takes 18.7 m on the baked mesh. Both routes remain open. The tree check verifies 20 full-size Scenic Tree instances in the district and surrounding approaches. The scene reopened with 27 roots and 883 unique spawn IDs.

These are editor measurements. Camera clearance during combat, pursuit over the new grades and party traversal still need connected player-build testing.

## The outer approach at Broken Barricade

[Five more comparisons](Breach.html#Arrival) follow the road between the first Factor and Final Picket. The earlier fort work is already present in both sets of approach images.

| View | Before | Design decision |
|---|---|---|
| First Factor | A guard stood on the open road. The first strong sign of occupation was the distant gate. | Frame the road with the remains of a timber toll crossing. Leave the roof off so the higher gate still commands the street. Let the broken fence ends disappear into uneven rock shoulders. |
| Southern fork | The lookout faced an open junction. The porter’s jar was easy to see but had little connection to the post. | Set the short pickets back from the jar. The weapon rack and spare spears belong beside the watch platform. The wheel lane remains wide. |
| North bank | A line of barrels, a barrier and the baker’s jar stood in open dirt. | Put the weighing station beside the traffic. Store flour on raised pallets under the shed uphill. The broken line of barrels separates the working area from the road. |
| South bank | The guard faced a bare apron with no clear destination behind it. | Fit a smokery and meat racks onto a shelf roughly 2.8 m above the road. Use a shallower approach in the middle and let rock show through the steeper sides. Keep the passage through the building open. |
| Exchange | The striped awning was isolated against a cliff. | Connect the barrel line and counter with a footpath. A last pallet under the awning completes the journey of the flour. Leave the road between the rooflines clear. |

The main lane carries the most pale grit. Darker soil, stone on the steep edges and patches of surviving turf separate the smaller paths. The new work uses the Breach’s quarry stone, wood, iron, linen and torn cloth. No tree placements or scale changes are part of this extension.

The first preview left a steep lip at the smokery and too little room between the barrels and the shed. A graded ramp now leads to the smokery. Moving the shed 3.5 m farther up the bank and turning its pallets along the side walls leaves an open passage. [Checks after reopening the scene](Earthworks/Barricade.txt) found routes to all ten guards, through both buildings and along eleven road segments. The exchange and each of the three jars had 24 reachable sight lines. All three nearby Scenic Trees passed the full-size check. These are Unity editor tests. Combat and pursuit still need a connected playtest.
