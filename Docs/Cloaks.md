# Back equipment

The catalog below uses the exported game tooltips and sources. Each of the 20 items is a standard cloth Back item in Starter Item Catalog and Realm Content. The two quests grant one of four choices, awarded through normal quest turn-in. Drop rolls are per eligible character. No cloak is granted on login. Quest completion history is unchanged.

## Visuals

Courier, Rambler and Watch are the cropped, thigh and calf cuts. Each has six materials under `Assets/_Project/Equipment/Armor/Cloaks`. Every cut uses one mesh with a two-sided character material. The prefab sits under `cc_back.x`. The NPC inspector's Cloak field accepts these same visual definitions. The Cinderhook Mystic, Outrunner and Roadman use Damson Watch, Moss Courier and Madder Rambler.

MMOCloak reads the actual character Animator's current and next base clips and weights in LateUpdate. The same equipment renderer handles local and remote players and the NPC authoring component. Unknown actions use Idle. These are authored poses with interpolation. Upper-body overlays, new weapons and transitions need visual checks in gameplay.

## Motion data

Motion.json maps clip names to contiguous ranges and weapon visual names to pose blocks. All binary data is little-endian float32. Each cut stores free and stowed blocks, each with 1,309 frames of socket-local xyz values in mesh vertex order. Mounts.bytes stores one block per weapon, each frame containing local position xyz and quaternion xyzw. Transforms only apply to matching back attachments while a cloak is equipped. Base weapon assets stay unchanged. The dedicated server stores equipment and rewards without running character presentation.

The first 1,082 frames of each block come from Cloak Workshop 03 on the art desktop and its bake script under Cloak Integration. Append the 227 frames from `Player Action Review/Cloak Motion` **within each block** when regenerating. Death starts at frame 1,082, UseStandingStart at 1,243 and UseStandingLoop at 1,269, counting from zero. Preserve the source mesh topology. Adding a weapon requires a matching visual name and a new pose block. Check MMOCloakTests and the Creature Inventory exports after any changes.

## Item catalog

All classes can equip these cloth Back items. Each quest grants one choice. Spell Power adds equal damage and healing. Drop rates apply per eligible personal loot roll.

| Level | Item | Appearance | Bonuses | Source | Item ID |
|---|---|---|---|---|---|
| 2 | Boarhide Cape | Saddle Courier | +1 Stamina | Boar (level 2, 8%) | cloak_boarhide_cape |
| 2 | Wolftrail Cape | Moss Courier | +1 Agility | Wolf (level 2, 8%) | cloak_wolftrail_cape |
| 3 | Mender's Shawl | Oat Courier | +1 Spirit, +1 Healing Power | Bristleback (level 3, 8%) | cloak_menders_shawl |
| 4 | Mistcaller's Drape | Rain Courier | +1 Intellect, +1 Spell Power | Orjin (level 4–5, 7%) | cloak_mistcallers_drape |
| 5 | Ashwind Cloak | Damson Rambler | +1 Stamina, +1 Intellect, +2 Spell Power | Quest choice · Orders in the Ash | cloak_ashwind_cloak |
| 5 | Outrider's Mercy | Oat Rambler | +1 Intellect, +1 Spirit, +2 Healing Power | Quest choice · Orders in the Ash | cloak_outriders_mercy |
| 5 | Ridge Runner's Cape | Saddle Rambler | +1 Strength, +1 Agility | Quest choice · Orders in the Ash | cloak_ridge_runners_cape |
| 5 | Springwater Drape | Rain Rambler | +1 Stamina, +1 Intellect, +2 Healing Power | Trog Caster (level 5, 5%) | cloak_springwater_drape |
| 5 | Stonehide Mantle | Moss Rambler | +2 Stamina, +1 Agility | Ogre (level 5, 5%) | cloak_stonehide_mantle |
| 5 | Vesha's Bulwark | Madder Rambler | +2 Stamina, +1 Strength | Quest choice · Orders in the Ash | cloak_veshas_bulwark |
| 7 | Embercrest Veil | Damson Courier | +2 Intellect, +1 Spirit, +2 Spell Power | Embercrest (level 7–8, 4%) | cloak_embercrest_veil |
| 7 | General's Red Cape | Madder Courier | +2 Strength, +1 Agility | Ash General (level 7, 18%) | cloak_generals_red_cape |
| 8 | Longstride Cape | Saddle Watch | +2 Strength, +2 Agility | Quest choice · The Long Patrol | cloak_longstride_cape |
| 8 | Patrol Captain's Cloak | Rain Watch | +3 Stamina, +1 Agility | Quest choice · The Long Patrol | cloak_patrol_captains_cloak |
| 8 | Stormwatch Drape | Oat Watch | +1 Stamina, +2 Intellect, +3 Spell Power | Quest choice · The Long Patrol | cloak_stormwatch_drape |
| 8 | Wayside Healer's Cloak | Moss Watch | +2 Intellect, +1 Spirit, +3 Healing Power | Quest choice · The Long Patrol | cloak_wayside_healers_cloak |
| 9 | Rustmane Greatcloak | Saddle Watch | +3 Stamina, +2 Strength | Rustmane Spiralhorn (level 9, 3.5%) | cloak_rustmane_greatcloak |
| 9 | Sunscale Shroud | Damson Watch | +2 Intellect, +2 Spirit, +4 Healing Power | Sunscale Orjin (level 9, 3.5%) | cloak_sunscale_shroud |
| 10 | Bristleback War Cape | Moss Watch | +3 Strength, +2 Agility | Bristleback Invader (level 10, 3.5%) | cloak_bristleback_war_cape |
| 10 | Canyonfire Cloak | Madder Watch | +1 Stamina, +3 Intellect, +4 Spell Power | Ash Canyon Creature (level 10, 3.5%) | cloak_canyonfire_cloak |
