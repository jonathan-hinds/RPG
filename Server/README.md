# Dedicated realm operations and acceptance

**Active release** is Razorcrag Highlands, `dedicated-20261231-questmap64`, game protocol 64. Launch the updated [Windows client](D:/Unity/RPGCloneBuilds/QuestMap64Fix/Client/RPG%20Clone.exe) or extract the [Windows ZIP](D:/Unity/RPGCloneBuilds/QuestMap64Fix/RPG-Clone-Windows-2027-01-01-QuestMap64Fix.zip). Check the gold `!` and `?` at different zoom levels. A distant quest giver should stay on the world map and disappear from the minimap. Words for the Warchief should be ready on the first visit to Korga. Report to the Warchief should open reward selection immediately upon acceptance.

The January 1 client update lets the player arrow overlap quest icons. Walk past an NPC to check that single icons stay centered on their location and pairs keep a fixed gap. All 20 minimap tests passed. The packed Highlands scene and content exports were unchanged. The only compiled differences found in the 125 checked classes were in the map presenter. The realm stayed on protocol 64.

Both builds matched across 3,131 compiled methods in 125 classes and both content exports. The packed Highlands scenes matched Sailwatch 63 byte for byte. All 78 targeted Unity tests passed before the protocol bump. Windows startup and ZIP verification passed. All 21 backend tests passed locally and on the host. The database rehearsal preserved accounts, characters and mail. Both live services were active with zero restarts, all 835 agents on the NavMesh, 76 world objects and 37 patrols. Database integrity and access checks passed. Authenticated play remains untested.

The empty-realm switch verified `/var/backups/rpg-clone/questmap64-switch-20261231T230208Z/20261231T230208Z.sqlite`. With no players, active leases or join tickets, `sudo /opt/rpg-clone/releases/dedicated-20261231-questmap64/Api/switch_questmap64.sh rollback` restores Sailwatch 63 using the current database. Use the matching client below.

### Previous Sailwatch 63 deployment

The previous release was Razorcrag Highlands, `dedicated-20261231-sailwatch63`, game protocol 63. Use the matching [Windows client](D:/Unity/RPGCloneBuilds/Sailwatch63/Client/RPG%20Clone.exe) or extract the [Windows ZIP](D:/Unity/RPGCloneBuilds/Sailwatch63/RPG-Clone-Windows-2026-12-31-Sailwatch63.zip). Test the Exchange entrance from the loading court, both sides of the doorway, the cottages and the loft. The [Sailwatch building pass](../Docs/Sailwatch-environment.md) restored the Oathfire building scales and collision meshes and adjusted the yards and paths around them.

Both packed scenes matched the Oathfire scale and collision references for all 20 buildings. The 68 Edit Mode tests included player controller traversal in both directions and a clearance and navigation check at the saved street position. Both builds matched across 3,007 methods in 118 classes and both content exports. Windows startup and ZIP checks passed. All 21 backend tests passed locally and on the host. The migration rehearsal preserved accounts, characters and mail. Live checks confirmed database integrity, both services active with zero restarts, 835 agents on the NavMesh, 76 world objects and 37 patrols. Authenticated gameplay remains untested.

The switch verified `/var/backups/rpg-clone/sailwatch63-switch-20261231T223837Z/20261231T223837Z.sqlite`. To return to 62, move characters outside the edited terrain before logging out. With the realm empty and no active leases or tickets, run `sudo /opt/rpg-clone/releases/dedicated-20261231-sailwatch63/Api/switch_sailwatch63.sh rollback`. This retains the current database and requires the matching client below.

### Previous Sailwatch 62 deployment

The previous release was Razorcrag Highlands, `dedicated-20261231-sailwatch62`, game protocol 62. Use the matching [Windows client](D:/Unity/RPGCloneBuilds/Sailwatch62/Client/RPG%20Clone.exe) or extract the [Windows ZIP](D:/Unity/RPGCloneBuilds/Sailwatch62/RPG-Clone-Windows-2026-12-31-Sailwatch62.zip). The [Sailwatch terrain pass](../Docs/Sailwatch-environment.md) changes ground heights, collision and navigation. Test the climb from the crossing to the exchange, the upper cottages, the loft and the weighing yard.

Both strict builds passed. The two packages matched on 3,007 methods across 118 classes and both content exports. Both packed scenes passed the population, service height and quest checks. The Windows startup check and ZIP verification passed, along with 67 targeted Edit Mode tests and 21 backend tests locally and on the host. The database rehearsal preserved accounts, characters and mail. Both services were active with zero restarts, all 835 agents on the NavMesh, 76 world objects and 37 patrols. Live database integrity and access checks passed. Authenticated gameplay remains untested.

The switch verified `/var/backups/rpg-clone/sailwatch62-switch-20261231T215006Z/20261231T215006Z.sqlite`. To return to 61, have players move out of Sailwatch before logging out. With the realm empty, `sudo /opt/rpg-clone/releases/dedicated-20261231-sailwatch62/Api/switch_sailwatch62.sh rollback` restores 61 using the current database. The switch checks for saved positions inside the edited terrain. Use the matching client below.

### Previous Sailwatch 61 deployment

The previous release was Razorcrag Highlands, `dedicated-20261231-sailwatch61`, game protocol 61. Use the matching [Windows client](D:/Unity/RPGCloneBuilds/Sailwatch61/Client/RPG%20Clone.exe) or extract the [Windows ZIP](D:/Unity/RPGCloneBuilds/Sailwatch61/RPG-Clone-Windows-2026-12-31-Sailwatch61.zip). The minimap shows the current area beneath the zone. See the [Sailwatch guide](../Docs/Sailwatch-implementation.md) for the 21 new quests.

Both strict builds passed. The client and server matched across 3,007 methods in 118 classes and both content exports. Both packed scenes passed the spawn, quest and minimap checks. The Windows startup check and ZIP validation passed. All 21 backend tests passed locally and on the host. The database rehearsal preserved accounts, characters and mail. All 97 targeted content and minimap tests passed. The wider selection passed 110 of 115 tests. The five earlier failures cover Flamestrike geometry, Orjin animation and three trade cases with unresolved item IDs. Authenticated gameplay remains untested.

The initial deployment rolled back because the check omitted six worker patrols. With the check corrected to 37, both services were active with zero restarts. All 835 agents were on the NavMesh, with 76 world objects and 37 patrols. Live integrity, mail authorization and login checks passed. The switch verified `/var/backups/rpg-clone/sailwatch61-switch-20261231T174019Z/20261231T174019Z.sqlite`. Review saved positions and Sailwatch quest and item references before rollback. With an empty realm and compatible saves, `sudo /opt/rpg-clone/releases/dedicated-20261231-sailwatch61/Api/switch_sailwatch61.sh rollback` restores Redwater 60 using the current database. Switch back to the matching Redwater client as well.

### Previous Redwater 60 deployment

The previous release was Razorcrag Highlands, `dedicated-20261231-redwater60`, game protocol 60. Use the matching [Windows client](../Builds/Redwater60/Client/RPG%20Clone.exe) or extract the [Windows ZIP](../Builds/Redwater60/RPG-Clone-Windows-2026-12-31-Redwater60.zip). The [Redwater pass](../Docs/Redwater-environment.md) changes the terrain, watch stairs, collision and navigation. Check the east road from Oathfire, the council square, the canyon and the north pass.

Both strict builds passed. The release kept Oathfire 59's Shaman code, verified across 143 methods per platform. Client and server matched on 2,927 methods in 114 classes after normalizing two build paths embedded by RenderGraph. Both content exports matched. Both packed scenes passed the watch, household, NPC, quest and spawn checks. Windows startup and ZIP validation passed. All 21 backend tests passed locally and on the host. The database rehearsal preserved accounts, characters and mail. Both services were active with zero restarts. All 772 agents were on the NavMesh, with 50 world objects and 15 patrols. Database integrity, login enforcement and mail authorization passed. Authenticated gameplay remains untested.

