# Sailwatch | The road to the exchange

## Building scale and collision standard for all settlements

**Buildings and structures are built to scale. Never resize a structure to fit a plot.** Keep the approved instance's world scale on every axis, including inherited parent scale. Preserve the mesh, steps, collision and doorway dimensions. Rotation must never change the scale. If a different size is essential, commission a separate correctly sized building and validate it before use. This correction reuses the existing buildings.

Choose an approved working instance of each model. Measure its footprint, overhangs, stairs, door swing and player clearance. Move or rotate the building, widen the lot, step the land and reroute the surrounding path to fit. Where a smaller footprint frees ground, continue the adjacent work yard, drainage, planted edge or approach across it. Keep public circulation clear. Never stretch wall sections to close a gap. Move the return or change the number of standard sections.

| Model | Working example | World scale on all axes | Collision |
| --- | --- | --- | --- |
| HouseTwoStory | Oathfire council hall | 1.00 | 331 mesh colliders |
| HouseTest | Oathfire apprentices and Redwater south guildhouse | 1.07 | 59 mesh colliders |
| DrapersRoof | Oathfire drapers' court and Redwater dispatch shelter | 1.00 | Four posts and the roof |

Sailwatch's 20 houses previously had single box colliders spanning rooms. These blocked some arches and missed projecting walls. Preserve the working references' mesh colliders. Test the player controller both ways across every threshold, check solid walls on both sides and review paths after rebaking. A valid path to a nearby NPC alone cannot establish whether a player can enter.

## Survey before editing

I reviewed the project's saved arrival, market, row and aerial captures against the ward assembly, measured building bounds and resident routes. The town already has a strong premise. Grain comes down from the north, teams enter at the south watch, and the millers need the sailmakers on the east road. The exchange should be where those journeys visibly intersect. The fault is in the space between the buildings. The tower, a crate, a cooking fire and a house all meet almost identical ground at 103.89 m.

The requested screenshots were unavailable for this review. These are the references I could check independently.

