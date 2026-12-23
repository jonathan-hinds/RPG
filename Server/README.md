# Dedicated realm operations and acceptance

The deployment uses the existing OVHcloud VPS-1 in Virginia, `135.148.16.173`. Its reviewed order quoted $5.35/month including tax. No additional VM, managed database, domain, paid monitoring or other paid add-on was purchased. Renewal/promotion terms remain those of the user's OVH order; the authorized total ceiling is $20/month.

**Active starting zone** is Razorcrag Highlands, release `dedicated-20261223-party21`, game protocol 21. Launch `D:/Unity/RPGCloneBuilds/Party21/Client/RPG Clone.exe` or extract the full `RPG-Clone-Windows-2026-12-23-Party21.zip` from that release folder. Everyone joining the realm needs the new client.

[Party 21 gameplay changes and connected acceptance](PARTY21.md) covers bag deletion, shortcut removal, melee dueling, player steering, Charge and party rewards. Strict builds succeeded with 283 matching compiled methods. All eight new EditMode checks and ten backend tests passed. The suite passed 383 of 397 checks with the same 14 failures as Armor 20. Windows startup, release hashes, both services, login enforcement and 732/732 navigation agents were verified. No authenticated multiplayer session was run during deployment.

The switch verified the database backup in `/var/backups/rpg-clone/party21-switch-20261223T142733Z`. With the realm empty, run `sudo /opt/rpg-clone/releases/dedicated-20261223-party21/Api/switch_party.sh rollback` to return to Armor 20 or use `party` to switch forward. Both directions keep the live database and require the matching client.

### Previous Armor 20 deployment

Release `dedicated-20261222-armor20` used protocol 20. Its matching client remains in `D:/Unity/RPGCloneBuilds/Armor20/Client/`.

[Armor balance for levels 1–10](../Docs/Armor.md) covers the 95 body items, five shields, combat rules and estimated damage changes. The release preserves all 193 item IDs, 25 abilities, 44 quests and the existing creation templates. Verification covered all 100 armor and block values in both builds, 252 matching compiled methods, a Windows startup without login, and realm health with all 732 enemies on the navigation mesh. No authenticated combat session was run during deployment.

The switch verified the database backup under `/var/backups/rpg-clone/armor20-switch-20261222T200517Z`. With the realm empty, run `sudo /opt/rpg-clone/releases/dedicated-20261222-armor20/Api/switch_armor.sh rollback` to return to Wands 19. Use `armor` to switch forward. Both directions verify a backup and keep the live character database in place. Use the client matching the active protocol.

### Previous Wands 19 deployment

Release `dedicated-20261222-wands19` uses protocol 19.

The release adds five mage wands and Shoot. Buy Hearthtwig Wand from Quartermaster Grakka in Oathfire for 10 copper, equip it in Ranged and use Shoot. Attack switches back to the melee weapon. Both builds contain 193 items, 25 abilities and 44 quests.

The switch verified a database backup in `/var/backups/rpg-clone/wands19-switch-20261222T183928Z`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261222-wands19/Api/switch_wands.sh rollback` returns to Wild Loot 18 Icons. Use `wands` to switch forward. Each switch installs matching creation templates and leaves the live database in place. Keep players offline during any rollback because protocol 18 cannot preserve wand items or skill progress.

### Previous Wild Loot 18 Icons deployment

Release `dedicated-20261222-wildloot18-icons` uses protocol 18. See [Wild loot](../Docs/Highlands-Wild-Loot.md) and [Cooking recipes](../Docs/Oathfire-cooking.md).

The icon update verified the backup at `/var/backups/rpg-clone/wildloot18-icons-switch-20261222T161156Z`. Use `/opt/rpg-clone/releases/dedicated-20261222-wildloot18-icons/Api/switch_loot.sh` on an empty realm. The `rollback` mode returns to `dedicated-20261222-wildloot18` and `loot` restores the icon release. Both use protocol 18.

### Previous Wild Loot 18 deployment

The switch from `dedicated-20261221-pursuit17` verified the backup at `/var/backups/rpg-clone/wildloot18-switch-20261222T153947Z`. The release script is `/opt/rpg-clone/releases/dedicated-20261222-wildloot18/Api/switch_loot.sh`. Its `rollback` and `loot` modes require an empty realm. Keep players offline during any rollback because protocol 17 cannot resolve the new inventory IDs.

### Previous Herbalism 17 deployment

See [Herbalism and connected acceptance](../Docs/Oathfire-herbalism.md). The [Highland patrols](PATROLS.md), [auto-attack](CHARACTER_MOTION.md) and [zone switch](RAZORCRAG.md) guides cover older releases.

Both builds contain the same 284 herb sites. The health report counts 50 quest objects separately from gathering sites. The switch verified a database backup in `/var/backups/rpg-clone/herbalism17-switch-20261220T235454Z`. With an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261220-herbalism17/Api/switch_herbs.sh rollback` returns to Spiralhorn 16. Use `herbs` to restore protocol 17. Keep players offline during rollback because older clients and servers cannot preserve the new herbs and profession data.

