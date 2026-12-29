# Graveyard textures

The original models in `Resources/RPGClone/Graveyards.asset` share one opaque material. The two maps under [Rendering/Graveyard](../Assets/_Project/Rendering/Graveyard) are runtime dependencies of that material. The Unity editor menu **Tools → Razorcrag → Rebuild graveyard art** reapplies the maps and generates both UV channels. Local Meshy is only needed for new bakes.

## Source and bake

1. The built-in image generator made [PaintedDetails.png](../Assets/_Project/Rendering/Graveyard/PaintedDetails.png) from the prompt below. Unity projected the four tiles onto the existing stone faces, trim, gems and timber. A three-quarter view of each textured model on black became its input guide.
2. Local Meshy ran the **Texture Existing Model** workflow on five OBJ exports, using the prepared guides directly as TRELLIS.2 conditioning. Each input used the existing vertex positions and triangle indices with per-face UVs from Unity’s unwrapper at 0.012 packing margin. The shape resolution was 512, with seed 43, 12 Euler steps and a 1024-pixel bake. The original guides and OBJ files are in the local Meshy input folders under the prefix `Razorcrag_`.
3. Unity packed the five exported BaseColor maps into [LocalMeshy.png](../Assets/_Project/Rendering/Graveyard/LocalMeshy.png). The project uses only those color maps from the exports. All models retain their original geometry and placement.
4. UV0 aligns the painted details with the raised carvings and grain direction. UV1 addresses the unique baked weathering on each surface. The shader blends 42% of the local bake into timber and 36% into stone and metal, with separate illumination for the cut gems.

| Local Meshy output folder | Atlas origin from bottom left | Pixel width and height |
|---|---|---|
| Razorcrag_Sunkenarch_00001 | 0, 0 | 1024 |
| Razorcrag_Palisade_00001 | 1024, 0 | 1024 |
| Razorcrag_Ancestorstone_00001 | 0, 1024 | 1024 |
| Razorcrag_Brokentablet_00001 | 1024, 1024 | 512 |
| Razorcrag_Lanternpillar_00001 | 1536, 1024 | 512 |

## Painted reference prompt

```text
Create a square high resolution hand-painted DIFFUSE texture atlas for the stone and wood surfaces of an original rugged tribal fantasy graveyard in the ochre savannah. Art direction early World of Warcraft Classic, beautifully hand-crafted old school chunky stylized painted game art, saturated warm reflected light, deep dark purple brown shadows, gouache brush bevel highlights, bold edge definition, striking contrasts, extremely artistic. This is a FLAT UV texture sheet 2x2, four exactly equal square tiles, seamless butt joints AT EXACT HALF-WIDTH AND HALF-HEIGHT, NO gutters, no blank space, no background, no perspective. Each quadrant is a single edge-to-edge flat square painted MATERIAL filling the ENTIRE tile.
TOP LEFT: broad weatherworn muted taupe grey ancient carved stone headstone FACE, square, rough broken bevelled rim on perimeter, one central SMALL turquoise diamond gem centered horizontally 1/3 down from top, ancient chiseled tribal angular sweeping wings incised around gem with flanking hooks and faded ochre red paint in recesses, below this a row of chunky rough tiny incised unreadable rune strokes, beautiful chips, irregular painterly stone layering, olive lichen and dusty reddish dirt that collects at bottom rim.
TOP RIGHT: matching square carved stone face, darker slightly blue-grey slate with angular ochre and oxide red painted stepped chevron shapes along left and right edges, a chipped central orcish abstract carved bull skull with broad curving horns in stone bas relief, branching dark cracks with bright chipped edges, subtle weathered moss.
BOTTOM LEFT: one HUGE single close-up horizontal reddish brown old oak beam fills entire square edge to edge. Dramatic wavy carved flowing wood grain and spiral knot holes in chunky tapered brush marks, gold warm scratches, deep splits, large distinct light and dark shapes. Absolutely no metal here.
BOTTOM RIGHT: worn dark hammered forged iron plate with deep blue-black patina and rusty warm edges, wide ornate broad aged bronze engraved bands with brass rivets framing TOP and BOTTOM, chipped facets, decorated with repeating recessed angular ancient tribal diamond designs.
Paint texture directly to edges. No frames outside of textures, no margins. NO writing, no words, no labels, no logos, no watermark. Should read from far away. Avoid realistic noise or grunge photos.
```