The switch verified `/var/backups/rpg-clone/redwater60-switch-20261231T034519Z/20261231T034519Z.sqlite`. Check for characters saved on the new towers before rolling back. With the realm empty, `sudo /opt/rpg-clone/releases/dedicated-20261231-redwater60/Api/switch_redwater60.sh rollback` restores Oathfire 59 using the current database. Use the matching Oathfire client after rollback.

### Previous Oathfire 59 deployment

The previous release was Razorcrag Highlands, `dedicated-20261230-oathfire59`, game protocol 59. Use the matching [Windows client](../Builds/Oathfire59/Client/RPG%20Clone.exe) or extract the [Windows ZIP](../Builds/Oathfire59/RPG-Clone-Windows-2026-12-30-Oathfire59.zip). The [Oathfire guide](../Docs/Oathfire-quest-hub.md) lists the relocated trades and Korga’s post on the west gallery. The burial ground remains at the original release point. In play, only nearby spirits see the healer.

Both strict builds passed. The packages matched across 2,927 methods in 114 classes and both content exports. All 11 death, release and visibility methods compared with Totems 58 matched on both platforms. The isolated release excluded separate Shaman edits. The affected four classes matched the deployed Totems 58 binaries across 143 methods. The packed scenes passed tower, burial ground, NPC position, quest and world checks. Windows startup and ZIP validation passed. All 21 backend tests passed locally and on the host. The migration rehearsal preserved accounts, characters and mail. Both live services had zero restarts. The realm reported 772 of 772 agents on the NavMesh, 50 world objects and 15 patrols. Database integrity, mail authorization and login enforcement passed. Authenticated gameplay remains untested.

The empty-realm switch verified `/var/backups/rpg-clone/oathfire59-switch-20261230T224830Z/20261230T224830Z.sqlite`. Before rollback, check for characters saved on the new towers. With an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261230-oathfire59/Api/switch_oathfire59.sh rollback` restores Totems 58 using the current database. Use its matching client after rollback.

### Previous Totems 58 deployment

The previous release was Razorcrag Highlands, `dedicated-20261230-totems58`, game protocol 58. Launch the [Windows client](../Builds/Totems58/Client/RPG%20Clone.exe) or extract the [Windows ZIP](../Builds/Totems58/RPG-Clone-Windows-2026-12-30-Totems58.zip). Everyone needs the matching client for the new activity snapshots. Mahru Raincaller and Naru Reedwalker teach [the four Shaman totems](../Docs/Shaman-totems.md) for free at levels 5, 6, 8 and 10. Find them in **Earth’s Manifestation**.

Both strict builds passed. The comparison matched 2,855 methods across 111 classes and both content exports. Both packages passed the trainer, ability, quest and world checks. Windows startup, art and ZIP checks passed. All 21 backend tests passed locally and on the host. The database rehearsal preserved accounts, characters and mail. Both live services had zero restarts. The realm reported 772 of 772 agents on the NavMesh, 50 world objects and 15 patrols. Database integrity, mail authorization and login enforcement passed. Authenticated casting and multiplayer tests remain pending.

The empty-realm switch verified `/var/backups/rpg-clone/totems58-switch-20261230T195423Z/20261230T195423Z.sqlite`. Before rollback, check for saved totem abilities and action bar references. With an empty realm and compatible saves, `sudo /opt/rpg-clone/releases/dedicated-20261230-totems58/Api/switch_totems58.sh rollback` restores QuestHunts 57 using the current database. Use its matching client.

### Previous QuestHunts 57 deployment

The previous release was Razorcrag Highlands, `dedicated-20261230-questhunts57`, game protocol 57. Use the [Windows client](../Builds/QuestHunts57/Client/RPG%20Clone.exe) or [Windows ZIP](../Builds/QuestHunts57/RPG-Clone-Windows-2026-12-30-QuestHunts57.zip). The [Redwater guide](../Docs/Redwater-implementation.md) covers the level 6 introduction, two early hunts and route projections. All 18 kill counters use creature populations. Existing objective IDs and ordering survive the new minimum counts. All 44 base XP rewards were reduced by 10% with whole-number rounding.

Both strict builds passed and matched on 2,752 methods across 104 classes and both content exports. The two packages matched the level gates, summaries, counters and rewards in the quest assets. All 46 targeted Unity tests, 11 planner tests and 21 backend tests passed. The backend tests also passed on the host. Windows startup, ZIP integrity and the database rehearsal passed. Live checks confirmed zero service restarts, all 772 navigation agents on the mesh, 50 world objects, 15 patrols, roster integrity and login enforcement. Authenticated quest play remains untested.

The empty-realm switch verified `/var/backups/rpg-clone/questhunts57-switch-20261230T185331Z/20261230T185331Z.sqlite`. With an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261230-questhunts57/Api/switch_questhunts57.sh rollback` restores Bristlebacks 56 with the current database. Use its matching client after rollback.

### Previous Bristlebacks 56 deployment

The previous release was Razorcrag Highlands, `dedicated-20261230-bristlebacks56`, game protocol 56. Use the [Windows client](../Builds/Bristlebacks56/Client/RPG%20Clone.exe) or [Windows ZIP](../Builds/Bristlebacks56/RPG-Clone-Windows-2026-12-30-Bristlebacks56.zip). The updated terrain, collision and navigation require the matching client. See the [Bristleback kit](../Docs/Bristlebacks/Kit/Review.html) and [roads](../Docs/Bristlebacks/Trails/Review.html).

Both strict builds passed. Their content exports and 2,756 methods across 104 classes matched. Both packed worlds contained the ten camps and five Den groups, 43 road groups, 81 Bristleback homes and 134 kit placements. The client included all 14 detailed meshes and 14 distance meshes. Its headless startup and ZIP checks passed. All 21 backend tests passed locally and on the host. Both services started with zero restarts. The live realm reported 772 of 772 agents on the NavMesh, 50 world objects and 15 patrols. Database integrity, mail authorization and login enforcement passed. Authenticated gameplay remains untested.

The empty-realm switch verified `/var/backups/rpg-clone/bristlebacks56-switch-20261230T165902Z/20261230T165902Z.sqlite`. For rollback, keep the realm empty and check characters saved near the changed camps and roads. Run `sudo /opt/rpg-clone/releases/dedicated-20261230-bristlebacks56/Api/switch_bristlebacks56.sh rollback` to return to Furnace 55 with the live database. Use its matching protocol 55 client.

### Previous Furnace 55 deployment

The previous release was Razorcrag Highlands, `dedicated-20261230-furnace55`, game protocol 55. Use the [Windows client](../Builds/Furnace55/Client/RPG%20Clone.exe) or [Windows ZIP](../Builds/Furnace55/RPG-Clone-Windows-2026-12-30-Furnace55.zip). See [The Furnace](../Docs/Furnace/Review.html) and [route checks](../Docs/Furnace/Routes.txt).

Both strict builds passed. The content exports and 2,756 methods across 104 classes matched. Both packed scenes contained the two timber bridges at their new positions and angles, the cave inlet and all 22 Furnace Stalker IDs. The Windows startup and ZIP checks passed. All 21 backend tests passed locally and on the VPS. The live realm reported 772 of 772 agents on the NavMesh, 50 world objects and 15 patrols. Database integrity, mail authorization and login enforcement passed. Authenticated gameplay remains untested.

The empty-realm switch verified `/var/backups/rpg-clone/furnace55-switch-20261230T081639Z/20261230T081639Z.sqlite`. For rollback, keep the realm empty and check for characters saved near the changed Furnace terrain first. Run `sudo /opt/rpg-clone/releases/dedicated-20261230-furnace55/Api/switch_furnace55.sh rollback` to return to Cinderhook 54 with the live database. Use the matching protocol 54 client.

### Previous Cinderhook 54 deployment

The previous release was Razorcrag Highlands, `dedicated-20261229-cinderhook54`, game protocol 54. Use the [Windows client](../Builds/Cinderhook54/Client/RPG%20Clone.exe) or [Windows ZIP](../Builds/Cinderhook54/RPG-Clone-Windows-2026-12-29-Cinderhook54.zip). Both builds require the revised terrain, collision and guard positions. Older clients cannot join. See the [field gallery](../Docs/Cinderhook/Gallery.html), [guard positions](../Docs/Cinderhook/GuardPosts.html) and [test routes](../Docs/Cinderhook/Routes.txt).