### Previous Spiralhorn 16 deployment

The [Redwater grazing areas](../Docs/Redwater.md) add 24 docile Spiralhorns, bringing the Highlands to 732 enemies. The protocol 16 switch verified a backup in `/var/backups/rpg-clone/spiralhorn16-switch-20261220T174209Z`. For an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261220-spiralhorn16/Api/switch_herds.sh rollback` switches to Cooking 15. Use `herds` to go forward. Keep players offline during a rollback because older builds cannot preserve skinning progress and the new items.

### Previous Cooking 15 deployment

The December 20 switch verified a backup under `/var/backups/rpg-clone/cooking15-switch-20261220T070045Z`. The release before Cooking 15 was `dedicated-20261219-patrolarmor14`. With an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261220-cooking15/Api/switch_cooking.sh rollback` restores that release and its creation templates. Use `cooking` in place of `rollback` to switch forward. Each switch creates a verified backup. The script leaves the live character database in place. Protocol 14 cannot preserve new cooking items and skills on subsequent character saves. Keep the realm empty during any temporary rollback until protocol 15 is restored or a data recovery plan is in place.

Previous Valley release: `dedicated-20261215-08`, with game protocol 3. Use the updated client in `C:/Users/jonsw/Documents/RPG Clone Builds/Dedicated-2026-12-15-BoarUpdate/` for the new Boars and level 4/5 variants. The deployed gameplay assembly and scene-data hashes match the successful Linux build. Live checks show 22 independently identified quest objects, 87 enemies, 87/87 navigation agents, an active game socket/API, no process restarts and a healthy SQLite database. The preceding release `dedicated-20261215-07` remains the previous symlink target, paired with its InventoryProjectileFix client. These checks had no authenticated players connected and do not establish full gameplay acceptance. See [BOAR_DEPLOYMENT.md](BOAR_DEPLOYMENT.md) for this deployment, [INVENTORY_PROJECTILE_FIX.md](INVENTORY_PROJECTILE_FIX.md) for the preceding gameplay fix, and [MIGRATION.md](MIGRATION.md) for the migration map.

## Runtime and data ownership

- Human clients sign in through the existing Unity Authentication username/password flow. The API validates Unity's signing key, project, issuer, subject and token lifetime. A thirty-second, single-use ticket binds the chosen character to that account before NGO admits the connection. Five human connections are allowed.
- The actual Unity Linux Dedicated Server runs the world. Unity Transport uses DTLS with the shipped public realm certificate. The HTTPS API uses the same pinned certificate. Reusable Unity credentials are not placed in UDP connection data or in the repository.
- Movement controls and gameplay intentions go to the realm. Clients render, interpolate remote actors and predict their own movement; server positions correct that prediction. Clients cannot upload authoritative participant state, progression, inventory, currency or corpse depletion.
- The realm creates full player actors independently of a local host player. Existing combat, casts, auto-attacks, periodic effects, regeneration, enemy simulation, rewards, quest actions, gear, inventory/bags, consumables, vendors, trainers, corpse/world loot, trading and dueling use server authority. Hotbar preferences have a separate validated command and do not authorize gameplay changes.
- Realm membership and parties are separate. The context menu supports invitations, acceptance/decline, leaving, leader promotion and removal. A party has at most five members; XP/quest/loot eligibility uses the actor's actual party and existing proximity rules.
- At the first roster request for each account, the API reads that account's legacy Cloud Save roster directly using its verified Unity token. The original JSON is retained in SQLite. Thereafter the dedicated realm is canonical. Existing cloud rosters are never written by the new client/API. New characters are created from server-exported archetype templates, rather than accepting client-supplied progression or gear.
- SQLite uses WAL and full synchronization. Checkpoints update the captured actors in one transaction with revision checks and replay protection. Normal checkpoints occur every two seconds and are requested after commands. Disconnect and managed service shutdown perform a final checkpoint. A process/power failure can roll back progress since the last durable checkpoint; the SQLite transaction commits or rolls back a captured trade's participants together.

