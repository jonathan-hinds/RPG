# Spell VFX reference

The December 2026 mage revision is the style reference for future spells and classes. These are Unity captures of the revised effects, including the second fire pass. Carry over their sense of weight, material and timing. Give each class its own shapes, motion and palette.

| Ability | What to carry forward |
| --- | --- |
| [Fireball](SpellVFX/Fireball.jpg) | A concentrated turbulent core, a tapering wake, small drifting embers and reflected heat beneath the projectile. Keep the wake continuous with the flame. |
| [Frostbolt](SpellVFX/Frostbolt.jpg) | Fragments gather at the hands and align into a pointed lance. A hollow, luminous heel keeps the projectile readable from behind. The [impact](SpellVFX/FrostboltImpact.jpg) scatters ice across the incoming path. Only the confirmed slow leaves frost at the feet. |
| [Fire Blast](SpellVFX/FireBlast.jpg) | A short flare at the palm and an immediate eruption at the target. Leave the space between them clear. |
| [Flamestrike](SpellVFX/Flamestrike.jpg) | A strong vertical opening settles into scattered jets and glowing cracks. Preserve the visible boundary and let players see through the sustained phase. |
| [Frost Wave](SpellVFX/FrostWave.jpg) | A travelling front leaves fractured ice on the terrain. Uneven clusters of faceted crystals break the silhouette. |
| [Arcane Missile](SpellVFX/ArcaneMissile.jpg) | Staggered charges launch from a crown and curve toward the target. Blue-violet filaments suit this school. |
| [Petrify](../Assets/_Project/Scripts/Runtime/Vfx/PetrifyVfx.cs) | A violet seal holds a block of basalt above the target. Let the smoke part before the drop. The landing throws dust sideways. The second puff reveals the actor already free to move. |
| [Mage Armor](SpellVFX/MageArmor.jpg) | Curved translucent plates gather around the wearer and draw inward. The silhouette stays readable after application. |

## Art direction

- Fire has **no yellow tendrils**. Avoid orbiting coils, long streaks, hand-to-target wires and hard radial spikes. Yellow-white heat belongs inside the fire. Use broken orange edges and short sparks for motion.
- Shape the effect in world space. Use turbulent volumes, purpose-built moving meshes and depth-aware surfaces. Avoid floating picture cards, obvious primitive shells and sprite sheets as the main effect.
- Give gathering, travel, contact and decay different motion. Match the actual cast duration, damage timing and radius. Reserve the brightest moment for the action a player needs to notice.
- Judge the effect at normal gameplay distance with the project's pixelation and bloom. Compare against the original from the same camera, in motion and on both bright and dark terrain. Check overlapping spells and interrupted casts.

## Implementation

Start with [mage phase routing](../Assets/_Project/Scripts/Runtime/Vfx/MageSpellVfx.cs), [fire](../Assets/_Project/Scripts/Runtime/Vfx/MageSpellVfx.Fire.cs), [arcane and ice](../Assets/_Project/Scripts/Runtime/Vfx/MageSpellVfx.Magic.cs), [pooled rendering](../Assets/_Project/Scripts/Runtime/Vfx/MageSpellRenderer.cs) and [the shaders](../Assets/Resources/Mage). The revised effects are the default. Keep referenced prefab assets for phase mapping, timing data and graphics fallback.

Follow [multiplayer parity](../MULTIPLAYER_REMOTE_PARITY.md). Drive presentation from existing cast progress, projectile flight and confirmed events. Generate detail locally, reuse renderers, reduce distant detail and keep targeting cues legible. Check the packaged player for shader inclusion. A visual preview alone cannot validate remote gameplay.

## Protective Stance

[Protective Stance](../Assets/_Project/Scripts/Runtime/Vfx/ProtectiveStanceVfx.cs) forms three bowed steel shields over 0.25 seconds. They orbit at 54 degrees per second until the inward pull at 1.04 seconds. At 1.36 seconds the plates close on the warrior and scatter sparks. A [blue steel coating](../Assets/Resources/ProtectiveStance.shader) follows the armor and shield as the character moves. It fades completely by 2.65 seconds. The HUD keeps the [icon](../Assets/_Project/UI/Icons/Abilities/Buffs/buffs_warrior_protective_stance_256.png) until the stance ends.

The server publishes the active stance and its start on the synchronized session clock. A new observer can join partway through the effect or after it fades. The client never derives a stance change from a damage event. [ArmorSurface](../Assets/_Project/Scripts/Runtime/Vfx/ArmorSurface.cs) now handles equipment overlays for both Protective Stance and Molten Armor.

