# The Bristleback camps

[Standalone lookout tower and placement guide](Lookout/README.md)

[Compare the new assets](Kit/Review.html) · [Compare the roads](Trails/Review.html) · [Compare the camps](Review.html) · [See the three sites together](Review.html#Link) · [Check the routes](Routes.txt)

![The shelter at Banner Hill with the player in starting gear](Kit/After/Ridge.jpg)

## Materials and construction

The [kit comparison](Kit/Review.html) shows the latest art. Press B to switch between the two passes in 16 matching views. The last view is the existing Furnace gate for reference. The camp and road galleries below are earlier records of layout and placement.

The first pass mapped a full wood texture to a metre of timber. Across the tapered tips it also used the circumference of the root, compressing the grain where the bone narrowed. The roofs used fixed UV spans on skins of different sizes. The new meshes unfold each pair of triangles along its shared diagonal. A guide follows the cut of each panel or the length of a pole. The existing Furnace shader compensates for uniform placement scale. Keep the original materials, individual texture files and uniform transforms.

| Surface | Repeat | Median texels per metre | Visual check |
|---|---:|---:|---|
| Timber | 3.60 m | 284 | [Grain follows poles and rails](Kit/Review.html#Fork). End cuts sample a separate 1.80 m texture at half the resolution. |
| Rawhide | 3.60 m | 284 | [Compare the canopy panels](Kit/Review.html#Canopy) with the [double shelter](Kit/Review.html#Shelter). Raised seams and folded edges carry the wear. |
| Lacing and fleece | 1.80 m | 284 | [Check the eyelets and frame](Kit/Review.html#Pelt) beside the bucket. The binding profile and overlapping turns follow the joint. |
| Bone and root | 3.35 m | 306 | [The stripped carcass](Kit/Review.html#Remains) has dark sockets and split ends. [Spare spears](Kit/Review.html#Spears) have shorter shafts, grips and faceted tips. |

[First measurements](Kit/First.txt) and [current measurements](Kit/Scale.txt) cover all 134 placements of 14 new models. The check uses triangle area and both principal directions. Both detail levels stay inside the Furnace diagnostic range of 240–330 texels per metre and 1.15 maximum stretch to the precision shown. The comparisons use the player prefab in Orc Warrior starting equipment with the preview enlargement off, a 60° field of view and an 8.5 m orbit. Closer views have their orbit marked. These are Unity editor captures.

The detailed models total 473,346 triangles over all placements, up from 239,056. The simplified models total 82,130. These sums describe the entire set across the map. Actual frame cost depends on visibility and quality settings. **Distance mesh** at Banner Hill and Western Probe shows the simplified mesh from the same close camera. The automatic switch is set at 15.5% relative screen height with the previous 2.7% cull. The [builder](../../Assets/Experimental_ClassicInspiredWorld/Editor/BristlebackKit.cs) updates both levels under **Build hide and bone kit**. **Check kit scale** measures both levels and writes fresh views under Library/Bristlebacks/Finish.

## In the saved scene

All ten camps have a new rib shelter. A further one stands at the fourth Den picket. A low shelter has one bed, a taller one has two. Leaning screens, stretched skins, sheltered stores and the existing cauldrons give each yard a purpose. The shelters have open fronts. The hide panels on the old canopies are visual windbreaks and have no added collision. The shelters, racks, loaded drags, stake screens and exposed ledges have collision.

The [first pass](Review.html#Downhill) left 14 small roadside finds across the Highlands, including the Den. Most were below the grass line or too far apart to see the connection. The [second pass](Trails/Review.html) keeps them and adds 105 pieces in 43 groups along the roads between the ten camps. The gallery starts on the western bend. Use B to compare each of 28 camera positions with the first pass. The 17 additional angles show the finished roads.

## Between camps

| Route | Road length | New groups | What to look for |
|---|---:|---:|---|
| [Hide Thieves through Bone Market to Raider Gate](Trails/Review.html#0-16) | 224 m | 6 | Skins, a stripped kill and meat drying near the market. Unloaded weapons and a torn rail mark the climb beyond it. |
| [Western Probe to Spear Line](Trails/Review.html#2-17) | 128 m | 4 | A spear rest beside the old drag, a kill across the bend, abandoned cover and spare shafts. |
| [First Orders through Banner Hill and Ledger Guards to Horn Sentries](Trails/Review.html#3-20) | 513 m | 14 | Supplies lost on the road, hides sorted on the hill and broken stakes below the watch. |
| [First Orders through Hidden Line to Horn Sentries](Trails/Review.html#6-24) | 788 m | 18 | Tools under the trees, a ruined lookout and scattered remains on the exposed ridge. |
| [Turn off at Ledger Guards](Trails/Review.html#8-19) | 80 m | 1 | A short thorn barricade marks the approach to the vault. |

The groups alternate between shoulders. The main road has the busiest hauling sites. On the back route, longer stretches of bare ground separate the hunting sites. Short patches of trampled soil link the work areas to the track. Fires, sleeping shelters and lookouts still belong to the camps. No banners, new enemies or interactions were added.

In Unity, expand **Bristleback trails** to edit a single group under its named road. **Check saved roads** reopens the saved scene and runs the road, home and quest checks. The [road survey](Trails/Survey.txt) includes placement coordinates. The navigation checks passed at all 587 road samples. No new collider intersected the test capsule at the center or two metres either side.

## Field audit before the pass

I photographed the ten camps along their local entrance axes and looked down on the same ground from 47 m. The first eight pieces repeat at exactly the same offsets in all ten. The larger sites add the same nine pieces, including a horned skull at the foot of a platform. Three towers have a second roof. The ground survey shows why changing the vista behind these pieces has so little effect. Across the middle 64 metres of Bone Market, Raider Gate, First Orders and Spear Line, the height samples at eight-metre intervals are identical to a tenth of a metre within each site. The posts already penetrate the soil by about 8 cm. Sinking them further would do little for the silhouette or the exposed edges of these clearings.

There is no sheltered side to the open canopies. The crates form an identical line next to the cauldron. The foreground is often a single wash of yellow, even beneath the fire. The same transition from road to shelter occurs in a wooded pass and on an exposed hill. The clear central space is valuable for combat. Keep it, and spend the detail at its margins.

### What the three supplied views show

1. The road bends between two unequal clusters. The skyline changes from one roof to the next because the hill hides their bases to different heights. The fence disappears into grass at its ends. Bring a low bank up to a shelter or a fence end and let traffic interrupt the grass.
2. The rock face does the job of a wall. The dark ground inside the pen describes what happens there. A separate, higher fire gives the eye somewhere to go beyond the fence. Use the existing variation between roofed and open platforms. Vary the compacted ground according to use.
3. A projecting entrance and a tree on opposite sides frame the distant route. Little is needed in the middle. Keep a clear sightline past the nearest sentry and let a distinctive edge identify the place.

These are observations of the references. [Ely Cannon's account of building Warcraft landscapes](https://www.bluetracker.gg/wow/topic/gb-en/16571962-artcraft-level-design-part-3/) describes the same designer shaping the land, blending its textures and placing the vegetation with gameplay in mind. That account covers a later expansion. The supplied Classic views guide the composition here.

### Site proposals

| View | Problem in the approach | Design response |
|---|---|---|
| [Hide Thieves](Before/camp0.jpg) | The solitary canopy exposes a row of cargo against the tree. | Gather stolen hides on the tree side. Keep the track to the meadow visible. |
| [Bone Market](Before/camp1.jpg) | The skull is the only bone on a very broad yard. | Use a second, smaller group of worked bone at the skinning side. Link the two work surfaces across the court. |
| [Raider Gate](Before/camp2.jpg) | The entrance has two straight, disconnected rails above the water. | Give the inner ends unequal tusks. Let one outer end die into the bank and keep the water view. |
| [Western Probe](Before/camp3.jpg) | The exposed back of the lean-to makes it read as a frame. | Screen one side against the rise, with low bedding. Leave the open flank facing the lowland. |
| [Spear Line](Before/camp4.jpg) | The high lookout and the cliff are separated by bare, level dirt. | Carry a tongue of scree down from behind the tower. Emphasise the prepared weapons. |
| [First Orders](Before/camp5.jpg) | The open platform and the stores read as unrelated piles. | Give the platform a sheltered flank and a worn turn from the fire. |
| [Banner Hill](Before/camp6.jpg) | The lookout lacks a legible skyline marker. | Break the skyline with the exposed ribs of a sleeping shelter. Use a short windbreak uphill. |
| [Horn Sentries](Before/camp7.jpg) | The tower swallows the silhouette of the loose skull. | Echo the horn at the opposite end of the line, below the lookout. |
| [Hidden Line](Before/camp8.jpg) | Repeated dark beams disappear into the cliff shadow. | Break the base with irregular low stone, pale lashings and a partly screened back. Preserve the low profile. |
| [Ledger Guards](Before/camp9.jpg) | The stockpile sits in full view beside a very open route. | Tuck stores toward the shelter, use the existing stone as cover and leave the through route clear. |

The Furnace kit includes fixed industrial buildings, pottery, a heavy clay wall, a gate, rib lashings, bedding and small footing stones. Use the portable hides, buried heelstones and individual bone supports where they fit. Retain the Bristleback timber kit. Stretch patched hides between the posts and reuse animal ribs as roof supports. Keep the shelters free of symbols, flags and other heraldry.

## The eastern Den

[Outer pickets](Before/east2345.jpg) · [South shelf through the trees](Before/east2390.jpg) · [Inner post](Before/east2440.jpg) · [Mouth](Before/east2485.jpg)

The five Invaders groups are separate from the ten northern and western layouts. The first four use the same shelter behind a plan, alternating between platform and weapon rack. The road runs past them with few signs of anyone leaving it. Keep those bends and the wooded skyline. Cut short, individually angled tracks to the existing supplies. The fifth group has no canopy. Here the cave roof is the shelter. Let the trail pass between the existing carcasses and pool around the stores. Use small bone and hide details to link it back to the outer pickets. Preserve the cave opening, floor, command cache and all five plan positions.


## Authoring and verification

The [scene](../../Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity) owns the placements. Each affected camp has a **Hides and footings** child. The [new kit](../../Assets/Experimental_ClassicInspiredWorld/Bristlebacks) uses Furnace materials. The individual lashed ribs, sleeping hides and heelstones are instances of the original Furnace prefabs. The existing Highlands terrain stores the changes to height and detail density. Its material uses a tiled local soil mask for compacted paths, rock, contact shade and the feathered return to the original ground.

The Unity editor commands live under **Tools → Classic Study → Bristlebacks**. **Survey** writes fresh captures to Library/Bristlebacks. **Check routes** logs paths in the open scene. **Repaint soil** regenerates the local maps. **Rebuild camp structures** replaces the generated groups, reapplies the configured store and fence adjustments, rebuilds the kit and repaints the soil. Preserve any independent changes to those groups first. **Dress original camps** is for the original undressed scene only. Use **Save and bake** after structural edits. Wait for the navigation update before running **Reopen and check**.

[Before](Baseline.txt) and [after](Routes.txt) list identical IDs and positions for all 81 Bristlebacks and the six quest objects. One additional roaming sample is reachable at home 044 near Bone Market. All other roaming counts match the baseline. All six objects have direct paths from Oathfire. As in the original scene, a single navigation query from Oathfire fails at seven outlying camp centers. The road checks through Redwater and Sailwatch and the local routes to all 15 site centers pass. The scene reopened with 24 roots and no missing prefab instances. These are static Unity navigation and collision checks. No connected playtest was run.