Player-like autonomous bots are not implemented in this migration. Existing world enemies remain server-simulated. Capacity for five humans plus 10–15 additional player bots has not been established.

## Installed paths and services

| Purpose | Path/service |
| --- | --- |
| Current version | `/opt/rpg-clone/current` symlink |
| Versioned artifacts | `/opt/rpg-clone/releases/` |
| Unity simulation | `rpg-realm.service`, UDP 7777 |
| Authentication/persistence API | `rpg-realm-api.service`, HTTPS 8443 |
| Database | `/var/lib/rpg-clone/realm-v1-test.sqlite` |
| Live diagnostic snapshot | `/var/lib/rpg-clone/realm-health.json` |
| Server-only certificate/key and simulation secret | `/etc/rpg-clone/` |
| Daily SQLite backup | `rpg-realm-backup.timer` / `rpg-realm-backup.service` |
| Application backups | `/var/backups/rpg-clone/`, fourteen verified snapshots retained |

The game and API run as `rpg-server`. Service filesystem permissions separate read-only release/config files from writable state. The game has a 3 GiB memory ceiling; the API has a 256 MiB ceiling. Journald storage is bounded. SSH accepts deployment keys, root/password SSH is disabled, UFW permits SSH/game/API ports and Fail2ban protects SSH.

SSH from this computer uses `C:/Users/jonsw/.ssh/rpg_clone_ovh_deploy` and the dedicated known-hosts file. Force `KexAlgorithms=curve25519-sha256` with the installed Windows SSH tools. No OVH account password or provider-wide API token is needed for routine operations. Private keys, certificate private keys and server secrets must stay outside Git and outside client builds.

Useful read-only checks over SSH:

```sh
sudo systemctl status rpg-realm rpg-realm-api --no-pager
sudo cat /var/lib/rpg-clone/realm-health.json
sudo journalctl -u rpg-realm -n 60 --no-pager
sudo systemctl list-timers rpg-realm-backup.timer
```

`/health` is public and returns API status plus a recent simulation diagnostic snapshot. Socket availability, an empty-world memory measurement and unit-test success do not establish multiplayer gameplay or capacity. Review navigation readiness and real connected-player behavior too.

`stop_realm.sh` asks the Unity process to drain using a local shutdown request file. Use `sudo systemctl stop rpg-realm` for managed shutdown. API restarts are tied to the game service; do not manually replace a running database file.

Application backups are checked with `PRAGMA integrity_check`. They are on the same VPS; the included OVH backup supplies a separate provider recovery layer under the purchased plan's actual terms. A full player-data recovery drill remains part of acceptance after test characters exist.

## Local builds and rollback

The party presentation update is built separately under `C:/Users/jonsw/Documents/RPG Clone Builds/Dedicated-2026-12-14-PartyFix/`. Its client uses the existing `dedicated-20261214-05` server without a realm restart or protocol change. Group roster snapshots now notify the HUD; frames bind/unbind on join/leave, and minimap/world-map player markers include current party members only. Disconnect/session cleanup clears cached group state. The previous client folder remains intact for comparison. Four new presentation regressions passed, and the updated complete suite returned 210 passes with the same two earlier failures. These checks do not replace a two-account test of the new client. Use the update's build result and validation notes to identify the newer client; close both older instances before testing it.

The dedicated build root is `C:/Users/jonsw/Documents/RPG Clone Builds/Dedicated-2026-12-14/`. Verify `server-build-result.json` and `client-build-result.json` before using an artifact; failed/intermediate builds are not acceptance evidence. `Launch Two Clients.cmd` opens two normal Windows clients with separate log files. Sign into a different existing account in each window, then select characters to join the same realm. The complete `Client` folder can be shared with friends; the executable alone is insufficient.

The preserved original Windows build is:

`C:/Users/jonsw/Documents/RPG Clone Builds/Legacy-3b4e081/RPG Clone.exe`

The fallback source archive is:

