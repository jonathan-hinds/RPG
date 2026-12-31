# Redwater environment review

Redwater is a working crossroads. The first landmark on the road from Oathfire should be the east watch. Once inside, look for the well and council porch, then the two trade fronts. The canyon road, north pass and road back east need to read clearly from either side of the square.

## Audit of the live scene before the pass

The survey used matched views from the active Highlands scene in Edit Mode. Road bends, renderer bounds, grounded object positions and the routes in MMOHighlandPatrols were checked against the images. The older Redwater gallery predates the current buildings.

| Location | What gave away the kit | Design response |
| --- | --- | --- |
| East cut | The last house, platform and sheer bluff stood apart on the same bare grade. The large canopy read like another stall. | Step down from the bluff in ledges and smaller stones. Frame the entry with the new watch and the yard wall. Keep the turn visible. |
| Canyon road | The giant tree and inn framed the skyline, but the tower had no intermediate forms at its base. | Bed the western flank into the tree bank. Move the watch 1.8 m west to clear the wall. Face the stairs north toward the road. |
| North pass | The large bones, short barricade and third platform each stopped at flat dirt. | Let the bones emerge from a spur and expose a gap in the brush. Turn the tower entrance east toward the trail. Preserve the original pass between the obstacles. |
| Council and well | Almost continuous pale dirt gave the same visual weight to the road, the well and the building edges. | Keep the most continuous paving between public thresholds. Darken the joints near the buckets and interrupt the stone at wheel crossings. Keep the centre free of obstructions. |
| Inn, smithy and dispatch | The same canopy treatment appeared at the three work fronts. Separate props provided little indication of what each space was for. | Use a warm cookhouse, a plain blue guard shelter and a striped dispatch roof. Group provisions with the cauldron, rolls with the guard stores, and a hitch and books with the carts. |
| Cloth hall | Meat hung beside the cloth trade. The frontage and open dirt did little to lead into the registry. | Move that rack to the cookhouse. Carry the cloth from the loading side of the caravan store to the market counter and the inn balcony. Leave the centre of the stair clear. |
| South yards | Repeated walls, exposed corners and tile roofs made the independent plots easy to spot. | Raise the outward slopes behind them, soften selected wall ends, and reserve clear gaps for the guild entry, graveyard and loading routes. |

## Lessons from Classic

In the [Sen’jin gameplay frames](https://allthings.how/how-to-complete-report-to-orgnil-in-wow-classic-durotar-quest/), the lighter ground widens at a door and turns around water. Trees gather against a rise. A cooking fire and small pieces of equipment sit off the walking line. The roof, slope and activity share the same space. [Blizzard’s level designers describe](https://blizzardwatch.com/2016/11/06/wows-level-designers-telling-stories-landscapes/) guiding players with textures and light, then using everyday details to suggest who lives there.

Redwater borrows that relationship. Vela’s water run, Jorr’s work yard and the courier road set different widths of wear. Repeating the watch is deliberate. Each approach sees a different face of it against a different slope. The shared tiled roofs, local stone, ochre soil and autumn cover continue the Highlands palette. Cloth uses solid dyes, stripes and edge bindings without heraldry.

## Second pass

The first furnishing pass spread attention across shelves, rugs, lamps and tables. It also introduced simplified shapes with hard seams and very little wear beside the much richer wood and bindings of the existing equipment. A second trial with fewer of the same objects still looked inconsistent at character height. The saved pass removes those meshes, including the freestanding sign, trough, bench, drying frame and stone rings.

The six supplied views informed these decisions.

* **Lakeshire, images 1–3.** At a distance the shoreline, tree crowns and roofline carry the composition. Closer in, the docks lead to a stair. Goods gather at the ends of those movements. Here the street opens into the well court, with the smaller loads beside doors and carts.
* **Palisade, image 4.** A low rise backs the fence and a clear gap marks the path. Redwater’s watches face the approaches, with brush and exposed stone on the uphill returns.
* **Thelsamar, image 5.** The large cask identifies the place. Smaller barrels, steps and people give it scale. Redwater keeps the great trees and horns as its large shapes. The same casks and cases recur at their working size.
* **Gate, image 6.** The wall courses hold their size across the towers. Grass, shrubs and loose stone gather at the footings on either side of a clean walking line. Nothing from the heraldry is used.

The [level design panel account](https://blizzardwatch.com/2016/11/06/wows-level-designers-telling-stories-landscapes/) describes revising the ground, aiming sightlines and using paint and light to signal routes. [Blizzard’s Classic restoration account](https://worldofwarcraft.blizzard.com/en-us/news/22646759/restoring-history-creating-wow-classic-panel-recap) gives an example of how mismatched terrain and object placement affected the original world. The dimensions below are project measurements.

Oathfire's council and cloth rooms use the same cases with different loads. The Redwater rooms reuse their source models and the existing counters. The comparison uses the player in starting gear, with a 2 m controller. A case is about 1 m high, a cask 1.1 m and the spear tub 1.8 m including the spears. A tower wall uses a 3.20 m stone repeat. The tower's timber and clay repeat at 3.60 and 3.45 m. The paving centres now average 0.57 × 0.405 m apart, down from 0.88 × 0.70 m. The terrain shader retains the zone's underlying soil and path texture scales. The only new texture is a single continuous ground control map.

## Working in Unity

The saved scene contains the authored result under **02 Settlements → 02 Redwater → Crossroads and wards** and **Households**. The common tower source is Oathfire / North Watch.prefab. The linear terrain control texture lives in the Redwater folder beside Oathfire.

- Run `python ArtSource/Redwater/Crossroads.py` from the project root with NumPy and SciPy, then choose **Tools → Classic Study → Redwater → Import ground** to regenerate the local paint. Red holds contact and wear, green holds compacted traffic, blue holds broken stone relief and alpha feathers the tile. The shader samples the map inside its world bounds.
- **Build crossroads** is the one-time conversion of the earlier settlement. It checks for the original site and rejects a second installation. Use **Review town** for matched captures under `Library/ClassicStudy/Redwater`.
- **Furnish houses** replaces the generated Households group and positions the associated street equipment and verge cover. The navigation bake excludes Factor Sorra’s character capsule from static geometry. Her runtime character collision policy and position are unchanged.
- **Check material scale** measures the transformed surface UVs and renders the player and starting gear through the scene camera settings. The report and captures are under `Library/ClassicStudy/RedwaterRooms/Scale`. Interpret UV repeats only for tiling surfaces. The texture width divided by density on a uniquely unwrapped case does not represent a plank width.
- Following geometry changes, run **Bake study navigation** and wait for the new `Library/ClassicStudy/baked.txt` timestamp. **Reopen and check town** checks saved references, customer access, two-way routes, player capsule stair traversal and patrol samples against the new colliders. **Validate encounters** checks paths and encounter data for the region.
- These are editor checks. Runtime services, multiplayer interaction and rendering performance in a connected build require a separate playtest.
