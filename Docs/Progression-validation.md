# Protocol 46 progression audit and playtest plan

This is a historical snapshot. See [the protocol 47 audit](Classic-combat.md) for current combat, weapons, class baselines and test results.

## Summary

The largest discrepancies came from **what a swing used**, **when recovery could start** and **how much of a trip depended on inflated kill XP**. Keep the level costs, fixed world, equipment and coherent class gains. Use one swing calculation, separate health recovery from mana spending, and fund longer journeys at their ends. Removing zero-price stock closes a shortcut around all three systems. [Level standards](Progression.md) govern future work. [Classic comparisons](Progression-research.md) explain the reference points.

Protocol 46 was [deployed after the local audit](../Server/README.md). Values below are from code and assets unless marked as projections. Deployment verified service health and login enforcement. The audit did not include an authenticated or timed remote playthrough.

## What actually happens

Runtime paths below start under `Assets/_Project/Scripts/Runtime`. `MMORealmServer` instantiates the Highlands scene object with `MMOCharacterPersistenceAgent`, combat, equipment, weapon skills, regeneration, XP, quest log, wallet, inventory and buffs attached. The dedicated actor applies the character, including class growth, equipped bonuses, learned abilities, skills, XP and saved current resources. Cached client representations do not decide hits or rewards.

### Swings, spells and armor

- `MMOEnemyController` chooses targets, moves, casts and starts `MMOAutoAttackController`. A ready player can swing immediately. Recovery survives retargeting. Hostiles schedule their swing and retry out of range. Casts, movement and animation lead can change measured intervals. `MMOAbilitySystem` resolves auto attacks and physical weapon effects via `MMOCombatResolver`, other effects via their amount source, area or periodic handling.
- Previously an unequipped creature received a 1–2 unarmed roll every two seconds plus AP, then a 12–22% bonus intended to compensate for armor. This erased authored differences. A level 8 boar with 80 AP averaged (0.75 + 80/14) × 1.22 = 7.89 raw DPS. Its actual profile now supplies 9–15 every 2.1 s, or 5.71. Level 2 wolves and boars have 80/90 HP and 3.5–6.5 every 2.1 s. The level 5 ogre has 200 HP and 8–13 every 2.8 s. Profile damage is final before crit and defense. Haste changes cadence once. Player unarmed fallback stays 1–2 / 2 plus AP.
- Armed Cinderhooks use equipped items. Outrunner 235 HP, 76 AP, 3–6 / 2.1 gives 7.57 raw DPS. Mystic 265 HP, 88 AP, 5–8 / 2.9 gives 8.53. Roadman 320 HP, 104 AP, 6–9 / 3.3 gives 9.70. The Mystic has no offensive spell in its current loadout. In contrast a level 5 Trog has 4–7 / 2.5 plus a 2.2 s, 10-mana bolt of 16 + .6 × 16 ≈ 26 on six seconds. A level 10 Invader has 13–21 / 2.5 and Thunderclap for 8 + .25 × 104 = 34 every 15 s. Account for casting time, resources, debuffs and number of targets.
- Defense and trained cap are 5L. Hostiles use that cap. Player skill damage factor is skill / own cap clamped to 0.5–1. A new unfamiliar weapon starts at 1. Successful use can train it, with chance falling from nearly 100% toward 5% as squared proficiency rises. For deficit d = max(0, defense − skill), miss is 5 + .1d percent through 10 then 6 + .4(d−10), capped at 60. Roll dodge separately. Weapon crit doubles the hit. `MMOCombatant.ApplyHit` applies stance and [armor](Armor.md), carries rounding fractions, then checks shield block. Chance is 5% + .1 percentage points per shield skill over attacker skill plus bonuses, bounded 0–75%. Subtract shield block plus floor(Str/20). Empower adds elemental damage separately. Absorbs follow. Gouge can no longer apply a bleed on an avoided or fully absorbed hit.
- Wand shots use the fired item's range and school, check skill miss, can spell crit and ignore melee dodge and armor. Direct non-weapon physical abilities such as Bash use armor without the weapon miss/dodge rolls. Direct magic can crit. Periodic effects bypass armor. There is no full Classic parry, glancing, resistance, spell miss or global cooldown table. Higher-level enemies are particularly worth testing against casters.
- The character panel's melee range uses AP, current skill, stance and active Empower before target defense. Item inspection still shows listed weapon values. Ability previews share the swing range and stance logic. The equipment planner compares items and attributes. It cannot predict latency, rotations or realized DPS.

