# Dedicated realm migration change map

This document describes local working-tree changes based on `3b4e081`. Build and service checks establish that artifacts start; they do not prove every gameplay interaction. See README.md for the player acceptance checklist and retained test failures.

## Connection, identity and lifecycle

`MMONetcodeSessionService` connects every human to the fixed Virginia realm with NGO/Unity Transport DTLS. Compatibility method names remain for existing callers, but neither host nor join-code entry points create a player-hosted game. There is no local-host fallback on failure. `MMOGameplaySessionService` retains the existing session-aware gameplay interfaces, with authority supplied by `NetworkManager.IsServer`.

`MMORealmApi` pins the shipped public certificate. `realm_api.py` validates Unity Authentication JWT signatures/project/issuer/lifetime and ownership. A short-lived single-use ticket admits the chosen character; only the authenticated server connection can address that actor. `MMORealmServer` creates complete actors independently of any local player, owns connection/disconnect cleanup and registers their canonical identity. `MMOLocalPlayerContext` supplies no pretend local player on the server.

`MMORealmMessages` carries bounded, rate-limited input and intention messages. Inputs include sequence numbers and a persistent jump sequence so a lost UDP jump packet can be recovered by subsequent input. Commands have replay IDs. `MMONetcodeSharedSessionTransport` rejects client-authored authoritative state, health/progression snapshots, combat outcomes, rewards and loot depletion. Existing trade/duel intentions retain actor-to-connection checks.

## Movement, simulation and presentation

`MMOPlayerMotor` runs the same motor on the server from received controls. The local client predicts motion and receives server corrections; remote actors retain interpolation. Input expires after inactivity so a disconnected client cannot continue moving indefinitely. Client rendering, input collection, animation and movement prediction intentionally run locally; authoritative movement/outcomes belong to the realm.

`MMORealmActor` publishes canonical character snapshots and faster runtime motion/resource snapshots. `MMOSharedSessionReplicator` projects the owner's accepted inventory/gear/progression and resources, creates other players' existing remote avatars and applies authoritative ability/combat/world events even when the owner is alone. Client snapshots never replace server state. These presentation paths still require two-player visual acceptance, including the own-caster animation/VFX path.

The server activates the scene's existing baked NavMesh surface at runtime (its source GameObject was disabled), initializes the actual world and runs at 30 target frames per second. `MMODedicatedSceneProcessor` removes UI/presentation from the server build's scene copy. Source scenes are not rewritten. Headless guards avoid creating shader/material/map/VFX presentation on the server. Once-at-start headless shader warnings may still occur.

## Combat, rewards and world state

`MMOAbilitySystem` and `MMOAutoAttackController` route human intentions to `MMORealmCommandRouter`; the server runs existing cast/cooldown/resource/range/target checks and damage logic. `MMOCombatant`, regeneration and periodic buffs do not author client-side gameplay outcomes. Existing enemy AI and navigation run on the dedicated process. Shared ability/combat events remain the presentation mechanism for both the caster and observers.

`MMOPartyServices` selects the event source's explicit party rather than treating every realm occupant as grouped. Server actors apply rewards to real XP/quest/inventory components; clients render accepted state. Unrelated realm members must not receive group rewards. Existing proximity/death/eligibility policies remain and need acceptance coverage.

`MMOQuestLog` routes accept, complete, track, speak and quest-item selection to the server; the router checks quest NPC proximity and item ownership. `MMOQuestWorldInteractable` sends interaction start and completion separately. The realm validates its own duration, origin movement, current range, availability and quest need before granting items/credit and consuming the object. `MMOLootableCorpse` validates the actor's actual personal claim and remaining loot before changing inventory and corpse state. Shared respawn/depletion snapshots continue to reach the clients.

## Inventory, commerce and social interaction

