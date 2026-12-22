# Spell VFX reference

The December 2026 mage revision is the style reference for future spells and classes. These are Unity captures of the revised effects, including the second fire pass. Carry over their sense of weight, material and timing. Give each class its own shapes, motion and palette.

| Ability | What to carry forward |
| --- | --- |
| [Fireball](SpellVFX/Fireball.jpg) | A concentrated turbulent core, a tapering wake, small drifting embers and reflected heat beneath the projectile. Keep the wake continuous with the flame. |
| [Fire Blast](SpellVFX/FireBlast.jpg) | A short flare at the palm and an immediate eruption at the target. Leave the space between them clear. |
| [Flamestrike](SpellVFX/Flamestrike.jpg) | A strong vertical opening settles into scattered jets and glowing cracks. Preserve the visible boundary and let players see through the sustained phase. |
| [Frost Wave](SpellVFX/FrostWave.jpg) | A travelling front leaves fractured ice on the terrain. Uneven clusters of faceted crystals break the silhouette. |
| [Arcane Missile](SpellVFX/ArcaneMissile.jpg) | Staggered charges launch from a crown and curve toward the target. Blue-violet filaments suit this school. |
| [Mage Armor](SpellVFX/MageArmor.jpg) | Curved translucent plates gather around the wearer and draw inward. The silhouette stays readable after application. |

## Art direction

- Fire has **no yellow tendrils**. Avoid orbiting coils, long streaks, hand-to-target wires and hard radial spikes. Yellow-white heat belongs inside the fire. Use broken orange edges and short sparks for motion.
- Shape the effect in world space. Use turbulent volumes, purpose-built moving meshes and depth-aware surfaces. Avoid floating picture cards, obvious primitive shells and sprite sheets as the main effect.
- Give gathering, travel, contact and decay different motion. Match the actual cast duration, damage timing and radius. Reserve the brightest moment for the action a player needs to notice.
- Judge the effect at normal gameplay distance with the project's pixelation and bloom. Compare against the original from the same camera, in motion and on both bright and dark terrain. Check overlapping spells and interrupted casts.

## Implementation

Start with [mage phase routing](../Assets/_Project/Scripts/Runtime/Vfx/MageSpellVfx.cs), [fire](../Assets/_Project/Scripts/Runtime/Vfx/MageSpellVfx.Fire.cs), [arcane and ice](../Assets/_Project/Scripts/Runtime/Vfx/MageSpellVfx.Magic.cs), [pooled rendering](../Assets/_Project/Scripts/Runtime/Vfx/MageSpellRenderer.cs) and [the shaders](../Assets/Resources/Mage). The mage's F6 preference switches subsequent effects locally. Keep the original assets available when trying a new direction.

Follow [multiplayer parity](../MULTIPLAYER_REMOTE_PARITY.md). Drive presentation from existing cast progress, projectile flight and confirmed events. Generate detail locally, reuse renderers, reduce distant detail and keep targeting cues legible. Check the packaged player for shader inclusion. A visual preview alone cannot validate remote gameplay.

## Warrior

F7 changes the local warrior preference for subsequent casts. F6 remains independent. Both use the original prefab path when the graphics requirements are unavailable.

- Avoid repeating a thin glowing crescent across abilities. The first warrior pass used a shared beveled mesh for a hit, a wound, a movement skill and a stance. Players read it as a pasted-on slash sprite. Check each effect from the side and behind the attacker, both at contact and during decay.
- Bash is blunt. A compact blue-white compression rolls outward from the target and throws tumbling metal and sparks. Gouge opens a dark crimson wound, with an uneven spray that falls and breaks apart. Keep the hand accent small. A confirmed tick reopens the wound.
- Charge displaces air at the shoulders and sheds dust and grit along the actual path. Avoid stamped rings along the ground. The impact lifts two banks of dirt. Thunderclap alone keeps the broken lip of its expanding wave, timed to the configured radius, anticipation and expansion.
- Berzerkitis opens in red and settles on the hands. Press the Attack sends light from the feet up the actual animated surfaces. Keep the stance readable after activation, brighten it briefly when the owner attacks and test both buffs together.

See [warrior events](../Assets/_Project/Scripts/Runtime/Vfx/WarriorSpellVfx.cs), [strikes](../Assets/_Project/Scripts/Runtime/Vfx/WarriorSpellVfx.Strikes.cs), [movement](../Assets/_Project/Scripts/Runtime/Vfx/WarriorSpellVfx.Motion.cs), [stance](../Assets/_Project/Scripts/Runtime/Vfx/WarriorSpellVfx.Momentum.cs) and [armor shading](../Assets/Resources/WarriorMomentum.shader). Preserve the mage modes in the shared renderer and shaders. For comparison captures, use separate actors for each buff so the original Berzerkitis hand objects cannot carry into another shot.

## Shaman

F5 switches subsequent shaman effects locally. Recast persistent spells to compare them. F6 and F7 still control mage and warrior effects independently. Keep all original prefabs intact for both the preference and the graphics fallback.

Do not put a common circular ground texture under these spells. A player should be able to tell them apart by where the motion starts, what carries the energy and what remains when it ends. Check the caster, recipient and lingering phase independently from both sides.

- Frost Shock has three distinct beats. Follow the projectile with a cold wake, split a narrow seam of ice in the direction of the hit, then let the larger shards collapse. Only the confirmed slow keeps frost around the moving feet. Check the ankles from both sides on a generic rig as well as a humanoid. The target's torso should remain readable.
- Lightning Bolt draws short arcs from both hands to a high point. Branches continue through the target and extinguish in quick succession.
- Healing Beam closes a bud at the hands. A warm pulse moves through a jade current. Folded leaves unfurl at the torso and lift away, including during a self-heal.
- Earthquake lifts scattered strata as the fault reaches them. Preserve gaps around the caster, and settle the debris before the last cracks fade.
- Water Shield rises on activation and absorption, then drains into three curling breakers. Droplets lift from their crests. Empower Weapon coats the equipped mesh, flares on a swing and releases sparks at a confirmed hit. Check the result after changing weapons.

See [routing and timing](../Assets/_Project/Scripts/Runtime/Vfx/ShamanSpellVfx.cs), [ice and earth](../Assets/_Project/Scripts/Runtime/Vfx/ShamanSpellVfx.IceAndEarth.cs), [storm and healing](../Assets/_Project/Scripts/Runtime/Vfx/ShamanSpellVfx.Storm.cs), [buffs](../Assets/_Project/Scripts/Runtime/Vfx/ShamanSpellVfx.Buffs.cs) and [rendering](../Assets/_Project/Scripts/Runtime/Vfx/ShamanSpellRenderer.cs). Reuse the shared renderer pool and noise texture. Reduce volume samples and fragment counts at distance. Cosmetic detail uses existing local cast, buff and combat notifications and requires no new network events.