### Class changes and limits

|Kit|Actual rules and rationale|
|---|---|
|Warrior|Bash ranks use 8 + .25AP + 3W and 7 + .25AP + 6W with W listed DPS. Both now share 8 s, avoiding rank two's prior 10 s penalty and alternating-rank exploits. Gouge hits for 2 + .56 swing, then 14 + .2AP + 4W over 9 s at three-second intervals, up to three stacks with crit resets. Charge gives 5 + .175AP on 15 s. Thunderclap gives 8 + .125AP on 6 s with a .75 attack-speed multiplier. Berzerkitis and Press the Attack give burst haste. Protective Stance trades half of outgoing damage for triple shield armor, block value and threat. Free instant attacks favor an expert opener. Watch that gap before adding more.|
|Mage|Both starting profiles and creation templates move from 35 to 80 mana. Four rank-one Fireballs can kill the initial 80–90 HP opponents without a lucky crit. Fireball deals 24 + .85 spell damage for 20 over 2.5 s or 46 + 1 for 40 over 2.7 s at 8. Fire Blast is 18 + .45 for 12 every 8 s, Frostbolt 15 + .5 for 15 with slow, Arcane Missile 42 + .85 total over 5 s for 28. Frost Wave now costs 24 for 34 + .42 and a root on 20 s. Flamestrike costs 24 for 18 + .35 plus 24 + .45 over 8 s on 12 s. Compare control, Mage Armor regeneration, Molten Armor retaliation and Petrify isolation. Wands retain their values.|
|Shaman|Lightning Bolt gives 22 + .75 for 14 in 2 s. Frost Shock gives 20 + .5 for 16 every 6 s. Earthquake costs 22 on 10 s for 24 + .45. Water Shield absorbs 20% into mana. Empower costs ceil(20% max mana) for 300 s and adds round(.1 × max mana × base seconds / 6) per hit. Healing Beam gives 30 + .8 healing for 18 in 2 s and 58 + .8 for 36 in 2.2 s at 8, formerly 50 mana. Base efficiencies are 1.67 and 1.61 HP/mana. Cleansing Rain costs 42 instead of 60 for the same rank-two total over five ticks in 15 s. Its freedom to attack during healing costs 6 extra. Check lost ticks and overheal.|

Ordinary health recovery used to wait another 10 s after combat ended. Combat can end immediately after the last foe dies or after a five-second disengage delay. Recovery starts on the next eligible one-second tick at .35 × Spirit HP/s. Player mana ticks from five seconds after the last actual cost, even in combat, at .18 × Spirit + .03 × Intellect each second, ×1.5 with Mage Armor. Retain fractions. Mana-per-five is separate. Natural ticks pause during Petrify for both participants. Hostile casters have finite combat pools. An old serialized delay field is inert. At 8 the naked Orc Warrior recovers 5.25 HP/s. A Mage with armor recovers 9.09 mana/s, so 240 mana costs about 26.4 eligible seconds, plus any remaining lockout. Drink or finish with a wand when safe.

## XP, economy and routes

Same-level normal rewards at 5/7/8/9/10 fell from 90/125/145/160/175 to 70/80/85/90/95. A player-level baseline preserves the authored premium without multiplying by enemy level again. The Ash General gives 100 at 7, a 25% premium. The dummy gives zero. `MMOExperienceComponent` retains the 4,084,700 curve. Green hand-ins previously lost 20% immediately and gray paid 10%. The new grace period protects bundled turn-ins.

The 19 Oathfire quests changed from 9,610 to 10,210, with 600 more on Plans Behind the Tusks for visiting five distinct camps. Reaching 7 takes 11,200. Redwater has 125 introductory XP, 18 main quests raised from 9,700 to 11,600 and six optional worth 4,500. Trip-end increases A–G are 275, 200, 250, 300, 250, 300 and 325. The longer journeys pay even if a player avoids a guard. There is no change to already-earned XP.

