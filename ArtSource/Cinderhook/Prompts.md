# Cinderhook surface work

Each source below came from one separate built-in ImageGen request. The studio views are individual Cycles renders. The in-world shots come from a Unity camera.

## Materials shared with the existing buildings

The four Unity materials [Stone](../../Assets/House/Stone.mat), [Wood](../../Assets/House/Wood.mat), [Clay](../../Assets/House/Clay.mat) and [Roof](../../Assets/House/Roof.mat) are shared directly. See [fort.py](fort.py) for the matching Blender source paths and repeat sizes. Iron uses a procedural map.

## [Quarry](../../Assets/Experimental_ClassicInspiredWorld/Cinderhook/Quarry.png)

Produce one new square seamless diffuse texture tile, viewed head on. The input is a project art style and colour reference. Create a CONTINUOUS unbroken rough hewn sandstone surface matching the tiny brushstroke textures in the grey taupe centre faces of the reference masonry, muted dusty grey brown, dull dusty pale ochre catches, deep muted umber grey pinholes. Imagine 3.5 metres of uninterrupted stone. Dense hand painted, confident fine angular chipped flakes in subtle clusters, short sharply painted hairline fissures, gritty flecks and variation in several scales of detail. Restrained natural broad tones, slightly rough horizontal chisel marks, subtle cool grey thin strata. Light from above painted into tiny flake edges. Nuanced like early World of Warcraft Classic hand-painted environment art for weathered guards' quarters. Fully tileable on all sides. ABSOLUTELY NO mortar, no blocks, no brickwork, no individual rocks, no rectilinear patterns, no paving, no borders or gradient, no horizon, no giant features or cartoony outlines, no grid, no collage, no labels. One uniform expanse of uninterrupted stone material extending beyond all four edges.

## [Cloth](../../Assets/Experimental_ClassicInspiredWorld/Cinderhook/Cloth.png)

Single portrait 1:2 texture of ancient worn madder red dyed linen. Flat fabric stretched vertically, fills the entire canvas to edges with no background. Wide deep painted burgundy shadow folds going vertically, faded dusty red highlights, fraying diagonal stitched repairs and small abrasions, soot and grime at the bottom. Restrained rustic, no logos, absolutely no graphics, no sign, no crest, no symbol, no border. Nothing except the cloth surface. Original hand painted stylized fantasy MMORPG game art influenced by the painterly low-poly World of Warcraft Classic aesthetic. 2004-era bold shape design, high value contrast, thick deliberate brush marks, exaggerated surfaces, painted-in ambient occlusion, sharp hand-painted details, no photorealism, no text, no collage or grid of images.

## [PitchGuide](PitchGuide.png)

One isolated stout fantasy ceramic tar jar game prop centered fully visible on pure white. Orthographic near front view from slightly above. Roughly 1.26 times taller than wide, small broad cork, short neck, small lip, bulging shoulders, straight sloping sides narrow towards flat base. Rusty riveted dark iron rim and one thick blackened iron hoop around the widest middle point. Deep burnt sienna, chipped ochre slip, cracked patina, dark tar dripping down one lip onto the belly, tar-stained foot, heavy expressive golden highlights, uneven brushstrokes. No labels, no symbols, no handles, no shadows outside. Original hand painted stylized fantasy MMORPG game art influenced by the painterly low-poly World of Warcraft Classic aesthetic. 2004-era bold shape design, high value contrast, thick deliberate brush marks, exaggerated surfaces, painted-in ambient occlusion, sharp hand-painted details, no photorealism, no text, no collage or grid of images.

## Pitch jar

Local Meshy workflow 03 used the Blender jar with [this reference](PitchGuide.png) for the texture stage. The exported [mesh](HollowTar.glb) carries the UVs used by [the finished surface](../../Assets/Experimental_ClassicInspiredWorld/Cinderhook/PitchJar.png). Seed 43, 12 Euler steps, CFG 1, 512 shape resolution, 1024 texture bake.
