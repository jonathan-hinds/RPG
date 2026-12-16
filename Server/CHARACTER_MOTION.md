# Highlands character motion release

The Virginia realm runs `dedicated-20261216-autoattack10` with game protocol 10. Launch `Builds/AutoAttack10/Client/RPG Clone.exe` or extract the full `Builds/AutoAttack10/RPG-Clone-Windows-AutoAttack10.zip`.

## Auto-attack update

The server releases a ready player swing as soon as the target enters reach. The range check accounts for both character widths and preserves vertical distance. The Windows client displays the weapon interval from the server and estimates range from visible positions. Test with a slow weapon by starting outside melee range, moving in, then stepping out and back during recovery. Switching targets and toggling attack should preserve the remaining delay.

All 44 selected Unity tests passed. The builds matched across 68 checked methods. The Windows client passed a startup check. The deployed game process, API, database integrity, 670 navigation agents and 22 world objects were verified with the realm empty. Authenticated gameplay remains unverified.

With the realm empty, run `sudo /opt/rpg-clone/releases/dedicated-20261216-autoattack10/Api/switch_autoattack.sh movement` to roll back to `dedicated-20261216-movement10`. Use `autoattack` to switch forward again. Each switch verifies a fresh database backup. Roll back to Movement10 before using the older movement switch below.

## Movement update

The server now includes the last accepted control sequence and its pre-input position in the participant stream. The owning client compares it once to the saved prediction at the same input, tracks corrections already applied in transit, and blends residual error through the land or water motor before camera follow. Differences over eight metres still cause a direct correction. The server remains authoritative.

Each enemy update tick prioritizes attackers and the nearest 40 enemies within 120 metres, then rotates through 16 spawn slots for background refresh. The duplicate reliable enemy list is gone. Distant enemies may update less frequently. The transport queue holds 512 packets. For live acceptance, check the client log and the current realm service process for queue overflows during movement, combat, changes of direction and a second player joining.

All eight new tests passed. Overall, 99 of 100 selected Unity tests passed. The older OrcishStarterValley test still encounters a missing Horncrest Lodge prefab. All ten backend tests passed. The compiled correction routine had zero backward steps across nine straight-line delay cases in `Builds/Movement10/movement-trace.csv`. These are controlled tests. In-game acceptance requires an authenticated client.

With the realm empty, use `sudo /opt/rpg-clone/releases/dedicated-20261216-movement10/Api/switch_movement.sh motion` to return to protocol 9. Use `movement` to restore protocol 10 from protocol 9. Both switches create verified backups. Return to protocol 9 first before following the older rollback instructions below.

## Previous protocol 9 release

The previous release was `dedicated-20261216-motion9` with game protocol 9. The Windows build and reports are under `Builds/CharacterMotion9/` in the Unity checkout. Launch `Client/RPG Clone.exe` or extract the entire `RPG-Clone-Windows-Motion9.zip` before launching. Older builds use a different participant snapshot layout. This release also brings the water and expanded Highlands population from the local source to the previously deployed protocol 5 realm.

## Motion and controls

- Once swimming, use the land strafe controls, including combinations with backward movement. Use right mouse with directional input to steer with the camera. Hold X to descend or Space to rise. With no planar motion, the character treads water even while rising or diving. Release Space and press it at the surface to jump. The existing game speed multiplier and jump boost are retained.
- A stationary loot window starts a kneel. Ordinary closure reverses it from the current frame. Movement closes the window, stops the pending auto-loot timer and blends back to locomotion. Already submitted item claims are still handled by the realm. Opening a vendor has no loot window effect.
- Food and water use their server-owned buffs. Either active effect sustains the seated hold. Natural completion plays the full stand-up. Moving interrupts the stationary effects and uses a brief exit without holding movement. Airborne and swimming characters cannot start these seated consumables.
- The player keeps the existing Run and WalkBackwards assignments. Human NPC visuals measure displacement and use the dedicated Walk, Run and water clips. The same rig controller exposes the interaction states. This release adds no new hostile humanoids or water pathfinding for land-only enemies.

The [Classic water discussion](https://us.forums.blizzard.com/en/wow/t/has-the-lack-of-water-jumping-been-addressed/181467), [loot interruption report](https://us.forums.blizzard.com/en/wow/t/loot-sparkles-disappear-if-looting-is-interrupted-by-movement/578724) and [Classic food requirement](https://www.wowhead.com/classic/spell=5007/food) inform these choices. Exact blend durations, the automatic stand on expiration and the jump multiplier are game-specific decisions.

## Checks and limits

Both strict builds succeeded. The two compiled assemblies matched across 34 checked methods. The 53 focused Unity tests passed, including gear binding, animator motion sampling, swim direction, NPC setup and trade. The motion tests bound 56 armor renderers and checked attachment names on 16 weapon definitions. Ten Python backend tests passed. The full Unity run passed 235 of 248. Eight failures loaded the older Valley scene with a missing Horncrest Lodge prefab, three trade fixtures failed to resolve synthetic items in that run and passed in the focused run, and two presentation checks failed for Flamestrike ring size and inventory fallback text.

The Windows startup check reached Direct3D 12 and input initialization. No account signed in. Remaining manual acceptance includes live client controls, gear clipping, spell layering in water, remote viewers, looting and consumption with real characters.

The release health check returned 670 enemies, 670 of 670 navigation agents on the mesh and 22 world objects. The verified pre-switch backup is in `/var/backups/rpg-clone/motion-switch-20261216T164432Z/`. All 12 character rows and six location rows matched after switching. The API and creation templates were preserved.

## Same-zone rollback

On the VPS, the paired switch helper checks the expected active release, refuses a busy realm, and backs up the database before switching binaries. Run `sudo /opt/rpg-clone/releases/dedicated-20261216-motion9/Api/switch_motion.sh oathfire` for the previous Oathfire protocol 5 release and its client. Use `motion` in place of `oathfire` to return to protocol 9. For an older zone change, return to Oathfire first and follow the [paired zone guide](RAZORCRAG.md).

## Rebaking

Run Blender 5.1 from the project directory on the approved SevenActions duplicate with `--background <file> --factory-startup --python-exit-code 1 -P Tools/BakeCharacterMotion.py`. The script calibrates against the existing Run clip and writes `Library/motion7.json`. In Unity choose **Tools > RPG Clone > Animation > Import seven character actions**. The seven standalone clips use the 50 fps review cadence. No Blender addon or intermediate file is required by the built game.
