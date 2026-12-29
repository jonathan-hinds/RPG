# Highlands death and resurrection

Razorcrag Highlands uses game protocol 53. Upgrade the Linux realm and Windows client together. A protocol 52 server cannot accept this client or preserve the corpse on its next save. The API stores the new checkpoint fields inside the existing character JSON. No database migration is needed. The active [realm release](../Server/README.md) is `dedicated-20261229-deathwalk53`.

## Player experience

- On death the player's equipped body falls using the existing 3.2-second CharacterTest death clip. Release Spirit is available immediately. The realm releases the character after 120 seconds, counting time offline. Reconnecting with zero HP restores the body and current phase. For a pre-53 save at zero HP with a valid Highlands position, that position becomes the body and the countdown starts on login.
- Release sends the spirit to the closer of Oathfire (2085, 49.39, 498) and Redwater (1049, 33.02, 1063) by horizontal distance. The spirit can run and swim at 125% speed. A tombstone marks the body on the world map. On the north-up minimap, a red arrow tracks the body along the rim until the tombstone fits inside the visible area. The arrow stays clear of the zoom, map and mail buttons. Both markers clear on resurrection. The HUD shows distance and compass direction.
- Choose **Resurrect** within 35 metres of the body. The realm checks three-dimensional distance and revives the character where the spirit stands. The radius allows stepping away from a hostile pack before returning.
- Alternatively right-click a Spirit Healer or choose **Spirit Healer** within 5 metres, then confirm. Either healer returns you to the original release graveyard. Both paths reset Rage and restore half of maximum health and mana, rounding up. No sickness, repair cost, durability change or extra waiting penalty applies.
- Party members see the blue spirit while their own world keeps its normal colors. Everyone sees the body until resurrection while the owner is connected. On disconnect the participant visuals leave the scene. The realm restores them from the saved state when the owner reconnects.

## Implementation and reference