The study used battle stills, skill descriptions and interface references. The geometry, timing and materials are original.

- [World of Warcraft Retail, Shield Wall](https://warcraft.wiki.gg/wiki/Shield_Wall) informed the strong, recognizable shield outline. Keep the metal readable against both the caster and terrain.
- [Guild Wars 2, Shield of Absorption](https://wiki.guildwars2.com/wiki/Shield_of_Absorption) informed the enclosing volume. Gaps between the three shields keep the character visible.
- [Final Fantasy XIII, Palumpolum](https://jegged.com/Games/Final-Fantasy-XIII/Walkthrough/Chapter-07-Palumpolum-Part-1.html) informed the bright central accent and a short change of state amid busy combat.
- [Black Desert Online, Warrior](https://www.youtube.com/watch?v=H1iAnBbURdg) pairs a physical guard with movement. The plates bank toward the wearer and the impact sends small pieces outward.
- [Dark Souls, Great Magic Barrier](https://darksouls.wikidot.com/great-magic-barrier) and [Elden Ring, Barricade Shield](https://eldenring.wiki.gg/wiki/Barricade_Shield) informed the close-fitting second phase. Light catches on the character and worn gear.

The stance row follows the [classic upper-left bar placement](https://github.com/satan666/WOW-UI-SOURCE/blob/master/FrameXML/BonusActionBarFrame.lua) with 42-unit sockets above the 52-unit action buttons. The project uses [full-button range feedback](https://www.curseforge.com/wow/addons/range-color-plus) and applies the same red to insufficient mana and unmet equipment requirements. Clearing the target clears the range tint. The buttons still send requests so the realm can explain failures.

## Molten Armor

The [armor effect](../Assets/_Project/Scripts/Runtime/Vfx/MoltenArmorVfx.cs) starts on confirmed buff application. The shield rises in 0.16 seconds. Heat reaches the head in about half a second, then the shield disintegrates and the [molten surface](../Assets/Resources/Mage/MoltenArmor.shader) burns away. The last embers disappear by 1.58 seconds, matching Mage Armor. The two wards replace each other. Only the [painted icon](../Assets/_Project/UI/Icons/Abilities/Buffs/buffs_mage_molten_armor_256.png) remains during the buff. Thorns use damage events and never replay the shield.

The study used screenshots as visual references. The timing follows this project's Mage Armor. The double bevel, central stone and heat pattern are original.

- [World of Warcraft Retail, Triune Ward](https://www.wowhead.com/spell=333373/triune-ward) frames a readable silhouette with a luminous perimeter. Keep the shield above the shoulders so the transformation stays visible.
- [Guild Wars 2, Flame Shield](https://wiki.guildwars2.com/wiki/Traits_Unleashed%3A_Forty_New_Traits_and_More%21) pairs a distinct defensive shape with irregular flames. Break up the top of the shield while retaining its pointed base.
- [Final Fantasy XIII battle gallery](https://www.rpgsite.net/news/612-new-final-fantasy-xiii-ps3-screenshots) shows attacks amid a crowded battle interface. Concentrate the strongest accent in the firestone and the moving seam.
- [Black Desert Online, Wizard Awakening](https://www.tr.playblackdesert.com/en-Us/News/Detail?countryType=en-Us&groupContentNo=528) separates large elemental masses from airborne sparks. Let small flecks drift free as the larger flames die.
- [Dark Souls pyromancy](https://multiplayer.it/recensioni/93831-dark-souls-anime-nere.html) uses dark surroundings to give a compact flame intensity. Retain dark crust between the hot fissures, even at peak coverage.
- [Elden Ring, Flame, Grant Me Strength](https://spa.myservername.com/como-conseguir-llama-concedeme-fuerza-en-elden-ring) keeps fire close to the caster. Follow the animated equipment and exposed skin through the burn-off.

## Frostbolt

The [Frostbolt renderer](../Assets/_Project/Scripts/Runtime/Vfx/MageSpellVfx.Frostbolt.cs) uses the same dynamic mesh and volume pool as Fireball. The three prefabs carry the revised renderer directly. The projectile driver owns the arrival callback. Foot frost comes from Frost Shock's slow renderer and follows the Frostbolt buff. A second hit refreshes the slow without spawning another set of ankle effects.

The visual study used stills as references for shape, contrast and scale. The timing comes from the game's cast, projectile and buff events.

- [World of Warcraft Retail](https://www.wowhead.com/spell=228597/frostbolt) and [Guild Wars 2](https://forum-en.gw2archive.eu/forum/game/gw2/OK-about-Meteorlogicus) show how a bright blue leading shape stays readable against scattered particles. Keep the chips smaller and dimmer as the wake disperses.
- [Final Fantasy XIII](https://jegged.com/Games/Final-Fantasy-XIII/Datalog/Primers-Battle.html) and [Black Desert Online](https://www.tw.playblackdesert.com/zh-TW/News/Detail?countryType=zh-TW&groupContentNo=1599) informed the concentrated contact flash and the wider spray of fragments. The cloud clears first so individual shards remain visible.
- [Dark Souls III](https://pgr.hatenablog.com/entry/2016/03/27/183824) and [Elden Ring](https://www.sportskeeda.com/esports/elden-ring-spells-skills-inflict-frostbite) informed the compact charge and uneven crystal silhouette. Check the point from the side and the rotating fins from the caster's view.

## Petrify

The [hand effect](../Assets/_Project/Scripts/Runtime/Vfx/PetrifyFocus.cs) gathers faceted chips as the cast progresses. The confirmed debuff starts the transformation. [Runestone](../Assets/Resources/Mage/Runestone.shader) cuts the same luminous seal into four faces, so a player approaching from behind can still read it. Only the mesh falls. Keep navigation, selection, combat range and collision on the actor.

At 0.45 seconds the suspended stone starts to fall. It lands at 0.88 seconds with a short downward settle and a spreading wall of dirt. Expiry, a damaging hit and a successful transfer to another target all restore the body immediately. The release cloud stays at the old position while the actor moves out of it.

The reference study used stills and spell descriptions. All mesh shapes, runes and timing are original.

- [World of Warcraft Retail](https://www.wowhead.com/spell=218434/polymorph) uses a replacement silhouette to make crowd control legible. Keep the transformed shape recognizable at spell range.
- [Guild Wars 2, Churning Earth](https://www.newgamenetwork.com/media/9791/guild-wars-2/) shows the scale of an impact through airborne debris. Pair a low, wide dust front with smaller pieces moving on separate arcs.
- [Final Fantasy XIII battle screenshots](https://www.rpgsite.net/news/612-new-final-fantasy-xiii-ps3-screenshots) informed the brief flash at contact. Let the bright pulse fade so the rune stays readable through overlapping attacks.
- [Black Desert Online, Witch Awakening](https://www.tw.playblackdesert.com/News/Notice/Detail?boardNo=631&boardType=0) separates concentrated energy at the hands from much heavier elemental forms. Reserve the largest silhouette for the target.
- [Dark Souls, Lordran photo tour](https://blog.automaton2000.com/2017/05/dark-souls-1-photo-tour.html) informed the contrast between weathered surfaces and a small light source. Keep the mineral grain visible beneath the glow.
- [Elden Ring, Rock Sling](https://www.juegolandia.net/truco-guia/elden-ring-como-conseguir-rock-sling/) pairs suspended stone with violet gravity magic. Use that pause to establish weight before the vertical drop.

## Warrior

Bristleback Invaders use the same Thunderclap renderer as warriors. Both read the original timing profile and use the caster's ability radius.

- Avoid repeating a thin glowing crescent across abilities. The first warrior pass used a shared beveled mesh for a hit, a wound, a movement skill and a stance. Players read it as a pasted-on slash sprite. Check each effect from the side and behind the attacker, both at contact and during decay.
- Bash is blunt. A compact blue-white compression rolls outward from the target and throws tumbling metal and sparks. Gouge opens a dark crimson wound, with an uneven spray that falls and breaks apart. Keep the hand accent small. A confirmed tick reopens the wound.
- Charge displaces air at the shoulders and sheds dust and grit along the actual path. Avoid stamped rings along the ground. The impact lifts two banks of dirt. Thunderclap alone keeps the broken lip of its expanding wave, timed to the configured radius, anticipation and expansion.
- Berzerkitis opens in red and settles on the hands. Press the Attack sends light from the feet up the actual animated surfaces. Keep the stance readable after activation, brighten it briefly when the owner attacks and test both buffs together.

See [warrior events](../Assets/_Project/Scripts/Runtime/Vfx/WarriorSpellVfx.cs), [strikes](../Assets/_Project/Scripts/Runtime/Vfx/WarriorSpellVfx.Strikes.cs), [movement](../Assets/_Project/Scripts/Runtime/Vfx/WarriorSpellVfx.Motion.cs), [stance](../Assets/_Project/Scripts/Runtime/Vfx/WarriorSpellVfx.Momentum.cs) and [armor shading](../Assets/Resources/WarriorMomentum.shader). Preserve the mage modes in the shared renderer and shaders. For comparison captures, use separate actors for each buff so the original Berzerkitis hand objects cannot carry into another shot.

## Shaman

Trog Lightning Bolt shares the shaman renderer and follows the Trog's own casting clock. The former F5, F6 and F7 visual switches are retired.

Do not put a common circular ground texture under these spells. A player should be able to tell them apart by where the motion starts, what carries the energy and what remains when it ends. Check the caster, recipient and lingering phase independently from both sides.

- Frost Shock has three distinct beats. Follow the projectile with a cold wake, split a narrow seam of ice in the direction of the hit, then let the larger shards collapse. Only the confirmed slow keeps frost around the moving feet. Check the ankles from both sides on a generic rig as well as a humanoid. The target's torso should remain readable.
- Lightning Bolt draws short arcs from both hands to a high point. Branches continue through the target and extinguish in quick succession.
- Healing Beam closes a bud at the hands. A warm pulse moves through a jade current. Folded leaves unfurl at the torso and lift away, including during a self-heal.
- Earthquake lifts scattered strata as the fault reaches them. Preserve gaps around the caster, and settle the debris before the last cracks fade.
- Water Shield rises on activation and absorption, then drains into three curling breakers. Droplets lift from their crests. Empower Weapon coats the equipped mesh, flares on a swing and releases sparks at a confirmed hit. Check the result after changing weapons.

See [routing and timing](../Assets/_Project/Scripts/Runtime/Vfx/ShamanSpellVfx.cs), [ice and earth](../Assets/_Project/Scripts/Runtime/Vfx/ShamanSpellVfx.IceAndEarth.cs), [storm and healing](../Assets/_Project/Scripts/Runtime/Vfx/ShamanSpellVfx.Storm.cs), [buffs](../Assets/_Project/Scripts/Runtime/Vfx/ShamanSpellVfx.Buffs.cs) and [rendering](../Assets/_Project/Scripts/Runtime/Vfx/ShamanSpellRenderer.cs). Reuse the shared renderer pool and noise texture. Reduce volume samples and fragment counts at distance. Cosmetic detail uses existing local cast, buff and combat notifications and requires no new network events.

### Cleansing Rain

The [opening](SpellVFX/CleansingRain.png) follows the target's own silhouette. A short shower strikes the head and shoulders. Individual drops rebound, hang briefly, then turn inward as a bright seam runs from the extremities to the chest. The [water film](../Assets/Resources/CleansingRain.shader) follows the animated skin and equipment. Its lower edge drains past the boots by 1.32 seconds. Keep the arms, torso and ground around the recipient readable during repeated casts.

Every confirmed application, refresh and [three-second tick](SpellVFX/CleansingRainTick.png) plays the same [absorption effect](../Assets/_Project/Scripts/Runtime/Vfx/CleansingRainVfx.cs), including at full health. The effect uses no billboard art or atlas. At a distance the renderer reduces the drop count and switches the larger water beads to simpler geometry.

The [Unity preview](SpellVFX/CleansingRain.mp4) shows the opening and all five healing pulses on an animated character in Wolfpelt armor. The preview samples the effects at 30 frames per second on the spell's timeline. The first half-second shows the unbuffed character.

The study used stills and spell descriptions. The geometry and timing are original.

- [World of Warcraft Retail, Healing Rain](https://www.wowhead.com/de/spell%3D73920/heilender-regen) and [Guild Wars 2, Healing Rain](https://wiki.guildwars2.com/wiki/Healing_Rain) associate rainfall with repeated recovery. Keep the shower narrow and moving with its recipient so players can tell it affects one ally. The [Elementalist gallery](https://en-forum.guildwars2.com/topic/7515-showcase-your-elementalist/) informed the spray around the silhouette.
- [Final Fantasy XIII, Medic](https://jegged.com/Games/Final-Fantasy-XIII/Datalog/Primers-Battle.html) informed the bright focal point on the healed character. A short green pulse at the chest connects the water to Healing Beam's palette.
- [Black Desert Online, Wizard Awakening](https://www.tw.playblackdesert.com/zh-TW/News/Detail?countryType=zh-TW&groupContentNo=1599) informed the contrast between heavy water and fine airborne spray. Let individual droplets spring away from the shoulders and turn back toward the wearer.
- [Dark Souls, Magic Barrier](https://darksouls.wikidot.com/magic-barrier/noredirect/true) informed the close coating. [Elden Ring's incantations](https://cuboldgaming.com/blogs/gaming/best-incantations-in-elden-ring-ultimate-guide-for-faith-builds) informed the overhead emphasis. Catch the light on the crown first and let the shifting waterline reveal the armor as it drains.

## Guardian abilities

A release event starts each effect. Cosmetic motion never moves a combatant or delays combat resolution.

- **Challenge** triggers the [same three-second reaction](../Assets/_Project/Scripts/Runtime/Vfx/WarriorGuardVfx.Challenge.cs) on the Warrior and target at the instant the cast is confirmed. Both shudder as red light flares around their shoulders and steam rises from their brows. Four [beveled scarlet exclamation marks](../Assets/_Project/Scripts/Runtime/Vfx/ChallengeMark.cs), each half the original height and width, form a ring around the Warrior's head. They appear 140 ms apart, starting on the left and continuing around the ring. The ring rotates at 450 degrees per second while the marks wobble rapidly around their dots. The fourth mark arrives at 0.42 seconds. All four disappear together at 1.064 seconds, after the first has traveled about 479 degrees. Only the Warrior gets the ring. The server applies the taunt immediately.
- **Brace** forms a ridged tower shield, holds it aloft and accelerates it into the ground at 0.54 seconds. Chunks of earth and low dust spread from the landing. A mint wave travels back over the Warrior's animated armor. The buff starts immediately and continues after the visual clears. The return wave has no dispel effect.
- **Shield Reprisal** forms a bronze boss, then twelve solid wedges turn edge-first into place around it, carrying their own studs. At 0.32 seconds the joints close. The assembled shield pulls back, launches at 0.39 seconds and shatters at 0.525 seconds. Those same pieces break free alongside smaller fragments and sparks. The visual follows its target through the rush and stops tracking at impact. This is a single-target strike. The release animation can also play on a miss.

[Guard rendering](../Assets/_Project/Scripts/Runtime/Vfx/WarriorGuardVfx.cs) uses [faceted shields](../Assets/_Project/Scripts/Runtime/Vfx/GuardShieldMesh.cs), [procedural metal and returning light](../Assets/Resources/WarriorGuard.shader), the existing pooled renderer and the mage volume and ground shaders. The action icons are separate paintings. No sprite sheet or billboard supplies the combat effect.

### Reference review

The study compared ability descriptions, stills, interface art and the Guardian animation. All final geometry, timing and shading are original.

For the revision, I reviewed [Braggart's Roar](https://eldenring.wiki.gg/wiki/Braggart%27s_Roar), [the Warrior shout Fear Me!](https://wiki.guildwars2.com/wiki/%22Fear_Me%21%22) and the Sentinel's use of Provoke in the [Final Fantasy XIII guide](https://www.piggyback.com/us/wp-content/uploads/sites/6/2020/04/FFXIII_E_SamplePages.pdf#page=6). The Warrior's existing Charge and Bash effects set the palette and weight. The Warrior and the challenged creature share the same angry reaction. The ring of exclamation marks identifies the caster. Challenge and Reprisal were checked in Unity against an animated Trog in bright and dim lighting. The preview checks included the view from behind the Warrior.

- [World of Warcraft Retail, Shockwave](https://www.wowhead.com/spell=46968/shockwave) and [the dust cloud in the screenshot gallery](https://wow.zamimg.com/uploads/screenshots/small/540497.jpg) show how suspended grit can convey power after a brief hit. Keep Brace's debris close to the ground.
- [Guild Wars 2, Shield of Absorption](https://wiki.guildwars2.com/wiki/File:Shield_of_Absorption_animation.gif) shows a moving, bright edge with the environment visible through it. The final Challenge revision leaves the space between the characters clear.
- [Final Fantasy XIII, Steelguard](https://jegged.com/Games/Final-Fantasy-XIII/Walkthrough/Chapter-03-Lake-Bresha-Part-2.html) concentrates blue-white light near the defender in a busy battle. Brace returns the brightest moving seam to the Warrior.
- [Black Desert Online, Warrior](https://www.naeu.playblackdesert.com/en-US/GameInfo/Class?classType=0) pairs a low guard with dust and directional accents. Reprisal drives the mass of the shield along the line to its target.
- [Dark Souls, Wrath of the Gods](https://vgkami.com/dark-souls-where-to-find-all-miracles/) pairs a bright center with a spreading shock. Challenge carries over the short, emphatic timing, with the Warrior and the creature reacting together.
- [Elden Ring, Shield Crash](https://eldenring.wiki.gg/wiki/Skill%3A_Shield_Crash) and [its skill art](https://eldenring.wiki.gg/wiki/Ash_of_War:_Shield_Crash) emphasize the forward guard and finishing bash. Reprisal compresses the movement into one short lunge.

See [Guardian rules and test cases](Warrior-guard.md).
