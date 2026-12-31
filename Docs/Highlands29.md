# Highlands 29 playtest guide

Use the matching protocol 29 client for every account. A good route starts at the Oathfire Trade District, continues to the Bristleback Invaders and ends at the Trogs. For the combat checks, have a second player watch the caster's target frame.

## At Oathfire

For the current scene, see [Oathfire workplaces and the west lookout](Oathfire-quest-hub.md#finding-people-in-edit-mode). The coordinates below describe the earlier playtest.

**Trade District.** Five profession trainers previously stood along the same short stretch as Grakka. Four shops and five trainers now face the western timber canopy. The canopy is at X 2049, Z 455. Build 31 removes the district marker from the map and minimap. This uses the existing terrain, canopy and food rack. The mailbox and bank remain to the east. Class trainers and quest givers have not moved. The idea of grouping services by neighborhood follows [Blizzard's Stormwind city tour](https://news.blizzard.com/en-us/article/23149291/wow-classic-city-tour-stormwind).

| NPC | Service | X | Z |
|---|---|---:|---:|
| Grakka | General goods | 2050 | 450 |
| Durgan | Blacksmith | 2050 | 460 |
| Velara | Tailor | 2042 | 460 |
| Roka | Huntsman | 2046 | 462 |
| Kavra | Skinning | 2046 | 450 |
| Nema | Herbalism | 2042 | 452 |
| Velra | Alchemy | 2042 | 456 |
| Morga | Cooking | 2055 | 450 |
| Ilyra | Enchanting | 2054 | 455 |

**Roaming NPCs.** Left-click a walker while it moves. The target frame and selection indicator should follow it. Right-click within five metres to speak. Walkers already used the friendly character identity, but the click handlers discarded their walk-through colliders. The shared picker now accepts NPC triggers, skips unrelated triggers and respects solid walls. The patrol schedule still controls movement and conversations.

**Enchanting.** Check Ilyra's lessons and the professions window. The authoring list included ten categories with no targets. Build 29 offered 17 enchants. Build 30 reassigns the ten missing lessons to obtainable gear. The [27 current enchants](Oathfire-enchanting.md) cover gloves, boots, chest, pants, shields, one-handed weapons, two-handed weapons and wands. Disenchanting and reconstructing imprints are unchanged.

**Compare gear.** Hover over a vendor or bag item with something equipped in its slot. Hold either Shift key without moving the pointer, then release it. The original tooltip had no lookup for displaced equipment. The new second panel lists what would come off and shows net item stats in green and red, including permanent enchants. Try a two-hander while wearing a weapon and shield. Empty slots have no second panel. The comparison uses item bonuses and weapon DPS, without converting primary stats into character damage estimates. See [the Shift interaction](https://www.reddit.com/r/wow/comments/1bzwexe/) and [a side-by-side WoW example](https://www.icy-veins.com/forums/topic/53180-items-with-the-same-item-level-have-different-stats-on-live-realms/).

**Galestride.** Drink a potion and check the timer and movement speed. The old duration came from item data and the old bonus came from the buff controller. The potion now grants 50% for 12 seconds and retains the shared potion cooldown.

## In the field

**Casting.** Start Fireball before a direct hit lands. Both players should see the cast bar lose up to half a second of completed progress. A second hit can push it back once more. Periodic damage and later hits do not delay it. A channel loses a quarter of its original duration per qualifying hit. These rules follow [WoW's patch 3.0.2 pushback model](https://warcraft.wiki.gg/wiki/Pushback). The realm previously altered its own clock while player clients continued from the original start event. The new timing event rebases the existing cast without replaying the start or changing the target.

**Invader Thunderclap.** The old modifier reduced attack speed only. The enemy version now also reduces casting speed by 25% for ten seconds. This is an intentional Highlands balance change. During a regular cast, the fill rate changes when the debuff lands or expires, preserving completed work. A fresh 1.6-second Frostbolt takes about 2.13 seconds under the slow alone. Damage from Thunderclap can also cause a separate pushback. Channels snapshot speed when they begin.

**Shared visuals.** Watch the Invader's expanding broken ground wave and a Trog's lightning charge and strike. Both referenced the right prefabs, but the revised renderers only recognized player ability IDs. The enemy IDs now route to those renderers with their own ability timing. F5–F7 no longer switch to the originals. Referenced prefabs remain for timing, phase selection and graphics fallback.

**Leaving combat.** Start an out-of-range attack, switch targets, then let enemies return home. Also test killing one of two enemies while the other remains engaged. A queued swing used to create a persistent combat link and crafting separately rejected any queued attack. Damage playback could also leave a client displaying a different stance from the server. The realm now owns the combat flag and retains real [enemy threat](https://warcraft.wiki.gg/wiki/Combat). Once free of combat, try cooking and eating or drinking. Starting these actions clears a queued attack.

**Frostbolt.** Check the target's debuff after impact. Its text previously reused the whole spell description. It now states the 50% movement penalty. Reapplying refreshes one six-second slow.
