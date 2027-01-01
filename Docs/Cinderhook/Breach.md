# The Breach

![The approach to the Breach](BreachAfter.jpg)

[Before the expansion](BreachBefore.jpg) from the same camera. [Across the bridge](BreachRoad.jpg) and [below the span](BreachCut.jpg) show the two ways into the upper fort. Images are editor captures in the playable Highlands.

## Following the wagons

The pale road from Broken Barricade passes under the first pair of red hangings into Final Picket. The original flour exchange, six bread jars, pay chest and upstairs counterfoil stay in place. The five kills for **A Clean Break** can still be made on the approach. The branch beyond the forge leads past the counting house, drovers’ square and cook tents. Look for the second roofed gate over the bridge. The freight track under the arch has an exit at each end and leads to the same high yard. The lodge overlooks the stores from the west.

The two gates divide the traffic instead of closing the perimeter. The collapsed walls allow flanking approaches. The high span is about 14 m above the dry track. Open sheds, meat racks, cauldrons, carts, pitch and armour mark work areas off the wheel tracks. Five bunkhouses, six smokeries, six sheds, three ruined halls and both house models use Hollow’s existing art. Four stair watches and three new North Watch towers join the original sorting loft. The two crossings in Hollow inspired the grade separation here. This basin has no new water.

## Authoring and verification

Find **Sailwatch - Grain Exchange → The Breach - Cinderhook encampment**. The scene, terrain, material and baked navigation are the build inputs. The [layout](Breach.txt) records metre coordinates, headings and road lines for the [one-time installer](../../Assets/Experimental_ClassicInspiredWorld/Editor/SailwatchBreach.cs). Preview and installation expect the earlier saved scene. Both refuse to overwrite an installed camp. Edit existing objects in the scene. After structural changes, run **Tools → Classic Study → Bake study navigation**, wait for the timestamp in `Library/ClassicStudy/baked.txt`, then use **Sailwatch → Bake Breach wear** and **Check Breach** in that menu. Keep road probes in the layout aligned with changes to the lanes. The latter command reopens the saved scene and writes `Library/Sailwatch/Breach-check.txt`.

The new homes use the same profiles, equipment, population credit, loot tables and five-minute respawn as the earlier guard posts. Eleven more level 11 Factors, ten level 12 Glasskeepers and ten level 13 Axleguards bring the combined approach and camp from 18 to 49. The old Glasskeeper by the gate moved inside the wall. Eight displaced wildlife homes moved to the flanks and one boar was reseated. Existing IDs remain in use. Match Highlands client and server on protocol 66.

The [saved route audit](BreachRoutes.txt) found 27 roots, no missing prefabs and 883 distinct spawn IDs, including six training dummies. It checked 97 lane segments, 22 through routes, both houses, all seven added watch decks, the nine interaction rays and hostile homes. The bridge spans 48 m between the two approach samples. The four long stairs measured 31.1–31.2 m. Structure checks sample low vertices on the first mesh of each new bunkhouse, smokery, shed and ruined hall. They cannot detect every possible overlap.

## Level 12 trip projections

Use the western leg of [SailwatchRoutes.py](../../Tools/SailwatchRoutes.py), quests 15–18. Compare its 4.65 km with an optional 515 m loop through the new yards. Assume 4/11/4 kills at levels 11/12/13, or 7/14/6 with the loop. Start at a fresh level 12, process kills by level then hand in all four quests. Use 7.25 m/s, 210 seconds of dialogue and town time, eight seconds per contact for looting and recovery and 20 seconds of ordinary Warrior combat. Multiply combat by 1.33 for outdated gear or 0.83 for exceptional gear and by 0.65 for a pair or 0.35 for five. Each eligible player gets 255 guaranteed copper either way, excluding random loot, sales and costs.

| Trip | Players | Outdated | Ordinary | Exceptional | Personal XP |
| --- | ---: | ---: | ---: | ---: | ---: |
| Direct | 1 | 25m 09s | 23m 03s | 21m 59s | 6,063 |
| Direct | 2 | 22m 12s | 20m 50s | 20m 08s | 5,186 |
| Direct | 5 | 19m 40s | 18m 56s | 18m 34s | 4,647 |
| Loop | 1 | 30m 57s | 27m 58s | 26m 27s | 6,874 |
| Loop | 2 | 26m 45s | 24m 49s | 23m 50s | 5,635 |
| Loop | 5 | 23m 10s | 22m 07s | 21m 35s | 4,874 |

These projections assume continuous party eligibility and no deaths or contention. Test patrol overlap near the picket, escape after a fall, respawns during a return from the lodge, and party credit in connected player builds. The editor route checks measure static geometry and access.