* In [the Barrens outpost view](https://esports.gg/news/world-of-warcraft/wow-classic-hardcore-realms-now-live-with-permadeath-makgora-and-more/), the low perimeter, tall lookouts, sparse trees and distant red rock read at different distances. The silhouette tells you where the settlement is before any small detail resolves. Give each watch a different foreground and keep the route between them clear.
* In [the Classic Durotar route](https://allthings.how/how-to-complete-report-to-orgnil-in-wow-classic-durotar-quest/), read the changes in open ground around a path, a shelter and a work area. The space people need for an activity helps define its edge. On Sailwatch's much larger bench a loaded cart needs a wide turn, a bucket carrier needs a shortcut and a wall needs neither.
* [Blizzard's BlizzCon demonstration, reported by Blizzard Watch](https://blizzardwatch.com/2016/11/06/wows-level-designers-telling-stories-landscapes/), connects sculpting to traversability and uses texture and lighting to guide movement. This is broader process context. The application here is to vary the setting around repeated architecture. A tower half backed by a bank reads differently from the same tower seen across a busy unloading court.

## Priorities and proposed treatment

| View | What gives away the assembly | Intervention and reason |
| --- | --- | --- |
| South watch looking in | The light track dissolves at the barricades. The entire square tower base and both ends of the timber line stand on bare level soil. | Continue the wheel line through the actual gap. Tuck the blind corner into a stony shoulder, tapering through scrub to the road. Leave the stair side open and frame the view toward the exchange. |
| West and north approaches | Long runs of identical wall have a constant exposed height. The huge northwest rock ends abruptly and the watch repeats against empty ground. | Carry the outcrop down into the west return, let banks rise against selected wall bays and expose shorter ledges along the high side. Keep the northern gap readable across the cart yard. |
| Market and fountain | A single pale clearing gives the fire, every striped canopy and the fountain equal weight. The eye has no line from the gate to Varda. | Recover patches of darker earth between the roads. Widen the tread toward the bank, with broken paving at the public counter and a shaped splash apron at the fountain. Let soot and water distinguish forge, cookfire and well. Keep the crossing open for players. |
| Millers and wainwrights | Four roofs on 15 m centres, repeated buckets and paired stores make the plots look interchangeable. A rock sits isolated inside a jutting patch of vegetation. | Run a narrow shared lane past the frontages. Draw foot traffic around the rock and into individual doorways, with cover gathered on its quiet side. Give the communal pot a fuel supply and break up the regular stock pattern. |
| Stable and grain courts | The carts, rails and stores sit apart from the through road. | Carry interrupted wheel marks to the loading points. Reserve the lightest ground for turns and the hitch. Show what is being hauled with stock seated on existing supports. |
| East loft and work yard | The cloth trade is easy to miss from the road. The adjacent repeated houses have no relationship to the work outside. | Carry the dye colours from the rail to the tailoring stock. Connect the work yard with the well and east road. Frame the back of the loft with the eastern rise. |
| Zone edge | Autumn trees and high cliffs set a strong palette. The missing scale is between the cliff and a grass tuft. | Use the local ironstone, autumn cover and existing earth textures. Group by slope and shelter. Leave sections of wall and open grass untouched so the built edge varies in depth. |

Keep all five watches, original roofs, exits, actors, interaction positions and patrol lines. Check the same views again after baking. Inspect ground contact from close range, verify gates, stairs, services and paths in the saved scene, and check the player build processor and Unity log.

## What changed in the Highlands

The south road now crests at the watch beside a plain woad weigh shelter. Look through the gate toward the exchange above the crossing. Both balcony banners use a plain madder field with linen binding. Keep banners free of crests and symbols. Red bands on the sacks connect the grain stores to the market. The smith's shelter uses plain madder. Stripes remain concentrated around the merchants.

The crossing and fountain sit at about 103.9 m. The exchange rises 2.5 m above the crossing, the west gatehouse 3.3 m, the sail loft 5.4 m and the highest miller's plot 6.6 m. The lower grade between the grain stores and the north watch keeps the wagon road open. The houses turn and shift within their wards. Service NPCs, the weighing register and tower links retain their horizontal positions.

Follow the exchange's west side from the counter to the cart and the uphill lane. The smaller hall gives the counter a forecourt and the carters their own delivery approach. Across the square, the well path now reaches the cloth yard. The diagonal fence turns around the southern loading yard, leaving the workshop arch open. The millers look down a shared slope towards the wainwrights. Their doors have individual paved landings.

All six new trees match the two original town trees at unit scale, including the 2.55 m trunk collider radius. The tree behind the exchange shades the far end of the lane, leaving a view from the west toward the communal pot. Move the trunk to fit the available ground and canopy space when revising the layout.

Look down at the fountain for radial courses, then compare the worn rectangular stones at the counter and well. Small, staggered fieldstones using Redwater's spacing and bevel connect these thresholds to the four approaches. These are painted into the ground, with no extra collision surface. The rail beside the tailoring station carries both local dyes. Sacks stand alongside the carts, leaving the beds empty for loading.

## Source and review

[Plots.csv](../ArtSource/Sailwatch/Plots.csv) records the approved building pivots, orientations, terrace heights and approach points in world metres. The Unity authoring pass and the ground painter read the same file. Use **Tools → Classic Study → Sailwatch → Check building access** in the saved scene to check the controller and building references. The report is written to `Library/Sailwatch/access.txt`.

The saved [Highlands scene](../Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity), Highland terrain, material, control texture, two meshes and navigation asset are the playable result. Opening the scene requires no generation step.

For paint revisions run `python ArtSource/Sailwatch/Exchange.py` from the project root with NumPy and SciPy installed. In the saved Highlands scene use **Tools → Classic Study → Sailwatch → Import ground**. The 256 m tile starts at world X 1824, Z 2196. Red holds contact, soot and water staining, green holds tread, blue holds stone relief and alpha controls the transition to the zone. The terrain shader samples the tile at eight texels per metre. The regular terrain layers carry the broader changes in soil and exposed rock. Review vegetation along any newly rerouted path.

**Shape banks and yards once** is the original bench conversion. It guards against adding the rise twice. The historical district installer and Restyle pass predate these earthworks and rebuild scenery from older coordinates. Use the saved scene for subsequent edits.

`ClassicStudy.Sailwatch.Review()` checks service access from the square, five stair landings, both raised yards, four main approaches, the remote loft and vault, interaction rays, patrols and scene processing. The first pass exposed a collision between Neru and the fuel beside the public pot. Moving the fuel east kept the mail route clear without changing the patrol. These are Unity Edit Mode checks. Connected play, performance on target hardware and a standalone build remain untested.