Run `python Tools/HighlandsRoutes.py` with Python 3.9+ and PyYAML. It reads quest, progression and drop assets. Seed 154, 1,000 samples per party size. Share kills, independently roll eligible loot until the last member finishes, keep early meat, complete all Oathfire quests, and assume no extra travel kills or trade. Pelts need five at 45%, charms three at 20% after the first six kills, cores three at 85%, boar tusks three at 40%. The route assumes available spawns. The tool approximates reward rounding. Unity tests check actual runtime totals.

|Party|Oathfire kills P10 / median / P90|Personal XP P10 / median / P90|Below 7|
|---|---|---|---|
|1|43 / 53 / 65|12,636 / 13,111 / 13,739|0%|
|2|51 / 61 / 74|11,796 / 12,122 / 12,522|0%|
|5|62 / 72 / 84|11,226 / 11,377 / 11,586|6.4%|

Good collection luck can leave a group short. Test the actual road to town before adding required kills. At a fresh 7, 16,400 XP are needed for 10. A previous 47-kill estimate using the former rewards gave ~16,638. Changing the kills alone would give ~13,827. These are projections including the intro, with side letters from the [trip guide](Redwater-implementation.md).

|Redwater itinerary|Kills|Solo|Duo each|Five each|
|---|---:|---:|---:|---:|
|Low contact|30|14,272|13,125|12,434|
|Main plus incidental|47|15,727|13,932|12,842|
|Add C|51|16,849|14,916|13,738|
|Add B, C and E|56|18,847|16,751|15,455|
|All|58|21,119|18,932|17,599|

Typical solo cumulative returns are 2,415 / 4,520 / 6,876 / 9,589 / 11,492 / 13,519 / 15,727. Combat contributes 4,002 (~25%). The 673 gap is smaller than the modeled Oathfire surplus. Earlier leveling can reduce later kill XP.

Carrying each sampled Oathfire result through Redwater, all 1,000 typical solo runs reached 10, with a median surplus of 1,193. Only 299 low-contact solo runs did, with a median deficit of 221. Duos on main alone finished a median 1,545 short. Adding B, C and E put all 1,000 over with 1,273 median surplus. Full groups on those same sides fell a median 768 short. Completing all six gave all 1,000 groups level 10 with 1,376 median surplus. For the 64 groups short of the initial gate, the model first fights level-five enemies until eligible. These frequencies reflect loot randomness on fixed paths. They do not predict what percentage of real players will finish. A pair should consider B, C and E, a full party all sides. Compare shared objectives and personal drops separately. The level-eight boar has 13 m acquisition, 34 m leash, 1.65 walk, 8.7 chase and a 300 s respawn setting. Geometry, aggro overlap, corpse lifetime, patrols and returning through camps change these budgets.

**Copper check.** Quest money is 1,435 + 25 + 1,940 = 3,400 before sides (+900), loot and sales. Training all core offers through 8 costs 150 + 125 + 200 + 500 = 975. At 9 Warrior and Shaman add 275. Mage adds 125, then 300 and 350 at 10 and 11. After training through 9, a Warrior with a 140c Barracks Maul and ten 16c supplies retains 1,850c before armor. A Mage with a 10c wand and twenty drinks retains 1,970c. A Shaman buying a 200c hammer, 190c shield and ten supplies retains 1,600c. Full early vendor armor costs roughly 400–500c. Check when purchases are affordable at actual unlocks. Late opening-zone cash looks generous. Hold new sinks until real sales, bags, bank, training, crafting and reagent use have been measured. Cooking, alchemy, gathering, enchanting, tailoring and leatherworking compete with vendoring and quest time. No future mount, repair or profession XP is included.

## Combat projections, not session measurements

The in-engine seeded test uses 2,500 actual boar attacks and checks mean damage with misses, dodge and crit. The separate sensitivity exercise below used 3,000 approximate event sequences per setup (seed 62). It uses level 10 Orcs, 300/154/59 body armor for Warrior/Shaman/Mage, a 90 armor shield with Patrol Hammer, weapon Stamina, otherwise no secondary gear, and a 315 HP Ash Canyon enemy with 76 armor and 13–21 every 2.4 s. Ready melee starts immediately. Ranged openings delay the first enemy swing by five extra seconds. Use fixed contact after that. Time ends on death or kill. Avoidance, damage ranges, crits and approximate mitigation vary. No projectile flight, pushback, player hesitation, exact tick rounding, consumables, racial cooldowns, latency or pathfinding. This deliberately isolates sensitivity to gear and rotation.

