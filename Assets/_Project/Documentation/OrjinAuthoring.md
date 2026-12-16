# Orjin and Sunscale Orjin

Both use the existing Wolf/Boar Generic quadruped workflow and the shared creature prefab builder. The approved `wowcreaturething.blend` was exported with Auto-Rig Pro, Universal rig, Unity target, and all seven actions in one FBX.

## Assets

- Shared model and Avatar: `Assets/Characters/Orjin/Models/Orjin.fbx`.
- Seven clips and shared animation set: `Assets/Characters/Orjin/Animations/Clips`.
- Rig-specific controller/mask: `Assets/Characters/Orjin/Animations/Controllers`.
- Orjin visual, honey-gold texture, material and prefabs: `Assets/Characters/Orjin`.
- Sunscale visual, separate gold-and-brick-red texture, material and prefabs: `Assets/Characters/SunscaleOrjin`.
- Profiles, definitions and loot follow the existing `Assets/_Project/Configs/{Characters,Enemies,Loot,Items}` layout.

Sunscale shares the model, Avatar, normal map and animation set. Both variants use a muted, light honey-gold base with darker umber scale panels, chosen to remain distinct from the orange terrain. Sunscale's separate diffuse texture adds crisp brick-red flecks and irregular blotches increasing in density toward solid red on the upper back, shoulders, crown, and exposed joints. The approved red pigment and coverage are preserved through the base palette change. The broken, scale-like transition and expanded red coverage are baked into the texture. No variant-specific shader or runtime behavior is required.

| Authored ARP action | Unity clip | Loop |
|---|---|---|
| Stand | Orjin_Idle | Yes |
| Walk | Orjin_Walk | Yes |
| Run | Orjin_Run | Yes |
| AttackUnarmed_0 | Orjin_Attack1 | No |
| AttackUnarmed_1 | Orjin_Attack2 | No |
| CombatCritical | Orjin_Damage | No |
| Death | Orjin_Death | No |

The shared enemy/animation components handle locomotion, alternating attacks, damage, death hold and respawn. Root motion is disabled. The Orjin rig is registered with the layered animation rebuild tool; Sunscale uses that same rig-specific animation set.

## Levels and placement

| Prefab | Display name | Level | Health | Base melee damage | Base armor | XP |
|---|---|---:|---:|---:|---:|---:|
| Orjin/Prefabs/OrjinEnemy.prefab | Orjin | 4 | 140 | 5.5–9.5 | 12 | 75 |
| Orjin/Prefabs/Orjin_Level5Enemy.prefab | Orjin | 5 | 165 | 6.5–11 | 15 | 90 |
| SunscaleOrjin/Prefabs/SunscaleOrjinEnemy.prefab | Sunscale Orjin | 7 | 220 | 9–14 | 22 | 125 |
| SunscaleOrjin/Prefabs/SunscaleOrjin_Level8Enemy.prefab | Sunscale Orjin | 8 | 255 | 10.5–16.5 | 26 | 145 |

Prefab paths are relative to `Assets/Characters`. The level 5 and 8 prefabs are variants of their corresponding base prefab and retain the shared visual setup. Levels are authored explicitly through the normal character profiles, without random-level runtime logic. All four use a 2.3-second melee interval; Orjin melee range is 3.1 and Sunscale range is 3.2.

The experimental world has 40 level 4 Orjin, 72 level 5 Orjin, 81 level 7 Sunscale Orjin and 36 level 8 Sunscale Orjin in the regional groups under `06 Territories`. The two review creatures kept their persistent IDs when they moved away from PlayerSpawn. See the [wildlife map](../../Experimental_ClassicInspiredWorld/Review/Wildlife.png) for the full distribution. Follow the project's standard world identity preparation when duplicating spawns before a later release.

Orjin Scale and Sunscale Orjin Scale are ordinary vendor loot registered in the starter item catalog and the explicit shared runtime content asset. Their loot tables use the same corpse/loot system as existing enemies.

`Tools/RPG Clone/Creatures/Orjin/Install Orjin And Sunscale In Active World` regenerates their authored content and adds only missing base review placements to the open experimental world. `Update Runtime Loot References` registers their two scale items without running any player/server build.

Validation: `MMOOrjinContentTests`, `MMOOrjinRuntimeTests`, and the Orjin entries in `MMOLayeredAnimationTests`. The runtime presentation test uses an isolated test scene and the existing replicated presentation APIs. It does not connect to the live realm or establish end-to-end multiplayer parity. Reports are under `Library/OrjinIntegration`.

No client/server build, deployment, staging, or commit is part of this integration.
