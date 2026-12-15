# Boar

Boar follows `EnemyAuthoringGuide.md` and the Wolf's Generic quadruped pipeline.

- Model: `Assets/Characters/Boar/Models/Boar.fbx`, exported using Auto-Rig Pro's Universal rig and Unity target.
- Seven extracted clips: `Assets/Characters/Boar/Animations/Clips/Boar_*.anim`.
- Rig-specific controller and upper-body mask: `Assets/Characters/Boar/Animations/Controllers`.
- Visual definition: `Assets/Characters/Boar/Boar_Visual.asset`.
- Generated prefab: `Assets/Characters/Boar/Prefabs/BoarEnemy.prefab`.
- Gameplay data: `Assets/_Project/Configs/Characters/Boar.asset`, `Enemies/Boar_Aggressive.asset`, and `Loot/Boar_Trash_Loot.asset`.

The FBX takes map as follows:

| Authored action | Project clip | Loop |
| --- | --- | --- |
| Stand | Boar_Idle | Yes |
| Walk | Boar_Walk | Yes |
| Run | Boar_Run | Yes |
| AttackUnarmed_0 | Boar_Attack1 | No |
| AttackUnarmed_1 | Boar_Attack2 | No |
| CombatWound | Boar_Damage | No |
| Death | Boar_Death | No |

The Generic Avatar is created from the model. Root motion is disabled, and gameplay movement uses the shared enemy controller and NavMeshAgent. The same shared animator handles locomotion, alternating attacks, damage, death, and respawn. The layered-animation registry includes Boar, so the normal global rebuild tools preserve its rig-specific mask.

Use `Tools/RPG Clone/Creatures/Boar/Install Boar In Active World` to regenerate only Boar's content. It uses the shared creature prefab builder and adds a scene instance only when none exists. The initial `Boar` instance is under `Starter World/Placeholder Creature Spawns` in OrcishStarterValley, near `(-35, 11.927, -159)`, with its own persistent spawn GUID. Existing placements are preserved on subsequent installer runs.

For additional placements, drag `BoarEnemy.prefab` into the world or duplicate a placed Boar. After the placement pass, use the project's existing world-identity preparation step before building; duplicated scene instances initially inherit the source instance's spawn ID, and that shared preparation step assigns unique network identities.

Enemy AI is authoritative on the dedicated realm. A new spawn requires the updated OrcishStarterValley scene in the server build as well as the updated client assets; the old running realm cannot simulate a spawn it does not contain. Follow the existing dedicated build/release workflow in `Server/README.md` when publishing the world update.

Validation: `MMOBoarContentTests`, `MMOBoarRuntimeTests`, and the Boar entries in `MMOLayeredAnimationTests`. The runtime test uses an isolated test scene and replicated enemy events without connecting to the live realm or modifying player data.