`C:/Users/jonsw/Documents/RPG Clone Backups/RPG-Clone-3b4e081-before-dedicated.zip`

It contains the tracked source at commit `3b4e081` (`WORLD UPDATES`) and includes the original scene/meta files. No commits, staging, pushes, branch switches or destructive Git operations were performed. To inspect the fallback source, extract the archive into a separate folder, preserving this working tree for review. The old build uses its original Relay/cloud-save path. Dedicated test progress remains in the VPS database and is not automatically copied back into those legacy saves.

The build utility prepares an explicit Resources catalog and exports server creation templates. `MMODedicatedSceneProcessor` removes presentation from the build's scene copy. It does not save those removals into the source scene. All gameplay data resolution and networking remain available in normal player builds.

The editor can accept a JSON build request in `Library/DedicatedBuild/request.json`:

```json
{"server":false,"outputPath":"C:/Users/jonsw/Documents/RPG Clone Builds/Dedicated-2026-12-14/Client/RPG Clone.exe"}
```

Use `server:true` and a Linux `.x86_64` output path for a server build. Results are written to `Library/DedicatedBuild/result.json`. `Server/install_candidate.sh` installs a staged, versioned release without replacing the database, and refuses a candidate that does not open its game socket.

## Validation and acceptance

Backend tests passed locally and on the VPS: forged/expired/wrong-project tokens, foreign character ownership, reused tickets, duplicate account admission, live roster edits, read-only imported progression, checkpoint replay and atomic rollback of a two-character checkpoint. HTTPS certificate validation and rejection of unauthenticated roster access/unauthorized internal saves were checked from this Windows computer. A backup was created and integrity-checked through the installed systemd service.

All seven final backend tests passed against the installed release on the VPS. The added backup test writes a live WAL database, creates a snapshot, changes the live state and independently opens the published snapshot to verify its older committed contents and integrity. It also checks that no separate WAL files are needed. The standalone backup test also passes on Windows; the default Windows Python lacks `cryptography`, so the full final security/store suite was rerun using the VPS's installed dependency.

The existing Unity EditMode suite produced **206 passes and two failures**. The failures are retained in `regression-results.xml`: `FlamestrikeVFXTests.Package_UsesCircularAndVolumetricMeshes_WithSharedChargeDust` (authored ring diameter differs from its assertion), and `MMOInventoryPresenterTests.ReenabledBagWindow_RefreshesItemsGrantedWhileClosed` (asserts fallback letters for an item with an icon). The corresponding presentation source/assets were not changed to satisfy these assertions. This is not a fully green regression report.

The following player-build acceptance remains essential. It must use the real VPS, separate authenticated accounts and normal builds. Same-machine clients still traverse the remote server; they do not establish the West Coast/Tennessee latency experience by themselves.

1. Run two client instances, sign into different existing accounts, choose characters and confirm server-approved entry. Check both characters' appearance, names, equipment, movement/jumps, facing and animations from both windows.
2. Invite, accept/decline, leave, promote and remove group members. Confirm unrelated realm members receive no party credit. Check out-of-range and dead-player reward eligibility.
3. Play every available quest in both accounts: prerequisites, acceptance/start items, speak credit, enemy kills, grouped credit, collection/use objects, personal corpse loot, shared object depletion/respawn, turn-in choices and inventory-full handling.
4. Check melee swings, casts/channels/cancels, charges, ground targeting, AoE, buffs/debuffs, periodic effects, mana/health, regeneration, damage/healing text and VFX. Verify both the caster and the other client see the authoritative events.
5. Verify XP/levels, currency, bag/equipment changes, consumables, buying/selling and training; close/reopen each UI. Check trade offer changes, cancellation, acceptance and both inventories/wallets after settlement. Exercise duel acceptance/countdown, nonlethal completion, boundary cancellation and cleanup.
6. Log both accounts out/in; confirm canonical saves. Restart the managed game service and repeat. Test disconnect during trade/loot and attempt a second login to the same account. Verify graceful shutdown and restore a selected application backup in an isolated copy before relying on recovery.
7. Repeat with the geographically remote friends. Record server CPU/memory/frame health and player latency during actual combat, navigation and quest traffic before making any five-player performance claim or enabling additional player bots.

No completed two-account, all-quest walkthrough or geographic gameplay benchmark is claimed by the unit/build/infrastructure checks above.
