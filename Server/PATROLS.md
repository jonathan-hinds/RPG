# Highland patrols · protocol 14

The Windows test client is in `Builds/PatrolArmor14/Client`. The matching ZIP is `Builds/PatrolArmor14/RPG-Clone-Windows-2026-12-19-PatrolArmor14.zip`. Keep the entire extracted folder together. The original Patrols14 client still connects on protocol 14 but can show pink hands. Replace it on each testing machine.

## Where to look

| Area | Walkers | Stops |
| --- | --- | --- |
| Oathfire | Brakka, Suli, Darra | North barricade, stalls, well and shaman |
| Oathfire outskirts | Gorun, Tala, Runi, Mevi | Pickets, hide meadows, shard trail and northern rise |
| Redwater | Ormak, Vela, Jorr | Kanruk, well, Dren, Izra and forge |
| Redwater outskirts | Korra, Brek, Sarna | Northern pass, canyon fork and eastern approach |
| Main road | Kesh, Tovan | Scout at Oathfire and merchant at Redwater |

Walkers use the shared NPC walk animation at 1.23–1.44 m/s. A one-way trip on the main road takes roughly 16–18 minutes. Town conversations are staged with timed pauses and facing. No quest giver or vendor changes location.

## Multiplayer acceptance

1. From two connected machines, watch Suli cross the market. Right-click from within five meters. Check that both clients see the stop and turn. Walk around her in range and confirm her facing follows.
2. Keep the greeting open for at least 20 seconds. Join from a third client or reconnect the observer. Both should see the same stopped NPC. Open a second greeting before closing the first. The remaining visitor should get the NPC's attention.
3. Try Goodbye, closing the window, moving away and disconnecting. The last visitor leaving should release the NPC where the route paused. A previously scheduled stop finishes its remaining time.
4. Follow a traveler past wildlife. Confirm the traveler keeps walking and awards no combat or quest credit. Check for animation or equipment issues when leaving and returning to town.
5. Check Suli and Darra in Oathfire, Mevi outside Oathfire and Brek outside Redwater. Their gloves or wraps should stay textured after walking out of view and returning.

## Runtime and checks

`MMOHighlandPatrols` defines stable route IDs, terrain coordinates, outfits, greetings, speeds and pauses. After changing a path, open the Highlands and run **Tools → RPG Clone → NPCs → Check Highland patrols**. The check samples each loop against solid scenery and checks the clock, assigned gear and noncombat prefab. It does not test live multiplayer or dynamic overlaps.

The realm and clients evaluate route time from NGO server time. The realm checks the authenticated actor and distance, then broadcasts changes in conversation state. An open window renews its lease every five seconds. A lost close expires after 15 seconds without a renewal. Clients request changed schedules on world entry, show walkers within 135 m and hide them beyond 147 m. The server creates no patrol navigation agents. Server health should show 15 patrols, 708 enemy agents on the mesh and 50 world objects.

## Walker materials

The walker prefab inherits its body materials from the imported rig. Saving temporary shader variants during NPC preview left empty overrides on all five body parts. The four walkers without gloves exposed the missing hand material. The preview now preserves the imported materials and all 15 outfits include textured hand gear. The Highland patrol check verifies the preview and all 60 armor slots.

## Same-zone rollback

The December 19 armor update verified a pre-switch backup in `/var/backups/rpg-clone/patrolarmor14-switch-20261219T210622Z`. The deployed file hashes matched the release. The empty realm reported 15 patrols, 708 of 708 enemy agents on the navigation mesh and 50 world objects. Both builds matched across 123 checked methods, and all 203 extracted Windows files matched the client build. A diagnostic copy using the release assets rendered all 90 visible meshes in four passes without missing materials or pink pixels. The headless startup check did not sign in. Two-player interaction and frame rate still need in-game verification.

With the realm empty, run `sudo /opt/rpg-clone/releases/dedicated-20261219-patrolarmor14/Api/switch_patrol_armor.sh rollback` to return to Patrols14. Use `patrols` to switch forward again. Each switch checks the current release and templates, verifies a database backup and checks the new game socket and health report.

Only from Patrols14, `sudo /opt/rpg-clone/releases/dedicated-20261219-patrols14/Api/switch_patrols.sh rollback` returns to Redwater 13. The initial patrol deployment backup was in `/var/backups/rpg-clone/patrols14-switch-20261219T202118Z`.
