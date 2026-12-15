# Inventory, quest feedback and projectile timing

This update addresses repeated quest progress feedback on unrelated actions, inventory restoration of items outside the starter catalog, and direct projectile damage occurring at cast release.

## Inventory and quest feedback

`MMOCharacterPersistenceAgent` previously restored inventory by changing bags, clearing slots and repopulating each slot. Every intermediate change notified the quest log and inventory windows. An existing collection count could temporarily fall to zero and rise again, creating another progress popup even when the authoritative count was unchanged. Combat skill updates could also trigger this full restoration.

`MMOInventoryContainer.BeginUpdate()` now coalesces a complete restore into one notification. Quest collection recalculation is suppressed during authoritative projection; `MMOQuestLog.RestoreState` compares the preceding and completed authoritative states, notifying only increases in existing objectives. Login, unchanged snapshots and decreases do not emit progress popups. Normal server-side collection updates remain enabled, including inventory changes from trades.

Inventory resolution now uses the complete explicit realm content catalog before the serialized starter catalog. Cracked Hoof was absent from that starter catalog and was silently skipped during restoration. Definitions are validated before the inventory is cleared, preventing an unknown definition from silently erasing existing items. The participant projection signature is recorded only after successful application.

A read-only aggregate of the live SQLite inventory confirmed stored Cracked Hooves and Greasy Snouts; no items were granted or deleted to compensate. Greasy Snout was already present in the starter catalog, so its reported disappearance does not establish a separate catalog omission. New regressions verify both items' actual visible slot icons after sale/re-loot and closed-window refresh, plus equipped-bag overflow visibility. The player's exact reported sequence still needs acceptance testing against the new client.

## Projectiles

`MMOAbilitySystem` previously applied direct targeted effects immediately at release while client VFX continued traveling. `MMOProjectileSimulation` now advances renderer-free, server-owned flights and applies effects only on impact. Resource spending and cooldowns remain at launch. Death/removal of the target or removal of the caster cancels a flight; expiration causes no damage. Aggro caused by damage therefore starts at impact; ordinary proximity aggro still applies.

`MMOProjectileSettings` supplies shared origin/target offsets, speed, lifetime and optional travel-duration bounds to authoritative flight math and client visuals. Build preparation authors Fireball and Frost Shock settings from their existing visual definitions. These are serialized gameplay data available in normal clients and the headless server; runtime code does not inspect editor assets or stripped VFX prefabs. Fireball travels at 18 units/second with a four-second lifetime. Frost Shock retains its 0.05–0.2 second bounded travel. Arcane Missiles already coordinates missile launches with channel damage ticks and is not given an additional delay. Beams, ground effects and other instant abilities retain their existing timing.

Visual arrivals remain presentation, never client authorization to deal damage. Network latency can cause small visual/result differences; this does not claim frame-perfect arrival on clients in different regions.

## Verification

All ten new Unity checks passed. The full run completed 230 checks: 228 passed, with the same two existing failures (Flamestrike ring diameter and an inventory test expecting fallback letters when a sprite is available). Seven backend checks passed on the VPS using its installed Python dependencies. Local Windows backend execution could not load the optional cryptography dependency; the complete backend run was performed on Linux instead.

The new regressions cover unchanged quest counts across unrelated loot, sale and combat-state projections, real progress increments, login/decreases, a single complete inventory notification, visible sale/re-loot icons, equipped-bag overflow, rejection of unknown definitions, projectile impact once only, moving targets, expiration without impact, and configured projectile/channel content. These are component/content checks, not an authenticated two-player gameplay walkthrough.

Release `dedicated-20261215-07` is installed. Both strict builds succeeded; deployed gameplay assembly and packed scene hashes match the Linux artifacts. Certificate-validated external health reports game protocol 3, 22 quest objects, 69 enemies and 69/69 navigation agents. The game/API are active with zero restarts, no error-priority journal entries during verification, and SQLite integrity `ok`. A verified application backup preceded graceful shutdown. The previous symlink targets release `dedicated-20261215-06`; the QuestFix client folder remains intact. No progression reset was performed.

Game protocol 3 requires the matching client and server. Local artifacts are under `C:/Users/jonsw/Documents/RPG Clone Builds/Dedicated-2026-12-15-InventoryProjectileFix/`. The persistence API and SQLite schema are unchanged. The update uses the existing VPS and adds no paid resource. Changes remain uncommitted.
