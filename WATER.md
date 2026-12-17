# Razorcrag water

Open the Highlands scene and choose **Tools → Classic Study → Tour**. The last four stops use the existing Scene view camera. The water group in the Hierarchy is **10 Inland waters**. Oathfire Spring is about 88 m southeast of the player spawn, behind the settlement.

| Tour stop | World X, Z | Water Y | Centre depth | Fall | Approx. extent | Surface area |
| --- | --- | --- | --- | --- | --- | --- |
| Oathfire Spring | 2114, 368 | 52 | 6.69 m | — | 161 × 52 m | 6,025 m² |
| Copperstep Falls | 1579, 524 | 69 | 8.60 m | 24 m | 198 × 63 m | 9,145 m² |
| Reedmere | 844, 1236 | 42 | 9.20 m | — | 221 × 84 m | 13,468 m² |
| Cloudbreak Falls | 1681, 1627 | 55 | 10.00 m | 31 m | 249 × 73 m | 13,206 m² |

Measurements follow the irregular waterline in the pond’s local axes. The mesh extends under dry ground to hide the seam. The Highlands installer preserves existing terrain details and clears submerged or excessively steep cells. Grass 01, Bush 01 and Bush 03 keep their original terrain settings.

Deep teal shifts toward sage and warm gold at the margins. The reeds use olive, straw and copper tones picked to sit against the surrounding dry grass. The 12 trees around the ponds use the full-size grove prefabs and trunk colliders. Edit their positions in the `09 Groves/Pond banks` rows of `Review/ScenicTrees.tsv` and use the standard scenic tree layout tool, then rebake navigation.

## Controls and tuning

- Walk into the shallows. At chest depth, use normal movement and turning. Hold both mouse buttons to swim in the camera direction, or hold right mouse while moving forward. Left mouse alone orbits the view. Release movement to hover.
- Hold **X** to dive and **Space** to rise. Press **Space** at the surface to jump. The camera can cross the surface independently of the character’s head.
- [Blizzard’s swimming controls](https://media.battle.net/documents/wow/WoW-BradyGAMES-enUS-Guide.pdf#page=65) and [Vanilla player notes](https://www.wowhead.com/classic/quest%3D125/the-lost-tools) inform the controls. The movement multiplier follows [normal swim speed](https://warcraft.wiki.gg/wiki/Swim) at 67.46% of run speed. [Classic players disagree on the speed benefit of jumping](https://us.forums.blizzard.com/en/wow/t/has-the-lack-of-water-jumping-been-addressed/181467). This version deliberately allows faster travel during a surface jump.
- The [breath history](https://warcraft.wiki.gg/wiki/Breath) supports 60 seconds before the later expansion change and damage every second after exhaustion. The server checks the head at 1.78 m above the player's feet. Project tuning gives 10 seconds of air back per second above water and charges 20% of maximum health per full second without air. The meter hides at full breath.
- [Land and water aggro](https://warcraft.wiki.gg/wiki/Swim) varies by creature. Cinderhook bandits can pursue swimmers. Other enemies remain land-bound. A land-bound pursuer approaches the bank, stops attacking and waits five seconds before using its existing evade and return behavior. It can resume pursuit if the target returns to land. The five-second wait and twelve-second approach limit are project choices.
- Cinderhook uses the human swim rig. The server guides an engaged bandit to the shore, follows the player at swimming speed and depth, and retraces its route to dry ground on evade. The normal melee range and leash still apply. While swimming, attacks use the upper-body layer.
- The human animation set uses **Swim Idle**, **Swim Forward** and **Swim Backwards**. Pure vertical travel uses SwimIdle. Forward and reverse travel pitch in opposite directions around the hips, with the same directional yaw as land strafing. The animation never steers the capsule. Hold Space to rise, then release and press again to jump at the surface. The existing water speed multiplier and jump boost are retained.

## Authoring another zone

1. Sculpt the basin or shore first. Set the origin of an empty GameObject at the waterline. Add `MMOWaterBody`, keep unit scale, and rotate only around Y. Set half extents, volume depth greater than the deepest point, and the outline. For inland shapes, `Fraction(localPosition) = 1` traces the rim. For a coast, fit the rectangular section to open water and let the land meet or rise above the surface at its edge.
2. Choose **Tools → RPG Clone → Water → Build selected empty body**. This generates a surface mesh with depth sampled from the active terrain, shared materials, ripple and splash emitters, and navigation exclusions. A rectangular exclusion spans the whole section, so keep playable dry routes outside it. Subdivide extensive coastlines into sections. Use `MMOWaterBuilder.Build(body, terrain, height, source, width)` for a waterfall. The source is the local positive Z distance to the lip of the cliff. Fit a rock ledge behind the curve. See `StudyWater.cs` for the Highlands placements.
3. Attach `MMOWaterView` to the gameplay camera and assign the HUD canvas RectTransform once per zone. Use URP depth and opaque textures. Rebuild navigation and save in Unity. Rebuild generated geometry if the shape, waterline or bed changes. The Highlands installer only accepts the original dry terrain scene.
4. Use **Tools → Classic Study → Inspect ponds** for local renders and dry navigation probes in `Library/waters.txt`. **Reopen and audit** checks references and paths across the Highlands. Run `Tools/VerifyUnityGitSource.ps1` before and after serialized changes.

The water materials use the recording’s curved sheet, scrolling noise, UV warp, bend mask, edge and opacity masks, displacement, depth gradient, impact flow and particles. The three 512×512 data textures are deterministic. Run `python Tools/GenerateWaterMaps.py` with NumPy and Pillow to reproduce them. Keep linear texture import. The eddy material is only used at falls. The underwater pass only renders below the surface. The server disables water particles.

## Realm acceptance

Use matching protocol 9 Highlands builds. Protocol 8 lacks the interaction pose in participant snapshots. Protocols 6 and 7 have smaller ponds and different navigation. Protocol 5 predates swimming. Do not mix versions. With two authenticated accounts on separate machines, check these cases in a matching realm.

1. Compare local and remote transitions while wading, diving, hovering, reversing and jumping. Check for position corrections and lingering jump poses. Orbit the camera underwater with the player's head above water and confirm breath stays full.
2. Remain submerged for 61 seconds. Check the owner's meter, first damage tick and replicated health. Surface for two seconds, dive again and verify the partial refill. Check death and re-entry.
3. Pull a land creature to the bank, return before the wait expires, then repeat while staying submerged. Check the wait, loss of aggro and return from both clients.
4. Compare frame time facing both waterfalls and open terrain at the same settings. Check for allocation spikes during repeated transitions. The Edit Mode survey and builds do not measure gameplay frame rate or establish remote behavior.