The flow and recovery amounts draw on [BlizzardÃ¢â‚¬â„¢s original manual](https://us.media.blizzard.com/manuals/wow/wow-classic-manual-enUS.pdf#page=31). The speed follows [ClassicÃ¢â‚¬â„¢s Ghost spell](https://www.wowhead.com/classic/spell=8326/ghost), and the healer destination follows [Warcraft WikiÃ¢â‚¬â„¢s corpse running description](https://warcraft.wiki.gg/wiki/Corpse_running). The [corpse indicator](https://warcraft.wiki.gg/wiki/Minimap) uses the red directional arrow and nearby tombstone convention. The two-minute timer, range choices, healer recovery amount and omitted penalties are Highland rules. [Sentinel Hill](https://www.techradar.com/news/world-of-warcraft-classic-stress-test-lets-subscribers-play-for-48-hours) and [Southshore](https://www.wowhead.com/classic/es/quest=553/la-venganza-de-helcular) supplied visual references for the cool palette, silhouettes, headstones and fence.

`MMORealmActor` owns death, release, movement resets, the timer and resurrection. Reliable activity snapshots carry the phase, corpse transform, revision and remaining duration. The owner sends an intent and the revision through the authenticated command path. Live poses and input also carry the revision so pre-teleport movement is discarded. A server wall clock is used only to resume offline time. Each client animates an independent visual copy of its current equipped rig. No extra player or combatant is created for the body.

`MMOGraveyard` places the two yards on scene load. The decoration has no blocking colliders and uses the existing walkable terrain. Healers appear to nearby spirits and use HighlandWalker with Cinderweave equipment. The editor menu **Tools Ã¢â€ â€™ Razorcrag Ã¢â€ â€™ Rebuild graveyard art** regenerates the five original meshes under `Resources/RPGClone/Graveyards`. The graveyard shader combines [Local Meshy textures and painted detail](DeathWalk-Textures.md) for stone, metal and timber. The spirit veil runs on the world camera, leaving the HUD and portraits alone.

## Unity visual review

These are posed Unity camera captures in the Highlands, using the production meshes, animation and shaders. They demonstrate appearance only.

| Oathfire | Redwater |
|---|---|
| ![Oathfire graveyard](DeathWalk/OathfireDay.png) | ![Redwater graveyard](DeathWalk/RedwaterDay.png) |
| ![Released spirit at Oathfire](DeathWalk/OathfireVeil.png) | ![Released spirit at Redwater](DeathWalk/RedwaterVeil.png) |

| Spirit view | Living party member's view |
|---|---|
| ![Corpse and returning spirit](DeathWalk/OathfireBody.png) | ![Returning spirit in daylight](DeathWalk/OathfireReturn.png) |

| Carved stones | Fence and lantern |
|---|---|
| ![Gravestones at Oathfire](DeathWalk/OathfireClose.png) | ![Fence and lantern at Oathfire](DeathWalk/OathfireRail.png) |

### Corpse navigation

These Unity HUD previews use a fixed body location and two viewing positions in the Highlands. The same map presenter draws both views. The previews illustrate navigation and do not exercise a live death.

| Out of view | Nearby |
|---|---|
| ![Arrow pointing northeast](DeathWalk/CorpseArrow.png) | ![Tombstone in range](DeathWalk/CorpseNearby.png) |

[World map with the same body marked](DeathWalk/CorpseWorldMap.png)

## Standalone death animation

The first Windows build could not play the non-legacy death clip on a copied rig without an Animator. The Editor accepted this and the posed Editor screenshots missed it. The corrected client attaches a controllerless Animator to the copied rig after all skin bones have been bound. The owner and observers use this same method. The corpse can hold the final pose independently of the moving spirit.

A standalone Windows diagnostic sampled the equipped rig at 0, 0.6, 1.25 and 3.2 seconds. Head height went from 1.33 m to 0.07 m and held there for ten additional frames. This checks animation playback in the player runtime. A connected death with a second observer still needs a live playtest.

![Standalone Windows death clip samples](DeathWalk/DeathFrames.png)

All 104 focused Unity tests passed, including the binding and independent pose check. The release matched the diagnostic on 2,715 methods. Only `MMODeathPresentation.CreateBody` differed from the active realm, with no protocol or content export changes.

## Validation and trip impact

The death flow directly awards and charges zero XP and zero copper. No training, item, equipment, creation template, quest or planner values changed. At 7.25 m/s base speed and 125% in spirit form, a 350 m run takes about 39 seconds and a 700 m run takes about 77 seconds before detours, delay to release and recovery. For the [78-minute example circuit](Progression-validation.md), one 700 m run adds about 1.6% to elapsed time and reduces XP and copper per hour by about 1.6% at equal returns. Waiting for auto-release adds another 120 seconds. Ordinary, outdated and exceptional equipment share these travel costs and recover the same fraction of their own maxima. Death frequency varies with gear. In a pair or party of five the same cost applies if everyone waits. Continuing while someone is dead may exclude that player from kill rewards under normal eligibility rules. These are projections.

For the original release, 99 focused EditMode tests and 21 backend tests passed locally, including the movement codec, both sites, duplicate and stale requests, distance boundaries, save and readmission, art references and corpse marker direction, zoom and button clearance. Strict Windows client and Linux server builds passed with the Local Meshy textures and corpse navigation included. The compiled code comparison matched 2,715 methods across 101 classes, protocol 53, creation templates and content exports. The Windows package contains the graveyard resource key, all five meshes, the death animation, healer robe and all three shaders. The Highlands scene remained clean with 22 roots. The local checks do not establish remote gameplay parity.

For connected acceptance, use matching builds and independent accounts on a test realm. Check lethal melee, drowning, death mid-cast, manual release, the full timeout and logout on both sides of release. Observe the same corpse from a party member and an unrelated character, join or leave the party mid-run, reconnect while walking, and verify that spirits cannot gather, loot, fight or earn living-only rewards. Check both sides of the 35 m and 5 m limits, retry requests with delayed movement traffic, and inspect HP, mana, Rage, location, inventory and corpse removal after both resurrection paths. Repeat the trip in one-player, two-player and full network sessions.