`MMOInventoryContainer`, `MMOCharacterEquipment`, `MMOCurrencyWallet`, `MMOExperienceComponent` and consumable UI use intention routing plus guarded projection, rather than client-owned grants. Inventory movement, bag changes, equipment, consumption, vendor buy/sell/trash and trainer purchases are resolved against server components and authoritative item definitions. The server checks relevant NPC range, costs and ownership.

`MMOPlayerInteractionAuthority` retains the trade/duel state machines under dedicated authority. Before trade settlement it refreshes both real actors, validates both offers and writes the result into both actual inventories/wallets. A checkpoint captures all actors atomically with revision checks. Duel validation, countdown, nonlethal outcomes and cancellation run on the server. These interactions are implemented but have not been played through on two authenticated clients in this session.

`MMORealmGroups` owns explicit five-member parties, leader-only invitations, timed accept/decline, leave, kick, promotion and disconnect cleanup. `MMOPlayerInteractionPresenter` adds these actions to the existing right-click player context menu and displays invitations/errors. `MMOSocialWindowPresenter` shows realm/group state instead of host/join codes. Group membership is currently ephemeral across disconnects/server restarts.

The party presentation follow-up adds group snapshot change notifications through `MMOPartyService`. `MMOUnitFramePresenter` rebuilds party frames when membership changes, including when realm presence stays unchanged. `MMOPlayerMapMarkerProvider` filters both maps' player markers by the current explicit party; other realm players remain visible in the world. `MMOMapHudPresenter` refreshes markers on roster changes, and client disconnect/session cleanup removes stale group caches. Presentation regression tests cover snapshot join/leave, bound health changes, unrelated-player marker exclusion, HUD re-enable and session cleanup; these tests are not an end-to-end two-account networking result.

## Persistence, content and operations

`MMOCloudCharacterRosterRepository` uses the realm API. The first request reads each existing account's Cloud Save roster without writing it; `realm_store.py` retains the original and imports it once. Later dedicated progress is canonical in SQLite. New character templates come from the actual archetype assets and cannot accept arbitrary client progression/gear. `MMOCharacterPersistenceAgent` captures each server actor's identity independently of a local selected character; client saves are limited to validated hotbar preferences.

SQLite WAL/FULL transactions, revisioned batches, checkpoint replay IDs and account leases protect canonical updates. Server checkpoints run periodically and after intentions; departing actors are retained until their final captured state is durably saved, including disconnect during another checkpoint. Managed shutdown stops gameplay then drains final saves. Unexpected process/power loss can lose progress since the last durable checkpoint. State is on the same VPS, with daily integrity-checked application backups and fourteen retained files; no independent offsite database replica was purchased.

`MMORealmContent` loads an explicit Resources catalog in normal builds. Build preparation exports creation templates and checks content IDs; no UnityEditor asset-resolution fallback is used for gameplay. Linux support/toolchain packages were installed for actual Linux builds. Editor-only request utilities perform real builds and invoke existing EditMode checks; they do not supply fake networking or gameplay peers.

The service units and installer in this directory provide versioned releases, an unprivileged runtime, bounded memory/logs, automatic process restart, protected private configuration and graceful shutdown. The public certificate is included in the client; private keys and internal API secrets are kept only outside Git/on the VPS. Deployment uses the existing pinned SSH key outside the repository.

## Limits and required acceptance

No authenticated two-client walkthrough or five-player regional performance benchmark has been completed. The Windows client and Linux server must be tested together against the real VPS with the existing accounts. Verify every quest, full-inventory paths, spells/VFX, trading/dueling/groups, reconnect and durable saves using README.md before treating the migration as accepted. The existing regression suite has two retained presentation failures. Player-like bots are not implemented. The existing replication schema broadcasts character data to realm peers; it has not been redesigned for MMO-scale interest management or private inventory visibility.

The original source archive and legacy Windows build provide rollback without destructive Git operations. The legacy cloud roster is not overwritten, and dedicated test progress is not automatically merged back. Preserve the whole new build directory for testing and let the user stage/commit only after review.