|Approach|Mean seconds|Mean HP spent|Gross mana|Interpretation|
|---|---:|---:|---:|---|
|Warrior, Cleaver, Bash only plus whites|21.6|27%|0|Older reward remains usable|
|Same with Barracks / Patrol and shield|19.5 / 19.2|25 / 22%|0|Vendor fallback matters even with poor loot|
|Warrior, full opener with Cleaver / Barracks|11.3 / 10.4|11 / 10%|0|3.5 s weapons benefit from front-loaded instants|
|Same with Garrison at skill 1 / 50|15.3 / 10.0|15 / 10%|0|A fresh skill can hide an upgrade|
|Same with Bellfoundry|8.7|7%|0|Exceptional drop with an ideal opener|
|Shaman, Barracks, empowered melee|25.8|41%|0 additional|Unempowered estimate ~47 s, making training important|
|Shaman, Barracks / Patrol hybrid|23.1 / 22.0|28 / 24%|77 / 75|Open with Bolt, shock from second three then every six and swing|
|Shaman, Patrol, Bolt only|28.6|34%|199|~14 casts, weaker long-run efficiency|
|Mage, rank-two Fireball|18.0|42%|267|~6.7 casts, vulnerable without control|
|Mage, six casts then Hearthtwig / Cinderpeak|25.0 / 20.0|70 / 50%|239|Cheap finish can cost a meal|

Warrior full opener means Charge once, Bash II, Gouge, Thunderclap and auto, reuse on cooldown with a sustained slow, no extra crit resets. Expect fewer opportunities on back-to-back fights. A Shaman maintains Water Shield and pre-casts Empower (60 upfront) outside the timed segment. Gross costs exclude returned mana. For group healing, two rank-two Beams cost 72 for up to 116 HP in 4.4 s, two Rains 84 for the same total only if both fully tick. The quick heal can save a second player before the next hit. The HoT permits damage during recovery.

Early wand switching is dangerous. Stopping after four rank-two casts against this enemy without control caused failure in roughly 97% of Hearthtwig and 11% of Cinderpeak trials. These are stress cases, not estimates of ordinary player mortality. Try Frostbolt from range, Wave to disengage, Fire Blast for a lethal finish or a shorter wand window. Avoid blanket wand buffs based on a stationary trade. For melee, compare a Warrior at 11 with 95 AP. Cleaver's 2.29 listed DPS becomes 9.07 raw, Barracks 9.64, Bellfoundry 11.07. Bellfoundry also adds 12 to Bash II and 8 per bleed versus Cleaver. At 2% per eligible kill only 33% of players see it in 20 attempts. At 1.5% for other drops that is 26%. See [gear and sources](Oathfire-weapons.md).

**Timing experiment.** Seven trips with 47 engagements averaging 18 s plus 8 s approach and loot each, 12 ten-second supply stops, 6 minutes travel per trip and 2 minutes town time each would take about 78 minutes, ~12,050 XP/hour. Five more minutes of gathering per trip drops that below 8,400. One 250-point drink costs 16c and 10 s. Compare that with passive recovery while walking. These are assumptions to replace with measured trips. The most important risks are the burst gap for experienced Warriors, the first Shaman enhancement, uncontrolled Mage contact and waiting on personal loot in a full party.

## Compatibility and verification

`MMORealmActor` retires only `lucky_copper_coin` before restoring bags, bank and item bindings. Other items, equipment, existing skill progress, XP, money and hotkeys remain. The retired attachment is void in regular mail. Return a COD parcel containing it to avoid paying for missing goods. No schema or live database change. Existing characters keep current mana subject to the new cap. New Mages start full. Removed the coin and zero-price test gear rows from the relevant merchants and installers. Keep legitimate item definitions for existing owners. Because commands use stock indices, Highlands needs matching protocol 46 builds and legacy Valley uses 5. Do not connect a changed client to a protocol 45 realm.

