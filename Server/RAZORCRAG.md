# Razorcrag Highlands starting zone

The release pair uses a single canonical test database. A different protocol number keeps players with mismatched terrain, enemy IDs and quest layouts from joining the same simulation.

| Realm | Release | Protocol | Windows folder under Documents/RPG Clone Builds |
| --- | --- | --- | --- |
| Razorcrag Highlands | dedicated-20261215-11 | 5 | Dedicated-2026-12-15-Oathfire |
| Orcish Starter Valley | dedicated-20261215-08 | 3 | Dedicated-2026-12-15-BoarUpdate |

Open **Play Razorcrag.cmd** or the full client folder’s **RPG Clone.exe**. Press **M** for the large map. A fresh character sees the opening quests. Existing characters retain active and completed quests, gear, abilities, gold and experience.

## Switch back without resetting progress

Once everyone has left the world, run the following from the Unity project in PowerShell. This switches the installed server pair. Use the matching Windows client after the switch.

~~~powershell
./Tools/SwitchStartingZone.ps1 -Zone Valley
~~~

Use `-Zone Highlands` to return. The helper supports `-WhatIf` and requires the existing deployment key. The remote command is pinned to these two versions and refuses a different current release. Before switching, it checks connected players and the release files, stops the simulation gracefully and stops the API. It creates an integrity-checked backup under `/var/backups/rpg-clone/zone-switch-<UTC>/`. The script changes only location fields and revision counters on existing characters, stores the old scene's position and rotation in `realm_locations`, switches creation templates and the release symlink, and restarts both services. A missing bookmark requests the scene's default player spawn. Readiness checks include the protocol, world-object count, enemy count, navigation agents and UDP socket. If startup fails, the script attempts to reactivate the prior release and its locations. Check current, health and logs before retrying after any interruption. Switching just the symlink would leave locations and creation templates pointing at the wrong zone.

For future Unity builds, set `UseHighlands` in `MMORealmConfiguration.cs` to match the intended zone, wait for scripts to compile and choose **Tools → RPG Clone → Dedicated → Sync realm build scenes**. Run the project source checks before and after. The existing build request tool generates creation templates and picks the matching scene for both platforms. The original scene, its GUID, and its terrain data remain untouched. The older shipped client and server can be used immediately for rollback without rebuilding that scene.

## Oathfire release 11

Release 11 uses the revised local quest routes, occupied houses, covered smithy and replanted yards. The two strict Unity builds use game protocol 5 to prevent clients with the previous positions and collisions from joining. The quest catalog still contains 19 entries. Use a new character for a fresh playthrough.

The installer captured a verified backup at `/var/backups/rpg-clone/zone-switch-20261216T001119Z/`. All seven character rows and all six bookmarked locations matched after activation. The game and API services started with 222 of 222 agents on navigation, 22 quest objects and UDP port 7777 open. The headless log still reports stripped shaders. Windows startup reached Direct3D 12 and input initialization. No account was signed in for this check.

For a same-zone rollback from 11 to 10, use `sudo /opt/rpg-clone/releases/dedicated-20261215-11/Api/switch_starting_zone.sh foliage` on the server when the realm is empty, then use the HighlandsFoliage client with protocol 4. Run the same script with `oathfire` to return to release 11 before using the Valley switch. Both same-zone operations back up the realm and skip position migration.

## Checks

- The [Edit Mode audit](../Assets/Experimental_ClassicInspiredWorld/Review/Audit.txt) covers navigation, object identities and scene dependencies. The [map check](../Assets/Experimental_ClassicInspiredWorld/Review/Maps.txt) uses the quest provider, both HUD projection methods, and the terrain cameras. The initial loot quest has 172 possible targets. Small world-map diamonds show all creature locations while the minimap limits distant indicators to the nearest target for each creature objective.
- The API test suite includes per-zone position round trips, retention of progress, new characters and transaction rollback. A private temporary database copy on the VPS allowed a complete round trip of all six character saves. Every character field matched after returning to the original zone.
- The build directory contains reports, logs, validation images and artifact hashes. A successful startup and empty-realm health check do not establish authenticated multiplayer combat, frame rate, quest credit, reconnects or character persistence in play.

## Original Highlands deployment record (release 09)

Both strict Unity builds succeeded. The deployed assembly and packed data matched the Linux build. A verified pre-switch database backup is in `/var/backups/rpg-clone/zone-switch-20261215T212725Z/`. The post-switch database passed its integrity check. All six original positions and rotations were retained, and comparison with that backup showed all six characters unchanged apart from location fields. The HTTPS health check found 222 of 222 agents on the navigation mesh, 22 quest objects, protocol 4 and zero players online. Neither service had restarted unexpectedly. The headless player logged shader-access warnings from stripped rendering resources at startup. No gameplay exceptions or navigation failures appeared in the checked journal. The Windows client launched and responded on Direct3D 12. No account was signed in for this check.

## Foliage update

The Windows and Linux builds for release `dedicated-20261215-10` use the three layers actually painted on the original starter tile. Grass 01 has visible pixels down to its base. Grass 02, 03 and 04 have 64, 304 and 288 transparent rows respectively below the visible grass in their 560-pixel textures. The previous Highlands pass had used all four prototypes. All ground cover now uses the native Terrain detail path, including the former 510 individually placed bush objects. The shared source prefabs, textures, wind settings and original scene are unchanged.

The [ground cover audit](../Assets/Experimental_ClassicInspiredWorld/Review/GroundCover.txt) recorded 438,900 grass clumps and 33,586 bushes with no base more than 0.001 units away from terrain height and no measured slope above 30 degrees. These checks run against the reloaded terrain in Unity. The build processor checks for mismatched prototypes, profile, scatter and wind settings and loose grass or bush meshes. The Validation directory in the new build folder includes ground-level camera views and packed asset checks.

This update leaves the world identity and protocol at their existing values. Use the updated client to see the correction. The installer takes a verified database backup and skips the location transfer when patching Highlands in place. The Valley switch still uses separate location bookmarks.

The pre-update backup is in `/var/backups/rpg-clone/zone-switch-20261215T224746Z/`. After activation, both the characters and saved location tables matched this backup. The prior Highlands release 09 remains installed. The release 10 client matches the earlier foliage-only layout.