Both strict builds succeeded. The two content exports and 2,756 methods matched across 104 classes. Both packed worlds contained all 42 guard IDs and home coordinates and all 11 adjusted quest coordinates. The Windows startup and ZIP checks passed. All 21 backend tests passed locally and on the VPS. Both services passed live checks with 756 of 756 agents on the NavMesh, 50 world objects and 15 patrols. Database integrity, mail authorization and login enforcement passed. Authenticated gameplay has not been tested.

The empty-realm switch verified `/var/backups/rpg-clone/cinderhook54-switch-20261230T002326Z/20261230T002326Z.sqlite`. For rollback, keep the realm empty and check for characters saved in the reshaped Hollow first. Run `sudo /opt/rpg-clone/releases/dedicated-20261229-cinderhook54/Api/switch_cinderhook54.sh rollback` to switch services and templates to DeathWalk53 with the live database. Use the matching protocol 53 client.

### Previous DeathWalk 53 deployment

The previous release was Razorcrag Highlands, `dedicated-20261229-deathwalk53`, game protocol 53. Use the [Windows client](../Builds/DeathWalk53Live/Client/RPG%20Clone.exe) or [Windows ZIP](../Builds/DeathWalk53Live/RPG-Clone-Windows-2026-12-29-DeathWalk53Live.zip). The [death walk guide](../Docs/DeathWalk.md) covers release, the graveyards, map indicators and resurrection. Older clients need this update.

