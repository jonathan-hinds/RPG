# Herbalism in the Razorcrag Highlands

Train with **Nema** by the cart in the northwest yard (X 2046.6, Z 466). Apprentice Herbalism costs 10 copper and occupies one of the two primary profession slots. A character can have Skinning, Herbalism and Cooking together. The trainer grants **Track Herbs** with the profession.

Click Track Herbs in the spellbook or drag the ability to the action bar. The active ability shows nearby available plants as gold circles on the minimap. Point at one for its name and required skill. Press the same ability again to turn tracking off. Like [Find Herbs](https://www.wowhead.com/classic/spell%3D8387/find-herbs), the ability is a toggle for a single resource category. The ability stays learned until you unlearn Herbalism. Its active state lasts for the current realm session. Only one type of resource can be tracked at once.

## Plant guide

![Dawnstar, Mistwillow and Cindercoil in Blender](../ArtSource/Herbalism/HighlandHerbs.png)

| Plant | Habitat | Skill | Yellow | Green | Sites |
| --- | --- | ---: | ---: | ---: | ---: |
| Dawnstar | Open grassland, white flowers | 1 | 25 | 50 | 126 |
| Mistwillow | Near trees, pale leaves and red berries | 1 | 25 | 50 | 84 |
| Cindercoil | Rocky slopes, twisted roots and copper leaves | 15 | 40 | 65 | 74 |

[Dawnstar in the Highlands](../ArtSource/Herbalism/Dawnstar.jpg) · [Mistwillow](../ArtSource/Herbalism/Mistwillow.jpg) · [Hover comparison](../ArtSource/Herbalism/Mistwillow-hover.jpg) · [Cindercoil](../ArtSource/Herbalism/Cindercoil.jpg)

The [Classic Herbalism guide](https://www.icy-veins.com/wow-classic/classic-herbalism-profession-and-leveling-guide) informed the habitats, thresholds, shared plants and tracking behavior. Right-click a plant within five metres, stand still and wait for the [five-second gathering cast](https://www.wowhead.com/classic/spell%3D2366/herb-gathering). No tool is needed. Movement, jumping, combat or Escape interrupts the cast. An unsuccessful pick leaves the plant intact for a retry.

The Highlands uses its own tuning. Success opens the [normal loot window](Character-statistics.md#skills-and-gathering) with one to three herbs. Taking the stack starts a shared 10–15 minute respawn. The realm rolls one delay per successful harvest. Failure starts at 15% at the minimum skill and falls to zero at yellow. A successful harvest awards at most one skill point. Orange gives 100%, yellow gives 65%, green gives 25% and gray gives none. Skill caps at 75. Red indicates insufficient skill.

## Assets and reuse

The [Blender file](../ArtSource/Herbalism/HighlandHerbs.blend) keeps individual plant parts and the original lighting setup. The three [FBX clumps](../Assets/_Project/Art/Herbalism) have a single mesh each. They use an alpha-cutout material with the Highlands bush shader and an original shared texture atlas.

The [five 256 × 256 icons](../Assets/_Project/UI/Icons/Items/Herbalism) use separate painted artwork. The inventory icons show a tied flower bundle, a sprig with red berries and a copper root. The Herbalism trainer icon shows a hand picking a flower. Track Herbs uses a green leaf inside a gold compass ring. Unity supplies slot borders.

The [site catalog](../Assets/Resources/RPGClone/HighlandResources.asset) stores authored positions, headings, scales and references to resource definitions. The realm and client load the same list. Placement uses terrain paint, grade, tree locations, water boundaries, navigation, collider clearance and detail instance positions. There is no runtime random placement. The client creates visuals near the viewer. Hover tint is per renderer.

For another gathering profession, assign a toggled self-targeted tracking ability to the profession and register it in the ability and realm catalogs. Add resource types and sites, optional tool requirements, materials, meshes, difficulty bands, yields and timers. Current site indices are part of the network protocol. Ship matching builds when changing the list. Protocol 17 adds the gathering snapshot, harvest requests, tracking and cast duration.

## Connected acceptance checks

1. Train with two characters. Toggle tracking, drag it to the action bar and check that quest diamonds and the large map remain unchanged. Reconnect to check the learned skill and ability.
2. Compare the same nearby plant with tracking on and off. It should highlight only under the pointer. Hover ordinary foliage and check that it stays unchanged.
3. Try an under-skilled Cindercoil, a distant node and a node across an obstruction. Try moving and filling the last bag slot mid-cast. Verify no partial award or depletion.
4. Pick the same plant from two clients. Verify only one reward, immediate disappearance for both players and absence for a joining player. After regrowth, check the marker returns and old requests cannot consume the new plant.