`MMOEnemyController` requests eligible party credit through `MMOPartyExperienceRewardService` on the host. The service computes personal XP for eligible living members within the configured range (normally 80 m), updates the owning actor and publishes the targeted event. Quest credit follows its own objective rules. Personal rolls, shared world depletion, merchant validation and persistence remain on their existing session paths. See [remote acceptance](../Server/README.md) and [parity rules](../MULTIPLAYER_REMOTE_PARITY.md).

|Local check|Result|
|---|---|
|Unity EditMode, full editor assembly|552/566 passed including progression, both races through 60, level gaps, reward assets, seeded swings, recovery, mail and Redwater routes. Eight tests opening the legacy Valley reported two instances of the deleted Horncrest Lodge GUID dc3c3f38bb3d05d4da6d6fffcf721b2d. Other failures cover the Flamestrike ring radius, replicated Orjin walk speed, three trade fixtures using uncatalogued test IDs and the party HP text refresh. Keep those failures visible.|
|Build and scene|Strict Linux server and Windows client succeeded. Protocol 46, 1,484 compiled methods in 45 selected classes, creation templates and preparation summaries agreed. 312 items, 33 abilities, 44 quests. Active Highlands reopened clean with 22 roots. Source checks passed.|
|Backend and external inventory|20 backend tests and 10 planner tests passed locally. Refreshed game catalog and items, checked 212 equipment entries and 726 non-dummy placements across 16 families, allowing the named reward.|
|Connected gameplay|Pending. Local checks cannot demonstrate latency, authentication, successful trade, authoritative reconnect, travel or geographic parity.|

## Roadmap and playtest stops

1. **Essential, implemented, medium engineering risk.** Fixed attack source and skill, recovery clocks, coin removal and host reward semantics. Repeat `MMOCombatBalanceTests`, `MMOLuckyCopperCoinTests`, `MMOMailTests` and `MMOWeaponProgressionTests` in EditMode. Run `Tools/VerifyUnityGitSource.ps1` before and after serialized edits. Prepare content and compare strict builds. Check older saves in an isolated backed-up test realm before rollout.
2. **High value, implemented, medium tuning risk.** Quest budgets, class opening resources, costs, cooldowns and sheet. Replay from 1 through Oathfire, pause at 3/5/7 and after each Redwater trip. Start with no drops, repeat with purchased gear, then mixed crafted and found gear. Compare novice and optimized play and both races. Re-run the route tool whenever objectives change. For the external Creature Inventory project run `node desktop/game-catalog.cjs`, `npm test` and `node desktop/items.cjs` against the current Unity export.
3. **Content-dependent, medium.** Add the next ranks, supply tier, weapon alternatives and routes toward 14 alongside actual encounters. Prioritize Shaman single-target efficiency and Mage exposure if controlled trips miss the class bands. Validate skill catch-up and consider paid training only if the switching cost persists over multiple trips. Check rank affordability before changing income.
4. **Optional design decisions, high cost.** Rage would constrain free Warrior burst, talents would diversify growth, and a global cooldown or full combat table would alter every rotation. Rest, discovery, durability, paid travel and mounts would shift the journey and economy. Prototype each separately with save, UI, replication and balance tests before changing baseline assumptions.

Record level, XP, copper, gear, skills, rank, party size, target level/family, pull count, attacks, casts, elapsed contact, pre/post HP and mana, seconds looting, recovering, gathering, traveling, dead or waiting, trainer purchases and consumables. Compare medians and slowest decile over 30 pulls per style and repeated circuits. Measure per-player XP/hour and net copper, including failed pulls. Aim for duo route efficiency within 0.9–1.3× solo and full groups within 0.8–1.3× with sides. Inspect spawn overlap before changing kill rewards.

On a separately authorized matching realm use independent accounts, including geographically remote clients. Test simultaneous hits, target death during cast, block, control, stance, fading buffs, interrupted spending, duplicate claims, late snapshots, party join/leave, dead or distant recipients, mixed levels, inventory-full turn-in, mail return, disconnect during trade and a save/reconnect across a level. Check both clients against the authoritative character state, including a legacy inventory and a zero-mana login. Never replace the transport or use a local proxy as proof.
