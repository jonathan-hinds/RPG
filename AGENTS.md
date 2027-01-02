# Project Safety Instructions

This Unity project treats Git as the source of truth. Follow these rules for all automated work.

## Git

- Do not run destructive Git commands such as `git reset`, `git checkout --`, `git clean`, `git revert`, or branch switching unless the user explicitly asks for that exact operation.
- Do not commit, stage, or push unless the user explicitly asks.
- Before and after scene or serialized asset changes, run `Tools/VerifyUnityGitSource.ps1`.

## Unity Serialization

- Keep `ProjectSettings/EditorSettings.asset` set to Force Text serialization (`m_SerializationMode: 2`).
- Keep `.gitattributes` from treating Unity scene and serialized asset files as newline-normalized text. At minimum, `*.unity` and binary-prone `*.asset` files must have `text` unset.
- Do not copy files from `Temp/__Backupscenes`, Unity recovery folders, or binary scene blobs directly over `Assets/Scenes/*.unity`.
- If recovering a scene from a temp or backup file, copy it into `Assets/_Recovery`, import/open it in Unity, then save it through Unity so the final scene under `Assets/Scenes` is valid YAML beginning with `%YAML 1.1`.
- Do not hand-edit large Unity YAML files except for tightly scoped, reviewable repairs such as replacing a known bad GUID with a verified asset GUID.

## Progression and balance

Before changing player growth, combat, abilities, encounters, equipment, loot, quests, training, vendors or professions, read [the level 1–60 standard](Docs/Progression.md) and the relevant [audit and validation cases](Docs/Progression-validation.md). Use the fixed-world budgets as starting estimates. Compare ordinary, outdated and exceptional gear, whole-trip time, XP and copper for solo sessions and parties. Keep runtime, installers, catalogs, character creation, UI and the external Creature Inventory and Build Planner aligned. Document intentional departures and distinguish projections from connected playtests. The currently playable zone is only the beginning of the progression.

## Multiplayer Parity

- Before changing networking, combat replication, progression, quests, world state, or loot, read and follow `MULTIPLAYER_REMOTE_PARITY.md`.

- The editor and player builds must exercise the same gameplay and networking code paths. Do not add editor-only multiplayer behavior, simulated peers, fake transports, local-only networking substitutes, or test shims that make Play Mode pass while builds behave differently.
- This game is true multiplayer only. Treat solo play as a one-player network session, not a separate single-player mode. A player should always be in a real gameplay session, even when alone.
- Do not introduce "single player OR multiplayer" branching for gameplay systems. Shared state, combat authority, presence, world object state, loot, rewards, and player replication should route through the same session-aware runtime paths used by online play.
- If debugging tools are needed, they must not replace or bypass the real runtime networking/session path. Any debug-only tooling must be visibly diagnostic and must not be used as evidence that multiplayer works.
- Do not use `UNITY_EDITOR`, `DEVELOPMENT_BUILD`, UnityEditor APIs, or editor asset database fallbacks to make gameplay, data resolution, character loading, multiplayer, or session behavior work in Play Mode unless the same behavior is available in normal player builds.
- When changing multiplayer, validate from the player-build perspective. Prefer tests or checks that would fail if Play Mode used editor-only behavior that a build cannot use.

## Scene Validation

- After restoring or editing a scene, verify the target scene opens in Unity and has nonzero root objects.
- Check the Unity console/editor log for `Invalid serialized file header`, `Problem detected while opening the Scene file`, and missing prefab GUID errors.
- Preserve scene `.meta` GUIDs when replacing scene contents, especially build-setting scenes.

## Trees

- Always use the full-size Scenic Trees already planted across the Highlands. Use only `scenictree_Optimized`, `scenictree2_Optimized` and `scenictree3_Optimized` from `Assets/Scenic Trees/WithFoliage/Prefabs`. Never use the smaller tree assets.
- Keep tree roots at unit local and world scale (1, 1, 1). No size variation, scaled parents or reduced copies from another settlement. Use the grove planting routine in `StudyGroves.cs` to seat the trunk and collider. If a tree crowds a building, sightline or path, move it or omit it.
- Verify the source prefab and scale of every tree in the edited area after saving. Under **Tools → Classic Study**, run **Sailwatch → Check Breach** for the Breach and **Cinderhook → Check fort routes** for Hollow. Check the tree results in both reports.

## Spell VFX

- For new spells and other classes, use the revised mage effects in [Docs/SpellVFX.md](Docs/SpellVFX.md) as the visual reference. Keep fire free of yellow tendrils, wire-like trails and connecting beams. Preserve each class's identity, original effects and network timing.
