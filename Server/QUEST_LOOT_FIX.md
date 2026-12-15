# Quest, world loot and NPC target update — December 15, 2026

This update addresses three reported failures: a quest could appear available a second time while acceptance was still pending, repeated world-object placements could fail to loot, and friendly NPC targeting could send invalid attack requests.

## Shared identity correction

The quest category `worldObjectId` was also being used as the network registry key. The four Rune Shards all use `valley_rune_shard`; only one placement survived registration. This also affected repeated battle plans, fence posts, vents and repair targets. Each of the 22 placed quest objects now has a saved `stableInstanceId`. Network requests, availability/depletion snapshots and interaction leases use that instance ID. Quest matching continues to use the original category, so quest definitions and existing progress are unchanged.

All 69 enemy placements also have saved spawn IDs. Their earlier hierarchy-based fallback could differ after presentation objects were stripped for the headless build. Both builds validate identities before exporting scenes. The editor authoring utility saves IDs through Unity; no scene YAML was hand-edited. The scene GUID and the user's Navigation activation are preserved. The authoring result recorded 455 scene roots.

## Server-confirmed interaction flow

- The quest dialog disables overlapping submissions and waits for the realm result before closing. Repeated accept/complete requests against an already resolved quest are acknowledged without granting starting items or rewards again. Client quest acceptance also checks the current projected quest state.
- Opening a world object waits for the server's permission before starting the client cast presentation. Server checks still enforce actor ownership, the actual instance, duration, movement, range, availability, quest need and inventory capacity. The interaction lease allows time to inspect a loot window.
- An unchanged available-object snapshot preserves an open loot offer. Only depletion or an availability transition clears it. Previously, routine updates could erase the offer before auto-loot ran.
- World/corpse loot UI waits for command confirmation and prevents manual/automatic overlapping loot requests. A failure keeps the offer available for a retry where appropriate. Command acknowledgements use the same ordered reliable delivery mode as shared state.
- Friendly, neutral, dead and unsupported attack targets are filtered before a client attack intention is sent. The server continues to validate attack execution. Object and corpse failures now supply useful reasons such as distance, inventory capacity or an expired opening.

## Deployment and validation

Installed release: `dedicated-20261215-06`. Local artifacts: `C:/Users/jonsw/Documents/RPG Clone Builds/Dedicated-2026-12-15-QuestFix/`. Game protocol 2 requires the matching new client; the HTTPS persistence API protocol and SQLite schema are unchanged. Prior server releases and client folders remain available. An integrity-checked application backup and graceful shutdown preceded replacement; no character/quest reset or legacy Cloud Save write was performed.

Both strict builds succeeded. Deployed gameplay-assembly and packed-scene hashes match the local Linux build. External certificate-validated health and SSH checks reported game protocol 2, all 22 world quest objects, all 69 enemies and 69/69 agents on the navigation mesh, with no process restarts. SQLite integrity is `ok`. The seven backend checks passed in staging on the VPS. The full Unity run completed 220 checks: 218 passed and the same two earlier presentation assertions failed (Flamestrike ring diameter and inventory fallback letters). This is not an entirely green regression report.

Eight added regression checks cover authored identities, independent nodes in a repeated category, duplicate ID rejection, open loot retention across unchanged snapshots, four Rune Shards reaching turn-in, duplicate acceptance/start items, friendly versus hostile attack targets, and instance/movement/timing validation. The current full result and build reports are stored alongside the artifacts. These component/content checks do not claim a completed two-account quest walkthrough.

Acceptance: close both older clients and use the new launcher with the existing accounts. Resume Stones That Remember, collect through 4/4, turn it in, and verify progress after reconnect. Check other repeated-object quests, accept quests with a single click, manually loot before auto-loot, wait in an open loot window, test full inventory/range failures, and target/interact with friendly NPCs. Repeat party join/leave and hostile combat on both accounts. No commits, staging, pushes or additional paid infrastructure are required.
