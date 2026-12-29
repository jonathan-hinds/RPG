# Briarwind coast study

Open [Briarwind - Coast Study](Scenes/Briarwind%20-%20Coast%20Study.unity) alone in Edit Mode. Use **Tools → Briarwind** for eight Scene view bookmarks. These turn on lighting and fog and hide gizmos. [The road fork](Review/Fork.jpg) is the opening camera view.

Briarwind is a working name. This 768 × 768 unit terrain study has no actors, gameplay connection, buildings or props. The southern cut suggests an arrival from Razorcrag’s north passage. The original layout takes its cue from the [Classic Hinterlands](https://warcraft.wiki.gg/wiki/Hinterlands_%28Classic%29) transition from enclosed pass to wooded hills and a trail down eastern cliffs. The west fork loops through the uplands. The east fork descends to a shingle beach and tidal rocks.

## Trees

Drag variants from **Trees/Prefabs** onto the ground at scale 1. Place the pivot at soil level. The trunk is already extended downward. Extra sinking moves the TreeTrunk capsule and crown with the tree. Source files in **Source~** open directly in Blender 5.1. Unity ignores that folder and imports the two-mesh FBXs from **Trees/Models**. The Blender materials preview packed images. Unity supplies the final triplanar bark shading.

| Tree | Reference scenic model | Height above soil | Crown X × Z | Below soil | 12 × 12 cards |
| --- | --- | ---: | ---: | ---: | ---: |
| Alder | 1 | 49.20 | 36.45 × 38.13 | 16.8 | 117 |
| Oak | 2 | 49.05 | 49.88 × 52.68 | 18.0 | 168 |
| Laurel | 3 | 50.76 | 59.52 × 49.31 | 11.2 | 192 |

Each tree has a bark renderer, one merged double-sided cutout crown and a 16-unit trunk capsule centered 6 units above the pivot. Radius is 2.55 for alder and laurel and 2.9 for oak. Each 256² crown map covers 12 units per card. The bark uses 1024² over 4.9 units.

## Terrain and cover

Both terrain tiles use separate local materials with Razorcrag’s shared **Highland strata** shader, original slope thresholds, triplanar blending and randomized sampling. Imported ground textures are 1024². Meadow repeats every 7 units, Hay every 9, Trail every 8 and Crag every 23. The new shingle uses 3.2 units so the coastal pebbles stay small. The **Strand** material substitutes shingle in the fourth channel. Cliff shelves reuse the six Highlands shelf meshes with a local material. The sea uses the project’s MMOWaterBody, Coast material, wave and immersion assets, with a denser depth mesh near the shore.

**After painting terrain layers**, use **Tools → Briarwind → Refresh terrain paint**. The shared shader expects a 3072-unit world mask. This command packs the two tiles into Terrain/Textures/Paint.png at the original 1.5 units per sample. Keep the tile origins and layer order fixed for this study. Moving into the playable world will require remapping that mask and rebuilding coastal depth and navigation for the final layout.

Sedge and fescue use the grass 01 three-card mesh layout with 512² textures. Rowan and heather use the upright bush 01 and 03 layouts with 256² textures. They are painted mesh details using the shared cover profile, instance count scatter, 16-cell patches, 0.36 density, 220-unit draw distance, 30° limit and original jitter and wind settings.

Heather uses a local width and height range of 1.4–2.8 on both tiles, 30% smaller than the original 2–4 range. Set its pivot at soil level. The mesh extends 12.5% below the pivot to hide the narrow base. At 0.36 density, 317 of 474 plants have another heather within 5.5 units. The other 157 are more dispersed. [Heather hillside](Review/HeatherHillside.jpg) shows the spacing. [Player comparison](Review/HeatherScale.jpg) shows about 1.8 units of a 2.06-unit plant above ground beside the unequipped player model, which appears only in the screenshot.

## Woodland palette and grass

The [Classic landscape reference](https://warcraft.wiki.gg/wiki/File:Hinterlands_landscape.jpg) informed the warm earth, olive clearings and blue distance haze. The darker woodland floor and straw areas use new Meadow and Hay textures at the same world scale. Foliage color changes are on the local Unity materials. The shared shaders and Razorcrag assets are unchanged.

Unity Terrain detail counts use the same 0.36 draw density in a 40-unit radius. These are counts of placed grass instances within the circle, including those outside the camera view. The two grass layers are counted together.

| View | Center X, Z | First pass | Revised |
| --- | --- | ---: | ---: |
| [Valley fork](Review/Fork.jpg) | 167, 389 | 112 | 493 |
| [Heather and sedge](Review/Wild.jpg) | 214, 371 | 194 | 693 |
| [Golden hollow](Review/Copse.jpg) | 224, 324 | 275 | 785 |
| [North passage](Review/Valley.jpg) | 220, 236 | 124 | 453 |

Razorcrag reference samples at (2182, 520), (1170, 1410), (2144, 2308) and (2240, 485) yielded 490, 772, 792 and 352 instances. The two zones have different terrain. These samples are a visual density reference, not a performance benchmark.

[Blades at player height](Review/Grassbank.jpg) · [In the trees](Review/Wood.jpg) · [Hillside](Review/Shade3.jpg)

## Review checks

Unity reopened the scene with eight roots and 62 linked trees. Samples along the main road and its beach connection cleared the terrain and obstacle checks. The road reached 18.8° and the 672-unit beach sample reached 13.7°, with at least 1.48 units above still water. Checks used an upright capsule with 0.48-unit radius against scene obstacles. These are editor measurements. No player session, navigation bake or network playtest was performed.

[Entry](Review/Valley.jpg) · [Pass from above](Review/Vista.jpg) · [Three crowns](Review/Crowns.jpg) · [Ground cover](Review/Wild.jpg) · [Dry meadow](Review/Copse.jpg) · [Cliff road](Review/Coast.jpg) · [Beach](Review/Bay.jpg) · [Texture prompts](Source~/Texture%20prompts.md)
