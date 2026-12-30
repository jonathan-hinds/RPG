# Bristleback Lookout

[Unity prefab](../../../Assets/Experimental_ClassicInspiredWorld/BristlebackLookout/Bristleback%20Lookout.prefab) · [Players at both heights](Lookout.jpg) · [Top rail detail](Rails.jpg) · [Side entrance](Approach.jpg) · [Stair exit](Watch.jpg) · [View from the deck](Overlook.jpg)

## Placement

1. Drag **Bristleback Lookout** into the scene. Place the centre pivot on level ground. Allow about 11 × 15 m for the structure and leave room for the approach on the side with the taller tusk.
2. Rotate around Y and keep the scale at (1, 1, 1). The large crossed poles face local −Z. Walk in from local −X beside the taller tusk, then turn toward +Z at the first tread (−1.52, 0, −3.25). Check that the stair meets the soil and all four feet are grounded.
3. The top deck has fixed timber rails on all four outer edges, with six curved tusks supporting them. The stairwell opening, flights and both landings remain open. Players can fall from the exposed edges.
4. Run **Tools → Classic Study → Bake study navigation** after placement. Check that the terrain connects to the bottom of the stairs and the NavMesh continues through both turns to the deck.

Each of the three flights rises 3.9 m on a continuous 2.96 m wide collision surface beneath the split timber treads. The covered deck is 11.7 m above ground.

The lookout uses the camps’ existing timber, hide, binding and bone materials. Both mesh detail levels use the same physical texture scale. No banners or clan emblems are attached.

## Visual and geometry comparison

[First version](Original.jpg) · [Revised tower from the same camera](Side.jpg)

| Measurement | First version | Current tower |
| --- | ---: | ---: |
| Deck elevation | 11.7 m | 11.7 m |
| Overall width including overhangs | 14.65 m | 10.27 m |
| Overall depth | 17.05 m | 14.67 m |
| Near triangles | 70,774 | 5,322 |
| Distant triangles | 11,364 | 2,530 |
| Box colliders | 70 | 39 |

These are mesh and collider counts. Frame time depends on the scene and hardware.

## Standalone checks

[Unity test results](Checks.txt) cover the player controller moving up and down, 635 clearance samples for each of the player and Bristleback capsules, and paths at six rotations using Highlands navigation settings on a level test floor. The tests also check for four upper rail colliders and rail and bone geometry in both mesh detail levels. They exclude live enemy behaviour and terrain at the final site.

To repeat the checks with the Highlands scene open, run **Tools → Classic Study → Bristlebacks → Test standalone lookout**. The report and previews go to `Library/Bristlebacks/Lookout`.
