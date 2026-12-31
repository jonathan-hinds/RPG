# Shaman totems

[Open the local clip and icon review](SpellVFX/Totems/Review.html). The five silent shots show the Unity renderer in Razorcrag Highlands with scripted character motion and sampled character animations. The review page lists the icon files and effect text alongside the clips. No network session or player build was used for these captures.

## Learning and casting

All four trainer lessons cost zero copper for visual and balance review. They appear under **Earth’s Shattering** once learned. Each is an instant self cast with the existing instant-action recovery. A totem has no timed expiration. It lasts for the life of the realm actor and clears on death or disconnect. Class creation templates are unchanged.

| Trainer level | Spell | Mana | Spirit, owner only | Planted, owner and party |
|---|---|---:|---|---|
| 5 | Wilds Skin Totem · Wolf · Earth | 16 | 40 armor | 80 armor and 5 shield block value |
| 6 | Oceans Current Totem · Snapper · Water | 20 | 5 mana per 5 seconds | Same pulse and 5 Intellect |
| 8 | Volcanic Roar Totem · Lion · Fire | 25 | 5 Nature damage to melee attackers | 3 Nature damage to melee attackers and 5 Strength |
| 10 | Winged Grace Totem · Falcon · Wind | 30 | 5% movement speed | 5% attack and casting speed |

The trainer offers use the existing starter and realm catalogs. Reinstall from **Tools → RPG Clone → Totems → Install**. The action and two buff paintings for each beast are individual 256 px sprite imports. The unit frame reads the current buff description and shows no expiry timer. The character sheet includes each totem contribution in the total and shows the bonus in green. Movement, attack and cast speeds are percentages of normal speed. Swing time is in seconds. Shield block includes stance and Strength effects only when the character can block. Bonuses from different beasts combine. Identical blessings do not stack. A planted copy takes priority over a moving one, including the lower Lion damage and the Falcon change of role. Block requires a shield and uses the ordinary stance calculation. Intellect raises a mana user's cap by 75 without granting current mana. The return to spirit can clamp excess mana.

## Authority and movement

A learned cast is checked by the realm through the normal ability command, including class, training level, resources and cooldown. The realm advances every pole before resolving recipients. The first cast starts in spirit. Recasting removes that digit from the ordered pole and appends it to the top. A cast time and prior order preserve the extraction animation when the order is unchanged. The realm sends the anchor, order, form and each recipient's effective blessings on the sequenced activity snapshot. Both the owner and observing clients project this state using synchronized server time. The pole follows about 1.2 m to the right and 0.94 m behind its owner. Terrain contact is cosmetic.

- Stillness uses a 0.48 m dead zone. Once travelling, the last actual horizontal step starts a fresh three seconds of stillness. Turning in place does not lift the pole.
- Lifting requires leaving the dead zone, then at least three seconds of motion above 0.35 m/s with at least 1.35 m of displacement. An interrupted run resets the movement timer. A planted pole stays at its anchor during that delay.
- The realm grants the new set of benefits at the form change. The drop, impact, lift and catch-up play after confirmation. No repeated cast is required. A planted blessing covers the whole connected living party in the realm. Opposing duelists stop sharing at countdown, remain excluded during combat and become eligible again when the duel finishes. Other party members remain eligible.

## Visual development

The [project reference](SpellVFX.md), Returning Spirit, Brace and Molten Armor informed the rim light, the falling mass, the ground plume and the moving edge across the wood. The design uses a single shared shader, actual carved mesh relief, short mesh flecks, procedural density volumes and ballistic grit. The wood was modeled in Blender 5.1, then textured using the local Meshy **03 Texture Existing Model** workflow for each mesh. A second UV set preserves the painted cuts on the front over the generated base. [Art sources and validation reports](../ArtSource/Totems) include the Blender models, generator, texture queue and video encoder. The stack is 0.64 m per section with a roughly 0.28 m diameter. Its Wolf has ears and inset eyes only.

The research used published ability descriptions and visual references. These design decisions are original.

| Reference | Application |
|---|---|
| [World of Warcraft Retail · Surging Totem](https://www.wowhead.com/spell%3D444995/surging-totem) | Give the anchored object a clear location and a distinct moment of arrival. The supplied Classic image guided the broad painted wood and bindings. |
| [Guild Wars 2 · Churning Earth](https://wiki.guildwars2.com/wiki/Churning_Earth) | Separate the hovering anticipation from the sudden strike and expanding dust. |
| [Final Fantasy XIII · Eidolons](https://strategywiki.org/wiki/Final_Fantasy_XIII/Eidolons) | Make the transformation readable through the travel of separate parts. The last section turns, accelerates and locks. |
| [Black Desert · Guardian](https://blackdesert.pearlabyss.com/Console/en-US/News/Notice/Detail?_boardNo=9478) | Use the downward weight of Mountain Slam as a cue for the short drop and outward debris. |
| [Dark Souls · Magic Shield](https://darksouls.wikidot.com/magic-shield) | Keep the enchantment close to the surface so its physical shape remains visible. |
| [Elden Ring · Spirit Ashes](https://eldenring.wiki.gg/wiki/Ashes) | Keep a recognizable companion silhouette in the spectral state. |

## Tuning and review

These are projections using the [level standard](Progression.md) and [route audit](Progression-validation.md). At 10, summoning all four once spends 91 of an unmodified Orc Shaman's 315 mana. The Snapper repays its own 20 mana in four pulses if the character can receive them. Lion damage per second against one 2.4 s melee attacker is at most 2.08 moving or 1.25 planted before avoidance. A planted Lion adds 10 AP for Warriors and Shamans. The Falcon reduces an otherwise two-second cast to 1.905 s. Recheck Empower and the mana cap together. No item, enemy, quest, reward or creation budgets changed. The external equipment planner continues to report unbuffed gear.

| Level 10 armor example against level 10 | No Wolf | Spirit | Planted |
|---|---:|---:|---:|
| Outdated, 155 | 11.0% | 13.5% | 15.8% |
| Ordinary, 222 | 15.1% | 17.3% | 19.5% |
| Exceptional, 285 | 18.6% | 20.6% | 22.6% |

For a fixed 47-kill Redwater main route, the audit projects 15,727 / 13,932 / 12,842 XP per player for one, two and five players. All three retain the same 1,965 quest copper including the introduction. Holding the audit's 18 s contact, 8 s movement/loot, seven 2-minute runs and seven 4-minute town stops fixed gives about 62.4 minutes before extra recovery. A hypothetical 5% throughput increase across every contact saves only about 40 seconds of that itinerary. Party coverage, mana use, armor, thorns and recovery must be measured in real trips. The added lessons consume no copper at any gear tier.

The focused EditMode suite covers all six-cast sequences, both thresholds, transient and repeated blessings, active and pending duels, training, packaging and spellbook tabs. The recorded shots use **Tools → RPG Clone → Totems → Capture** with the Highlands scene open, followed by `python ArtSource/Totems/Encode.py`. The sampler drives the same pole renderer with scripted positions, independently of combat.

**Live testing on [protocol 58](../Server/README.md).** With the matching Windows client, visit Mahru Raincaller or Naru Reedwalker and learn each available totem. Use authenticated one-player, two-player and full-party sessions on separate machines. Check an existing and a newly trained character, delayed or late snapshots, movement through slopes, actual tooltips, shield blocks, thorns, mana pulses, hostile duel start and end, third-party benefits, party departures, death and reconnect. Compare the three gear sets across whole trips and log elapsed time, XP, copper and recovery. The Windows startup check stopped before login. Authenticated gameplay remains untested.