The Windows death animation fix is also available as [DeathPose53](../Builds/DeathPose53/Client/RPG%20Clone.exe) and a [ZIP](../Builds/DeathPose53/RPG-Clone-Windows-2026-12-29-DeathPose53.zip). Both links above now serve the same corrected client. The server stayed on protocol 53 for that fix. Of 2,715 methods checked, only the visual rig creation method differs between this client and the deployed realm. See [standalone playback verification](../Docs/DeathWalk.md#standalone-death-animation).

The original strict builds passed with 2,715 matching methods across 101 selected classes and matching content exports. All 99 focused Unity tests passed. All 21 backend tests passed locally and on the host. Windows startup, ZIP integrity, texture and corpse navigation checks passed. The database rehearsal preserved characters, accounts and mail. The switch verified `/var/backups/rpg-clone/deathwalk53-switch-20261229T052148Z/20261229T052148Z.sqlite` with no connected players. Live checks verified both services, login enforcement, mail authorization, database integrity and all 732 navigation agents. Authenticated gameplay remains untested.

For rollback, keep players offline and review active death states first. Protocol 52 cannot preserve a death walk when saving. With an empty realm and compatible saves, `sudo /opt/rpg-clone/releases/dedicated-20261229-deathwalk53/Api/switch_deathwalk53.sh rollback` returns to Charge 52 using the live database. Use the matching older client.

### Previous Charge 52 deployment

The previous release was Razorcrag Highlands, `dedicated-20261228-charge52`, game protocol 52. Use the [Windows client](../Builds/Charge52/Client/RPG%20Clone.exe) or [Windows ZIP](../Builds/Charge52/RPG-Clone-Windows-2026-12-28-Charge52.zip). See [Warrior Charge](../Docs/Warrior-charge.md) for jumping, path validation, impact and connected test cases. Older clients lack the new cancellation event handler.

Both strict builds passed. The client and realm matched on 2,526 methods across 90 selected classes and both content exports. All 89 focused Unity checks and 20 backend tests passed. The terrain checks reached 170 of 170 accepted destinations. Windows startup and ZIP checks passed. Live checks verified both services, login enforcement, mail authorization, database integrity and 732 of 732 navigation agents. Authenticated gameplay remains untested.

The empty-realm switch verified `/var/backups/rpg-clone/charge52-switch-20261228T235858Z/20261228T235858Z.sqlite`. With the realm empty, `sudo /opt/rpg-clone/releases/dedicated-20261228-charge52/Api/switch_charge52.sh rollback` returns to Skills 52 with the live database.

### Previous Skills 52 deployment

The previous release was Razorcrag Highlands, `dedicated-20261228-skills52`, game protocol 52. Use the [Windows client](../Builds/Skills52/Client/RPG%20Clone.exe) or [Windows ZIP](../Builds/Skills52/RPG-Clone-Windows-2026-12-28-Skills52.zip). See [character tabs, profession unlearning and gathering loot](../Docs/Character-statistics.md#skills-and-gathering). The existing loot animation follows the standard loot window for herbs and skins.

Both strict builds passed with matching exports and 2,405 matching methods across 85 selected classes. The packages contain 284 gathering sites and all seven professions. The focused 152 Unity tests, four motion tests, UI capture, 20 backend tests, Windows startup and ZIP verification passed. An earlier wider run failed on the legacy Valley lodge prefab. The active Highlands scene reopened with 22 roots. Live checks passed for both services, login enforcement, mail authorization, database integrity and all 732 navigation agents. Authenticated gameplay remains untested.

The empty-realm switch verified `/var/backups/rpg-clone/skills52-switch-20261228T221139Z/20261228T221139Z.sqlite`. The previous release is Portraits 51. With an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261228-skills52/Api/switch_skills52.sh rollback` switches back using the live database. Keep players offline during rollback. Earlier builds cannot preserve forgotten profession IDs or use retrained rank-zero professions correctly.

### Previous Portraits 51 deployment

The previous release was Razorcrag Highlands, `dedicated-20261228-portraits51`, game protocol 51. Use the corrected [Windows client](../Builds/Portraits51Fix/Client/RPG%20Clone.exe) or [Windows ZIP](../Builds/Portraits51Fix/RPG-Clone-Windows-2026-12-28-Portraits51Fix.zip). This build includes live unit portraits, [character statistics](../Docs/Character-statistics.md), and the local item quality, slot and tooltip changes. The portraits draw the visible models on the client using the world pixelation effect. They add no network messages.

Portraits51Fix follows the animated head bone even when equipped armor includes its own skeleton. The revised client passed 67 focused tests, including a regression with Wolfpelt Treads. The packed assets are unchanged and 2,000 methods across 67 classes matched the deployed server. The fix required no realm restart.

Both strict builds passed. The client and server matched across 2,020 methods in 68 classes and both content exports. All 66 focused Unity checks and 20 backend tests passed. The separate legacy Valley scene test failed on a missing lodge prefab. Only Highlands is packaged for gameplay. The live checks verified both services, login enforcement, mail authorization, SQLite integrity and 732 of 732 navigation agents. Authenticated multiplayer play was not tested.

The empty-realm switch verified `/var/backups/rpg-clone/portraits51-switch-20261228T163829Z/20261228T163829Z.sqlite`. The previous release is Guard 51. Before rolling back, preserve character statistics added since deployment. The older server can discard those fields when it saves a character. With an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261228-portraits51/Api/switch_portraits51.sh rollback` reactivates Guard 51 with the live database.

### Previous Guard 51 deployment

The previous release was `dedicated-20261228-guard51`, game protocol 51. Use its [Windows client](../Builds/Guard51Together/Client/RPG%20Clone.exe) or [Windows ZIP](../Builds/Guard51Together/RPG-Clone-Windows-2026-12-28-Guard51Together.zip). [Protective Stance and Guardian abilities](../Docs/Warrior-guard.md) covers training, PvP damage, threat and connected tests. Player snapshots now carry the stance switch lock and the Shield Reprisal window.

The Guard51Together client starts [Challenge](../Docs/SpellVFX.md#guardian-abilities) on the Warrior and target together. Both show red light and steam for three seconds. Four half-sized red exclamation marks appear 140 ms apart around the Warrior's head. The ring rotates at 450 degrees per second and disappears 1.064 seconds after the cast. The change preserves Shield Reprisal and all combat timing. The dedicated server is unchanged. The revised Windows build matched 1,841 methods across 59 classes and both content exports against Guard 51. The comparison covers gameplay and networking. Separate client checks verified the mark count, rotation speed, stagger, lifetime and simultaneous start. The packaged Unity assets match the audited Guard51Orbit client.

For the original Guard 51 deployment, both strict builds passed. Checks matched 1,862 methods in 61 classes, verified the packaged world and ability data, and found all three new icons and the guard shader in the client. All 212 selected Unity tests, 20 backend tests and 11 Build Planner tests passed. Windows startup and ZIP integrity passed. The migration rehearsal preserved every account and character. No authenticated gameplay test was run.

The empty-realm switch verified `/var/backups/rpg-clone/guard51-switch-20261228T024143Z/20261228T024143Z.sqlite`. Both services, database integrity, login enforcement, mail authorization and 732/732 navigation agents passed after activation. With an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261228-guard51/Api/switch_guard51.sh rollback` restores Rage 50 using the live database. Its client and server lack the new Guardian spells.

### Previous Rage 50 deployment

The previous release was Razorcrag Highlands, `dedicated-20261227-rage50`, game protocol 50. Use the [Windows client](D:/Unity/RPGCloneBuilds/Rage50/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Rage50/RPG-Clone-Windows-2026-12-27-Rage50.zip). [Warrior Rage and barrier tests](../Docs/Warrior-rage.md) cover the resource, costs, timing and balance. The live player snapshot now includes a Rage byte. Both sides must match.

Both strict builds passed. Checks matched 1,790 methods in 56 classes and verified 726 regional placements, 52 combat profiles, all 30 tables, 44 quest rewards and 55 enemy rewards. All 192 selected Unity tests and 20 backend tests passed. Windows startup and archive checks passed. The migration rehearsal preserved every account and character. No authenticated gameplay test was run.

The empty-realm switch verified `/var/backups/rpg-clone/rage50-switch-20261227T173727Z/20261227T173728Z.sqlite`. Both services, database integrity, login enforcement, mail authorization and 732/732 navigation agents passed after activation. With an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261227-rage50/Api/switch_rage50.sh rollback` restores Recovery 49 using the live database. Use its matching client.

### Previous Recovery 49 deployment

The previous release was Razorcrag Highlands, `dedicated-20261227-recovery49`, game protocol 49. Use the [Windows client](D:/Unity/RPGCloneBuilds/Recovery49/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Recovery49/RPG-Clone-Windows-2026-12-27-Recovery49.zip). The [growth and recovery review](../Docs/Recovery-balance.md) covers all three classes, Warrior actions and repeated fights.

Both builds matched on 1,579 methods in 50 classes. Checks verified 52 combat profiles, six creation profiles, the practice profile, all 726 regional placements, 30 loot tables, 44 quest rewards and 55 enemy rewards. The 142 selected Unity tests and 20 backend tests passed. Windows startup and ZIP integrity passed. The migration rehearsal kept accounts and characters intact. No authenticated gameplay test was run.

The empty-realm switch verified `/var/backups/rpg-clone/recovery49-switch-20261227T170621Z/20261227T170621Z.sqlite`. Both services, database integrity, login enforcement, mail authorization and all 732 navigation agents passed after activation. With the realm empty, `sudo /opt/rpg-clone/releases/dedicated-20261227-recovery49/Api/switch_recovery49.sh rollback` restores Regional 48 using the live database. Use its matching client and review health caps on reentry.

### Previous Regional 48 deployment

The previous release was Razorcrag Highlands, `dedicated-20261227-regional48`, game protocol 48. Use the [Windows client](D:/Unity/RPGCloneBuilds/Regional48/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Regional48/RPG-Clone-Windows-2026-12-27-Regional48.zip). See the [regional creatures and loot guide](../Docs/Regional-creatures.md).

The empty-realm switch verified `/var/backups/rpg-clone/regional48-switch-20261227T155226Z/20261227T155226Z.sqlite`. Both services, login enforcement, database integrity, mail authorization and all 732 navigation agents passed after activation. With the realm empty, `sudo /opt/rpg-clone/releases/dedicated-20261227-regional48/Api/switch_regional48.sh rollback` restores Classic 47 using the live database. Use its matching client.

### Previous Classic 47 deployment

The previous release was Razorcrag Highlands, `dedicated-20261227-classic47`, game protocol 47. Use the [Windows client](D:/Unity/RPGCloneBuilds/Classic47/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Classic47/RPG-Clone-Windows-2026-12-27-Classic47.zip). Match client and server versions for combat timing, equipment and trainer stock.

See the [combat review](../Docs/Classic-combat.md) for the changes and encounter benchmarks. Both builds matched across 1,491 methods in 45 classes. Package checks verified the 40 combat profiles, practice target, six starting profiles, 40 weapon and shield definitions, 44 quest rewards and 42 enemy rewards. Windows startup and ZIP integrity passed. All 20 backend tests passed locally and on the host. The rehearsal preserved accounts, characters and mail.

The empty-realm switch verified `/var/backups/rpg-clone/classic47-switch-20261227T065413Z/20261227T065413Z.sqlite`. Both services, database integrity, login enforcement, mail authorization and 732/732 navigation agents passed after activation. No authenticated gameplay test was run. With the realm empty and saves compatible, `sudo /opt/rpg-clone/releases/dedicated-20261227-classic47/Api/switch_classic47.sh rollback` restores Progression 46 using the live database. Match the client and review resource caps and Shaman starting abilities before rollback.

### Previous Progression 46 deployment

Razorcrag Highlands, `dedicated-20261227-progression46`, game protocol 46. Use the [Windows client](D:/Unity/RPGCloneBuilds/Progression46Release/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Progression46Release/RPG-Clone-Windows-2026-12-27-Progression46.zip). Use matching clients because merchant stock indices changed.

The [progression guide](../Docs/Progression.md) and [audit](../Docs/Progression-validation.md) cover combat, recovery, XP, retired stock and playtesting. Both strict builds passed. The check matched 1,484 methods across 45 classes and verified the packaged rewards for 44 quests and 42 enemy definitions. Creation templates match. Windows startup and ZIP integrity passed. All 20 backend tests passed locally and on the host. The rehearsal preserved accounts, characters and mail. There was one existing inventory reference to the retired coin before deployment, and no mail references. Realm admission removes the coin and retains earned XP.

The empty-realm switch verified `/var/backups/rpg-clone/progression46-switch-20261227T045349Z/20261227T045349Z.sqlite`. Both services, database integrity, login enforcement, mail authorization and 732/732 navigation agents passed after activation. No authenticated gameplay test was run. For an empty realm with compatible saves, `sudo /opt/rpg-clone/releases/dedicated-20261227-progression46/Api/switch_progression46.sh rollback` restores Weapons 45 with the live database. Match client versions and account for the previous Mage mana cap and test merchant stock before rollback.

The deployment uses the existing OVHcloud VPS-1 in Virginia, `135.148.16.173`. Its reviewed order quoted $5.35/month including tax. No additional VM, managed database, domain, paid monitoring or other paid add-on was purchased. Renewal/promotion terms remain those of the user's OVH order; the authorized total ceiling is $20/month.

### Previous Weapons 45 deployment

Razorcrag Highlands, release `dedicated-20261226-weapons45`, game protocol 45. Use the [Windows client](D:/Unity/RPGCloneBuilds/Weapons45/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Weapons45/RPG-Clone-Windows-2026-12-26-Weapons45.zip).

The [Oathfire guide](../Docs/Oathfire-weapons.md) lists Runa Ironhand's stock, all 30 drops and the combat changes. Both strict builds passed. Both packages contain the 40 new items, class growth defaults and updated attack coefficients. All 2,861 compared release methods matched. The Windows startup check ran without logging in. The 20 backend tests passed locally and on the host.

The empty-realm switch verified `/var/backups/rpg-clone/weapons45-switch-20261227T013551Z/20261227T013551Z.sqlite`. Both services, navigation, database integrity and unauthenticated request checks passed. Before rollback check inventory, equipment, banks and mail for the new items, including vendor variants. On an empty realm with compatible saves, `sudo /opt/rpg-clone/releases/dedicated-20261226-weapons45/Api/switch_weapons45.sh rollback` switches to Cleansing Rain 43 using the live database.

### Previous Cleansing Rain 43 deployment

Razorcrag Highlands, release `dedicated-20261225-cleansingrain43`, game protocol 43. Use the [Windows client](D:/Unity/RPGCloneBuilds/CleansingRain43/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/CleansingRain43/RPG-Clone-Windows-2026-12-25-CleansingRain43.zip).

Shaman trainers teach Healing Beam (Rank 2) at level 8 for 250 copper and Cleansing Rain at level 9 for 275 copper. Find both in **Earth's Healing** after training. The [playtest guide](D:/Unity/RPGCloneBuilds/CleansingRain43/Verification.md) covers the five healing ticks, refresh timing and casting with another player.

Both strict builds passed. All 2,856 compared methods matched, and package checks verified both trainer offers, healing values and timing, plus the Windows rain icon and shader. All 52 targeted Unity tests passed. The 20 backend tests passed locally and on the host. The database rehearsal preserved accounts, characters and mail. Windows startup and ZIP integrity passed. Connected casting and persistence remain for player testing.

The empty-realm switch verified `/var/backups/rpg-clone/cleansingrain43-switch-20261225T191340Z/20261225T191340Z.sqlite`. Both services, database integrity, authentication checks and navigation passed after deployment. Check for saved Shaman spells and action bar references before rollback because protocol 42 lacks these spells. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261225-cleansingrain43/Api/switch_cleansingrain43.sh rollback` restores Leatherworking 42 with the live database.

### Previous Leatherworking 42 deployment

Razorcrag Highlands, release `dedicated-20261225-leatherworking42`, game protocol 42. [Windows client](D:/Unity/RPGCloneBuilds/Leatherworking42/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Leatherworking42/RPG-Clone-Windows-2026-12-25-Leatherworking42.zip).

Tavra teaches Leatherworking near Quartermaster Grakka in the Oathfire trade court. A level 5 leather wearer with a free primary profession slot can train and make Rawcord Gloves with 12 copper and 6 Leather Scraps. See the [playtest guide](D:/Unity/RPGCloneBuilds/Leatherworking42/Verification.md) and [20 recipes](D:/Unity/RPGCloneBuilds/Leatherworking42/Patterns.md).

Both strict builds passed. All 2,826 compared methods matched. Package checks verified all 20 recipes and the 19 wearable items, including stats and equipment visual references. The Windows client also passed checks for 20 icons, 19 textures, startup and ZIP integrity. All 20 backend tests passed locally and on the host. The database rehearsal preserved accounts, characters and mail. Connected crafting, equipping and persistence remain for player testing.

The empty-realm switch verified `/var/backups/rpg-clone/leatherworking42-switch-20261225T151335Z/20261225T151335Z.sqlite`. Both services, database integrity, authentication checks and navigation passed after deployment. Before rollback, check for saved Leatherworking progress or items because protocol 41 lacks these definitions. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261225-leatherworking42/Api/switch_leatherworking42.sh rollback` restores Tailoring 41 with the live database.

### Previous Tailoring 41 deployment

Razorcrag Highlands, release `dedicated-20261225-tailoring41`, game protocol 41. [Windows client](D:/Unity/RPGCloneBuilds/Tailoring41/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Tailoring41/RPG-Clone-Windows-2026-12-25-Tailoring41.zip).

Sella teaches Tailoring in the Oathfire trade court for 10 copper. Quartermaster Grakka sells Coarse Thread for 2 copper. The [playtest guide](D:/Unity/RPGCloneBuilds/Tailoring41/Verification.md) covers the 18 patterns, gear previews, and connected checks that remain untested.

Both strict builds passed with 2,825 matching compiled methods. The packages contained all 18 recipes and 17 wearable items. The Windows package contained all 20 new icons and 17 gear textures. All 20 backend tests passed locally and on the host. The full [Unity run](D:/Unity/RPGCloneBuilds/Tailoring41/UnityTests.xml) passed 492 of 510 tests, including the 123 previous focused tests and three Tailoring tests. Eight failures involved loading Orcish Starter Valley, which is excluded from these builds. Ten other failures covered combat, visuals, creatures, quests, trading and party presentation.

The empty-realm switch verified `/var/backups/rpg-clone/tailoring41-switch-20261225T035547Z/20261225T035547Z.sqlite`. Live database, service, login enforcement and navigation checks passed. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261225-tailoring41/Api/switch_tailoring41.sh rollback` restores the Balance 40 binaries with the live database. Check for saved Tailoring progress and items before rollback because protocol 40 lacks these definitions.

### Previous Balance 40 deployment

Razorcrag Highlands, release `dedicated-20261225-balance40`, game protocol 40. [Windows client](D:/Unity/RPGCloneBuilds/Balance40/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Balance40/RPG-Clone-Windows-2026-12-25-Balance40.zip).

Natural health and mana regeneration starts 10 seconds after combat ends for all classes and enemies. Mana-per-five effects keep their independent timing. Warrior Charge deals 5 plus 17.5% of Attack Power. Warrior Thunderclap deals 8 plus 12.5% of Attack Power per target. Both Thunderclap variants have a 3-unit radius. Bristleback Invaders retain their 25% coefficient. Gouge hits for 4 plus 42.5% of adjusted weapon damage and keeps the original bleed.

Both strict builds passed, with 2,823 matching compiled methods. All 123 focused Unity tests and 20 backend tests passed. The [server](D:/Unity/RPGCloneBuilds/Balance40/server-audit.log) and [client](D:/Unity/RPGCloneBuilds/Balance40/client-audit.log) package checks verified the balance values and identical bleed data. Windows startup, ZIP integrity, live database, services, login enforcement and navigation checks passed. [Connected gameplay checks](D:/Unity/RPGCloneBuilds/Balance40/Verification.md) remain untested.

The empty-realm switch verified `/var/backups/rpg-clone/balance40-switch-20261225T004439Z/20261225T004439Z.sqlite`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261225-balance40/Api/switch_balance40.sh rollback` restores Stance 39 with the live database. Use matching clients.

### Previous Stance 39 deployment

Razorcrag Highlands, release `dedicated-20261224-stance39`, game protocol 39. [Windows client](D:/Unity/RPGCloneBuilds/Stance39Hud/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Stance39Hud/RPG-Clone-Windows-2026-12-24-Stance39Hud.zip).

The HUD update clears the range tint when there is no selected target. Mana and equipment requirements still apply. All [103 focused tests](D:/Unity/RPGCloneBuilds/Stance39Hud/UnityTests.xml) passed. The [compiled comparison](D:/Unity/RPGCloneBuilds/Stance39Hud/VerifyMethods.txt) against the deployed server matched 2,821 methods. Only the two methods that determine icon color changed. Casting rules and protocol 39 are unchanged.

Warrior trainers offer Bash (Rank 2) at level 8 for 250 copper and [Protective Stance](../Docs/SpellVFX.md#protective-stance) at level 9 for 275 copper. Bash deals 23 plus 25% of attack power and starts a ten-second cooldown across both ranks. Protective Stance requires a shield, halves outgoing damage and triples threat on the damage dealt, total block value and the shield's armor. Unequipping the shield or dying ends the stance. The lesson persists across sessions. The active stance lasts for the current session only.

The original release passed both strict builds. All [102 focused tests](D:/Unity/RPGCloneBuilds/Stance39/UnityTests.xml) passed and 2,823 compiled methods matched. All 20 backend tests passed locally and on the VPS. The Windows startup, archive, live service, database, mail, login and navigation checks passed. See the [Unity clip](D:/Unity/RPGCloneBuilds/Stance39/ProtectiveStance.mp4) and [connected gameplay checklist](D:/Unity/RPGCloneBuilds/Stance39/Verification.md). Authenticated gameplay and observer playback remain untested.

The empty-realm switch verified `/var/backups/rpg-clone/stance39-switch-20261224T233548Z/20261224T233548Z.sqlite`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261224-stance39/Api/switch_stance39.sh rollback` returns to Molten 38 with the live database. Review learned abilities and saved slots before rollback because the older catalog lacks both lessons. Use matching clients.

### Previous Molten 38 deployment

Razorcrag Highlands, release `dedicated-20261224-molten38`, game protocol 38. Use the [Windows client](D:/Unity/RPGCloneBuilds/Molten38/Client/RPG%20Clone.exe) or [verified Windows ZIP](D:/Unity/RPGCloneBuilds/Molten38/RPG-Clone-Windows-2026-12-24-Molten38.zip).

Mage trainers teach [Molten Armor](../Docs/SpellVFX.md#molten-armor) at level 11 for 350 copper. The instant spell costs 100 mana and grants 50 armor for 30 minutes. Melee attackers take 2 Fire damage plus half the mage's current spell power. Casting either mage ward replaces the other. See the [Unity preview](D:/Unity/RPGCloneBuilds/Molten38/MoltenArmor.mp4) and [connected gameplay checklist](D:/Unity/RPGCloneBuilds/Molten38/Verification.md).

Both strict builds passed with 2,719 matching methods. All 39 focused Unity tests and 20 backend tests passed. The Windows startup, package, live service, database, mail authorization and navigation checks passed. Authenticated gameplay remains untested.

The empty-realm switch verified `/var/backups/rpg-clone/molten38-switch-20261224T205728Z/20261224T205728Z.sqlite`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261224-molten38/Api/switch_molten38.sh rollback` returns to Highlands 37 with the live database. Review learned abilities first because the previous catalog lacks Molten Armor. Use matching clients. The forward command takes `highlands`.

### Previous Highlands 37 deployment

Release `dedicated-20261224-highlands37`, game protocol 37. Use the [Windows client](D:/Unity/RPGCloneBuilds/Highlands37/Client/RPG%20Clone.exe) or [verified Windows ZIP](D:/Unity/RPGCloneBuilds/Highlands37/RPG-Clone-Windows-2026-12-24-Highlands37.zip).

See [Cooking and cloth](../Docs/Highlands-Cooking.md) for all 13 meals and linen drop rates. For connected testing, switch targets during Petrify, check each Cinderhook fall and loot glint, and apply an enchant while the character sheet is open. Authenticated gameplay and frame timing remain unverified.

Both strict builds passed. The release checks matched 2,704 methods and verified all 13 Well Fed effects in both builds and all five new sprites in Windows. The [full run](D:/Unity/RPGCloneBuilds/Highlands37/UnityTests.xml) passed 471 of 489 tests. After a recipe window fix, [87 focused tests](D:/Unity/RPGCloneBuilds/Highlands37/FocusedTests.xml) passed. [17 unrelated failures](D:/Unity/RPGCloneBuilds/Highlands37/Verification.md) remain. All 20 backend tests passed locally and on the VPS. The Windows startup, ZIP, live database, service, login, mail authorization and navigation checks passed.

The empty-realm switch verified `/var/backups/rpg-clone/highlands37-switch-20261224T192822Z/20261224T192822Z.sqlite`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261224-highlands37/Api/switch_highlands37.sh rollback` returns to Interactions 36 with the live database. Review saved items and learned recipes first because the previous catalog lacks the three new dishes and Highland Linen. Use matching clients. The forward command takes `highlands`.

### Previous Interactions 36 deployment

Release `dedicated-20261224-interactions36`, game protocol 36. All players need the matching [Windows client](D:/Unity/RPGCloneBuilds/Interactions36/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Interactions36/RPG-Clone-Windows-2026-12-24-Interactions36.zip).

For connected testing, watch an Outrunner, Roadman and Mystic fall. Click near the fallen head and check that personal loot glints follow the body. With a second player watching, compare timed windmill repair, gathering herbs, opening rune shards, crafting, enchanting and direct corpse looting. Check movement cancellation, first debuff icons on a selected target and the [Starflare Elixir](../Docs/Oathfire-alchemy.md) bonus after reconnecting.

Both strict builds passed with 2,569 matching compiled methods. The package checks verified 231 items, 28 abilities and 44 quests in the build catalogs, Starflare in both builds and all three animation clips and states in Windows. All 20 backend tests and 127 of 128 selected Unity tests passed. The unshipped Orcish Starter Valley scene still lacks its Horncrest Lodge prefab. Windows startup, ZIP integrity, database integrity, login enforcement, mailbox authorization and 732/732 navigation agents passed. Authenticated gameplay remains untested for this release.

The empty-realm switch verified `/var/backups/rpg-clone/interactions36-switch-20261224T164039Z/20261224T164039Z.sqlite`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261224-interactions36/Api/switch_interactions.sh rollback` restores Cloaks 35 with the live database. Review new Starflare items and learned recipes before rollback because the earlier catalog lacks them. Use matching clients. The forward command takes `highlands`.

### Previous Cloaks 35 deployment

Release `dedicated-20261224-cloaks35`, game protocol 35. [Windows client](D:/Unity/RPGCloneBuilds/Cloaks35/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Cloaks35/RPG-Clone-Windows-2026-12-24-Cloaks35.zip).

The [cloak catalog](../Docs/Cloaks.md) lists twelve drops and eight choices across Orders in the Ash and The Long Patrol. Both builds contain the same 20 new item IDs. Existing quest histories are unchanged. The Cinderhook Mystic, Outrunner and Roadman wear cloaks.

Both strict builds passed with 2,373 matching release methods. Eight focused Unity tests, 20 backend tests, the packaged item checks, Windows startup, archive integrity, database integrity and live realm checks passed. The deployment reported 732 of 732 navigation agents on the mesh. No authenticated gameplay session was run. For connected acceptance, check a personal drop, one reward choice, persistence after reconnect and stow/draw transitions from another client's perspective.

The empty-realm switch verified `/var/backups/rpg-clone/cloaks35-switch-20261224T084205Z/20261224T084205Z.sqlite`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261224-cloaks35/Api/switch_cloaks.sh rollback` restores Petrify 34 using the live database. The earlier catalog cannot resolve cloak IDs. Review any awarded items before rolling back.

### Previous Petrify 34 deployment

Release `dedicated-20261224-petrify34`, game protocol 34. Use the matching [Windows client](D:/Unity/RPGCloneBuilds/Petrify34/Client/RPG%20Clone.exe) or [Windows ZIP](D:/Unity/RPGCloneBuilds/Petrify34/RPG-Clone-Windows-2026-12-24-Petrify34.zip).

Mage trainers teach Fireball (Rank 2) at level 8 for 250 copper and [Petrify](../Docs/SpellVFX.md#petrify) at level 10 for 300 copper. Rank 1 remains available. Protocol 34 carries the remaining Petrify duration on both player and enemy runtime messages.

For connected acceptance, test an opener and an enemy already attacking another party member. Let one cast expire, interrupt one with damage and switch another to a second target. Check that threat survives, the mage stays in combat, and both clients see release before the smoke clears. Repeat in a duel with a cast in progress and a periodic damage tick. Confirm the one-target limit separately for two mages. Successful repeats use 20, 10, 5 and 2.5 seconds with 100%, 75%, 50% and 25% hit chance. The target recovers 20% of maximum health and mana per second. Resistance resets 20 seconds after release.

Both strict builds passed with 2,261 matching compiled methods. All 20 backend tests and 99 of 102 selected Unity tests passed, including the six spell checks. Three trade settlement failures matched Party 21. Windows startup, ZIP integrity, packed trainer and ability data, database integrity, login enforcement and 732/732 navigation agents passed. The [Unity preview](D:/Unity/RPGCloneBuilds/Petrify34/Petrify.mp4) shortens the hold. No authenticated gameplay test was run.

The empty-realm switch verified `/var/backups/rpg-clone/petrify34-switch-20261224T044831Z/20261224T044831Z.sqlite`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261224-petrify34/Api/switch_petrify.sh rollback` restores Registry 33 using the live database. The old release cannot resolve the two new ability IDs. Use matching clients. The forward command takes `highlands`.

### Previous Registry 33 deployment

Release `dedicated-20261223-registry33`, game protocol 33. Everyone needs the matching [Windows client](D:/Unity/RPGCloneBuilds/Registry33/Client/RPG%20Clone.exe) or the extracted [Windows ZIP](D:/Unity/RPGCloneBuilds/Registry33/RPG-Clone-Windows-2026-12-23-Registry33.zip).

In [Redwater](../Docs/Redwater-implementation.md), Vessa serves the Trading Hall registry desk. The mailbox stands beside the short rear steps. The realm checks proximity to the corresponding service in either town. To verify in a connected session, deposit an item in Oathfire and withdraw it in Redwater, then send and collect mail across towns.

Both strict builds passed and 2,092 compiled methods matched. All 20 backend tests passed. Unity passed 178 of 179 tests, including the registry placement check. The unshipped Orcish Starter Valley scene still lacks its Horncrest Lodge prefab. The Windows startup, ZIP, live database, login enforcement, mailbox authorization and 732/732 navigation agent checks passed. No authenticated gameplay session was run.

The switch verified `/var/backups/rpg-clone/registry33-switch-20261224T035510Z/20261224T035510Z.sqlite`. With an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261223-registry33/Api/switch_registry.sh rollback` restores Grounding 32 with the live database. Use the matching clients. The forward command takes `highlands`.

### Previous Grounding 32 deployment

Release `dedicated-20261223-grounding32`, game protocol 32. [Windows client](D:/Unity/RPGCloneBuilds/Grounding32/Client/RPG%20Clone.exe) and [Windows ZIP](D:/Unity/RPGCloneBuilds/Grounding32/RPG-Clone-Windows-2026-12-23-Grounding32.zip).

Check all [nine trade NPCs](../Docs/Highlands29.md#at-oathfire) after entering the zone. Durgan and Velara had the largest drop from their original positions. Select each vendor, turn them by talking from different sides and check that the boots and targeting ring remain on the ground. All four vendors and five profession trainers now use the same placement routine. Their models align with the terrain independently of the interaction capsules.

Both strict builds passed. The release check matched 2,064 compiled methods. All 235 focused Unity tests and 20 backend tests passed. Across 16 sampled idle poses per site the soles cleared the terrain by 0.5â€“9 mm. Windows startup, ZIP integrity, live database and login checks, mail authorization and 732/732 navigation agents passed. No authenticated gameplay session was run.

The empty-realm switch verified `/var/backups/rpg-clone/grounding32-switch-20261224T024301Z/20261224T024301Z.sqlite`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261223-grounding32/Api/switch_grounding.sh rollback` restores Oathfire 31 with the live database. Use the matching clients. The forward command takes `highlands`.

### Previous Oathfire 31 deployment

Release `dedicated-20261223-oathfire31`, game protocol 31. Everyone needs the matching [Windows client](D:/Unity/RPGCloneBuilds/Oathfire31/Client/RPG%20Clone.exe) or the extracted [Windows ZIP](D:/Unity/RPGCloneBuilds/Oathfire31/RPG-Clone-Windows-2026-12-23-Oathfire31.zip).

Oathfire's shops and trainers remain under the western canopy. Check that the district pin is absent on both maps. Eight of the [27 enchantments](../Docs/Oathfire-enchanting.md) have new effects and reagent costs. Equipped gear and learned lessons retain their identifiers. Check Shield +2% Block Chance at skill 32 and 2H Weapon +2% Melee Crit at skill 50 with Shift comparison, then equip and reconnect.

Both strict builds passed. The release comparison matched 2,051 compiled methods and all 27 packaged enchantments. The 224 focused Unity tests and 20 backend tests passed. An expanded 233-test run had one failure opening the unshipped Orcish Starter Valley scene, which references a missing Horncrest Lodge prefab. The Windows startup, ZIP integrity, database, login enforcement, mail authorization and 732/732 navigation agent checks passed. No authenticated playtest was run.

The empty-realm switch verified `/var/backups/rpg-clone/oathfire31-switch-20261223T233615Z/20261223T233615Z.sqlite`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261223-oathfire31/Api/switch_oathfire.sh rollback` restores Enchantments 30 with the live database. The previous client and server interpret the same eight IDs using their former bonuses. The forward command takes `highlands`.

### Previous Enchantments 30 deployment

Release `dedicated-20261223-enchantments30`, game protocol 30. All players need the matching [Windows client](D:/Unity/RPGCloneBuilds/Enchantments30/Client/RPG%20Clone.exe) or the extracted [Windows ZIP](D:/Unity/RPGCloneBuilds/Enchantments30/RPG-Clone-Windows-2026-12-23-Enchantments30.zip).

Ilyra's [enchanting guide](../Docs/Oathfire-enchanting.md) lists all 27 enchants. The ten lessons missing from Highlands 29 retain their saved IDs and now target obtainable equipment. A character who already learned a lesson can select it under the new slot. To check a new lesson, train Wand +1 Intellect at skill 8, spend one Glimmer Dust on a wand, then reconnect and check the tooltip.

Both strict builds passed. The client and server matched on 2,027 compiled methods and all 27 packaged enchants. All 155 targeted Unity tests and 20 backend tests passed. The Windows startup and ZIP checks passed. Both services, database integrity, login enforcement, mail authorization and 732/732 navigation agents passed live checks. No authenticated gameplay session was run.

The empty-realm switch verified `/var/backups/rpg-clone/enchantments30-switch-20261223T231625Z/20261223T231625Z.sqlite`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261223-enchantments30/Api/switch_enchantments.sh rollback` restores Highlands 29 with the live database. Protocol 29 lacks the ten restored recipes. Check for affected items before rollback and keep affected characters offline until their items can be resolved. The forward command takes `highlands`.

### Previous Highlands 29 deployment

Release `dedicated-20261223-highlands29`, game protocol 29. Everyone needs the matching [Windows client](D:/Unity/RPGCloneBuilds/Highlands29/Client/RPG%20Clone.exe) or the full [Windows ZIP](D:/Unity/RPGCloneBuilds/Highlands29/RPG-Clone-Windows-2026-12-23-Highlands29.zip).

The [Highlands 29 playtest guide](../Docs/Highlands29.md) covers casting, combat exit, enemy visuals, NPC selection, the western Oathfire Trade District, enchanting, Shift comparisons, Frostbolt and Galestride.

Both strict builds passed. The release check matched 1,985 compiled methods. All 145 targeted EditMode tests and 20 backend tests passed. The packaged data checks covered 17 enchantments, the slow and the potion duration. Windows startup and ZIP integrity passed. Both live services, login enforcement, SQLite integrity, mail authorization and 732/732 navigation agents passed verification. No authenticated gameplay session was run.

The empty-realm switch verified `/var/backups/rpg-clone/highlands29-switch-20261223T222843Z/20261223T222843Z.sqlite`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261223-highlands29/Api/switch_highlands.sh rollback` restores Mail 28 with the live database. Use matching Mail 28 clients. The forward command takes `highlands`.

### Previous Mail 28 deployment

Release `dedicated-20261223-mail28`, game protocol 28. Use the [Windows client](D:/Unity/RPGCloneBuilds/Mail28/Client/RPG%20Clone.exe) or extract the full [Windows ZIP](D:/Unity/RPGCloneBuilds/Mail28/RPG-Clone-Windows-2026-12-23-Mail28.zip). All players need the matching client.

Right-click the [Oathfire mailbox](../Docs/Oathfire-mail.md) near Branna at X 2078, Z 469. The realm stores mail for logged-out characters, including alts. For an end-to-end check, send an item and coins to an alt, switch characters, verify the unread indicator, Shift-click the inbox row and check the balances again after reconnecting.

Both strict builds passed. The comparison matched 1,155 compiled methods and both packages contained the mailbox prefab. All 24 targeted Unity tests and 20 backend tests passed. The Windows startup and archive checks passed. The live services passed database integrity, name-index coverage, login and mail authorization checks with 732/732 navigation agents on the mesh. No authenticated mail exchange was run.

The migration rehearsal preserved the roster. The empty-realm switch verified `/var/backups/rpg-clone/mail28-switch-20261223T202517Z/20261223T202518Z.sqlite`. The previous release is Frostbolt 27. Emergency rollback on an empty realm uses `sudo /opt/rpg-clone/releases/dedicated-20261223-mail28/Api/switch_mail.sh rollback` with matching clients. Protocol 27 cannot access pending mail or enforce mail-related character deletion checks. The switch script's lease check uses a numbered SQLite parameter that needs updating before a Python 3.14 upgrade.

### Previous Frostbolt 27 deployment

Release `dedicated-20261223-frostbolt27`, game protocol 27. [Windows client](D:/Unity/RPGCloneBuilds/Frostbolt27/Client/RPG%20Clone.exe) and [Windows ZIP](D:/Unity/RPGCloneBuilds/Frostbolt27/RPG-Clone-Windows-2026-12-23-Frostbolt27.zip).

Izra Cinderlight teaches Frostbolt at level 5 and Flamestrike at level 9 for 125 copper each. Existing learned spells stay with the character. Frostbolt costs 15 mana and casts in 1.6 seconds. It deals 15 plus 50% of spell damage and refreshes a six-second 20% slow on impact. Fireball costs 20 mana. See the [Frostbolt visual study](../Docs/SpellVFX.md#frostbolt).

Both strict builds passed. The release comparison matched 878 compiled methods and the packed data checks verified flight, damage, mana, cast times, slow and trainer progression on both platforms. The Windows package also passed shader, prefab, icon, startup and ZIP checks. All 112 targeted Unity tests and ten backend tests passed. No authenticated combat session was run.

The empty-realm switch verified a backup in `/var/backups/rpg-clone/frostbolt27-switch-20261223T194631Z`. Both services, login enforcement, SQLite integrity and 732/732 navigation agents passed live checks. For emergency rollback on an empty realm, run `sudo /opt/rpg-clone/releases/dedicated-20261223-frostbolt27/Api/switch_frostbolt.sh rollback` with matching Corpse 26 clients. Protocol 26 cannot resolve a learned Frostbolt. Keep affected characters offline on the older release to preserve their spell and action bar data.

### Previous Corpse 26 deployment

Release `dedicated-20261223-corpse26`, game protocol 26. [Windows client](D:/Unity/RPGCloneBuilds/Corpse26/Client/RPG%20Clone.exe).

Corpse picking now compensates for imported model scale and places fallen creatures against the ground under the torso. The regression test sampled 36 rays at each of 708 Highlands placements with creature death animations, including 147 wolves. Each placement returned at least 25 body hits before the terrain. All 87 targeted EditMode tests and ten backend tests passed. The strict client and server builds matched across 540 checked methods. Loot generation, transfer, skinning and interaction range matched the previous compiled release. Client startup and ZIP integrity passed. No authenticated gameplay session was run.

The empty-realm deployment verified a backup under `/var/backups/rpg-clone/corpse26-switch-20261223T182958Z`. Both services, authentication enforcement, database integrity and 732/732 navigation agents passed live checks. For an empty-realm rollback to Bank 25 use `sudo /opt/rpg-clone/releases/dedicated-20261223-corpse26/Api/switch_corpse.sh rollback` and the matching Bank 25 clients.

### Previous Bank 25 deployment

Release `dedicated-20261223-bank25`, protocol 25. [Bank 25 client](D:/Unity/RPGCloneBuilds/Bank25/Client/RPG%20Clone.exe).

See [Oathfire bank and interaction changes](../Docs/Oathfire-bank.md) for Branna, bank bags, action bars, crafting targets, herb timers, loot and Charge. The matching strict builds include 210 items, 25 abilities and 44 quests. All 86 targeted EditMode checks, ten backend tests and a separate database test for private storage and reconnect passed. The release comparison matched 509 compiled methods, including the Charge coroutine. Client startup and archive checks passed. Both live services, authentication enforcement, SQLite integrity and 732/732 navigation agents were verified. No authenticated gameplay session was run.

The empty-realm switch verified a backup under `/var/backups/rpg-clone/bank25-switch-20261223T180418Z`. The deployment script `/opt/rpg-clone/releases/dedicated-20261223-bank25/Api/switch_bank.sh` refuses rollback to protocol 24 if characters have purchased bank slots or stored items. Preserve protocol 25 bank data and profession shortcuts when deploying follow-up builds.

### Previous Enchanting 24 deployment

Release `dedicated-20261223-enchanting24`, game protocol 24. Launch `D:/Unity/RPGCloneBuilds/Enchanting24/Client/RPG Clone.exe` or extract the full `RPG-Clone-Windows-2026-12-23-Enchanting24.zip` from that folder. Everyone joining the realm needs this client.

[Oathfire Enchanting](../Docs/Oathfire-enchanting.md) covers Ilyra, training, disenchanting, imprints and all 27 permanent enchantments. Both strict builds contain 210 items, 25 abilities and 44 quests. The packed Enchanting data and 325 compiled methods matched. All 12 Enchanting EditMode cases and ten backend tests passed. Windows startup, package integrity, service health, login enforcement, database integrity and 732/732 navigation agents were verified. No authenticated play session was run.

The empty-realm switch verified a backup in `/var/backups/rpg-clone/enchanting24-switch-20261223T171214Z`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261223-enchanting24/Api/switch_enchanting.sh rollback` restores Alchemy 22. Use `enchanting` to switch forward. Both directions retain the live database. Keep players offline during rollback because Alchemy 22 cannot resolve the new materials or equipment IDs. Older saves have no vendor provenance. Purchases starting with protocol 24 retain their vendor origin through trading and enchanting.

### Previous Alchemy 22 deployment

Release `dedicated-20261223-alchemy22` used protocol 22. Its matching client remains in `D:/Unity/RPGCloneBuilds/Alchemy22/Client/`.

[Oathfire Alchemy](../Docs/Oathfire-alchemy.md) lists the ten recipes, trainer location and connected gameplay checks. Both strict builds include 203 items, 25 abilities and 44 quests. The packed brew settings and 308 compiled methods matched. All 62 targeted EditMode tests and ten backend tests passed. Windows startup, release hashes, both services, login enforcement, database integrity and 732/732 navigation agents were verified. Deployment checks did not include an authenticated play session.

The empty-realm switch verified a backup in `/var/backups/rpg-clone/alchemy22-switch-20261223T152500Z`. On an empty realm, `sudo /opt/rpg-clone/releases/dedicated-20261223-alchemy22/Api/switch_alchemy.sh rollback` restores Party 21. Use `alchemy` to switch forward. Both directions retain the live database. Keep players offline during rollback because Party 21 cannot resolve Alchemy items.

### Previous Party 21 deployment

Release `dedicated-20261223-party21` used protocol 21. Its matching client remains in `D:/Unity/RPGCloneBuilds/Party21/Client/`.

[Party 21 gameplay changes and connected acceptance](PARTY21.md) covers bag deletion, shortcut removal, melee dueling, player steering, Charge and party rewards. Strict builds succeeded with 283 matching compiled methods. All eight new EditMode checks and ten backend tests passed. The suite passed 383 of 397 checks with the same 14 failures as Armor 20. Windows startup, release hashes, both services, login enforcement and 732/732 navigation agents were verified. No authenticated multiplayer session was run during deployment.

The switch verified the database backup in `/var/backups/rpg-clone/party21-switch-20261223T142733Z`. With the realm empty, run `sudo /opt/rpg-clone/releases/dedicated-20261223-party21/Api/switch_party.sh rollback` to return to Armor 20 or use `party` to switch forward. Both directions keep the live database and require the matching client.

### Previous Armor 20 deployment

Release `dedicated-20261222-armor20` used protocol 20. Its matching client remains in `D:/Unity/RPGCloneBuilds/Armor20/Client/`.

[Armor balance for levels 1â€“10](../Docs/Armor.md) covers the 95 body items, five shields, combat rules and estimated damage changes. The release preserves all 193 item IDs, 25 abilities, 44 quests and the existing creation templates. Verification covered all 100 armor and block values in both builds, 252 matching compiled methods, a Windows startup without login, and realm health with all 732 enemies on the navigation mesh. No authenticated combat session was run during deployment.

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

Player-like autonomous bots are not implemented in this migration. Existing world enemies remain server-simulated. Capacity for five humans plus 10â€“15 additional player bots has not been established.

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
