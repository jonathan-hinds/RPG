# Highlands combat review, protocol 47

## What changed the outcome

The earlier build got the weapon source, XP and regeneration rules closer, but the original checks never established the encounter result. A trained level 1 Orc Warrior started with 125 HP and 45 AP. Blood Fury added a flat 20 AP before multipliers. Bash could add 24 raw damage immediately and every eight seconds regardless of defense. Enemies had no parry or glancing table and many had little armor. A large life bar bought time for more guaranteed attacks. The earlier [audit](Progression-validation.md) describes that version.

The clearest counterexample was the level 5 Orjin. In the old build a level 1 Orc using starter equipment, ordinary swings and Bash won 256/256 with 51.4 HP left. Raising HP would have missed the problems with the player, attack resolution and enemy damage. The new profile has **less** HP. The changes apply across the zone.

## Evidence and limitations

I used the original [Blizzard manual](https://us.media.blizzard.com/manuals/wow/wow-classic-manual-enUS.pdf#page=55), [Blizzard's hit explanation](https://us.forums.blizzard.com/en/wow/t/question-about-hit-percentage-caps/243268), [Classic combat experiments and archived developer replies](https://github.com/magey/classic-warrior/wiki/Attack-table) and the level, gear and route references in [the research notes](Progression-research.md). The player report from WoW Forever is qualitative. These tests use RPG Clone's resolver. No measured WoW client timing or private-server combat log is assumed.

These Durotar listings are comparison points. The values are database estimates. Damage is a range per listed attack, with no assumption of a universal two-second timer.

| Reference | Level | HP | Physical hit | Armor |
|---|---|---|---|---|
|[Scorpid Worker](https://classicdb.ch/?npc=3124)|3|72|5–6|41|
|[Vile Familiar](https://classicdb.ch/?npc=3101)|3–4|70–86|5–7|20|
|[Clattering Scorpid](https://classicdb.ch/?npc=3125)|5–6|102–123|11–14|147|
|[Dire Mottled Boar](https://classicdb.ch/?npc=3099)|6–7|119–137|11–14|239|
|[Razormane Quilboar](https://classicdb.ch/?npc=3111)|6–7|120–137|11–14|207|
|[Razormane Scout](https://classicdb.ch/?npc=3112)|7–8|136–156|14–18|275|
|[Durotar Tiger](https://classicdb.ch/?npc=3121)|7–8|137–154|9–11|278|
|[Elder Mottled Boar](https://classicdb.ch/?npc=3100)|8–9|155–175|17–21|406|
|[Razormane Battleguard](https://classicdb.ch/?npc=3114)|9–10|185–213|20–24|455|
|[Corrupted Scorpid](https://classicdb.ch/?npc=3226)|10–11|199–222|22–27|525|

Similar HP can support quite different families. Armor, swing cadence, special attacks, the ability to pick a single target and how the player finishes the fight matter. Our designs keep the local world scale, AI and art. No direct creature imports or player-dependent stat scaling.

## Every creature in the zone

[Build ledger](Highlands-creature-builds.csv) covers all 42 authored definitions including the two unplaced low-level Spiralhorn variants. Forty distinct combat profiles were revised. The two basic Bristleback dispositions share a profile. The practice profile is unchanged. Unity checked 732 unique spawn IDs across 40 in-use definitions. Six are practice targets, the other 726 are listed individually in the [placement review](Highlands-pull-spacing.csv).

The ledger records previous and current resources, effective armor, mitigation against an equal-level attacker, AP, hit endpoints and cadence. It also lists raw attributes, ability references, dispositions, roam and pursuit parameters, respawn and corpse settings, XP, loot tables and eligible base rolls. Quest checks and additional shared drops still run at loot time. Natural hit damage is already final before avoidance and mitigation. Armed damage includes the actual weapon plus AP × seconds / 14. White DPS excludes specials and cast downtime.

| Family | Placed | Decision |
|---|---:|---|
|Wolf|147|Lowest armor and HP among late wildlife. Quick steady bites, short opening fights.|
|Boar|163|More armor than wolves. The first two teach different damage and recovery costs.|
|Bristleback|35|Same level 3 body across 31 aggressive and four docile targets. No unused mana.|
|Bristleback Invader|46|Keep the close-range Thunderclap and its ten-second slow. Reserve damage budget by reducing basic swings relative to heavier hitters.|
|Orjin|112|Middle-weight predators. Level 5 moved from 165 HP, 47 armor and 6.5–11 to 109 HP, 138 armor and 10–14 every 2.3 seconds.|
|Sunscale Orjin|117|Armored attackers with a smaller health pool than green relatives.|
|Spiralhorn|14|Docile. Moderate armor and slower attrition.|
|Rustmane Spiralhorn|10|Docile, sturdier than standard Spiralhorns.|
|Embercrest|20|Higher hit range with less armor than Sunscales.|
|Ogre|15|Heavy, slower 14–21 hits every 2.8 seconds. Higher HP, less armor than boars.|
|Trog Caster|11|94 HP and 54 armor. Lightning costs 10 of 120 mana, hits for about 26 before crits, reaches 24 units.|
|Ash Canyon|17|Lower health with sustained pressure. No unused caster pool.|
|Ash General|1|Level 7 named premium, 188 HP, 222 armor, 15–22 per 2.5 seconds and 100 XP.|
|Cinderhook Outrunner|8|Retain the durable 235 HP and fast saber, 190 armor.|
|Cinderhook Mystic|6|Previously a staff-only fighter with no mana. 265 HP, 125 armor and 60 mana. Up to six uses of the existing lightning spell at about 29 damage each, weaker melee between casts.|
|Cinderhook Roadman|4|320 HP, 310 armor and slow two-handed swings. Deliberately tougher than roaming level 10 wildlife.|

For each home point, count other aggressive creatures whose detection radius contains it. The source catalog rounds X/Z. There are 7 exposed points for an equal-level player, 15 at two levels below the focal creature and 4 at two above. All seven equal-level overlaps are in Cinderhook camps. With the neighboring creature allowed to roam to the nearest edge of its radius, 54 points could be exposed. Allow both creatures to roam toward each other and that upper bound reaches 150. The last two placement columns count these potential neighbors at equal level. Terrain, collision, height, actual movement and approach direction can change contact. These are geometric bounds, not actual double-pull frequencies. No scene transforms changed. The realm configures the identity from the profile at spawn. Old serialized preview fields may still show the earlier HP. Redwater validation reads the referenced profile while checking the scene identity link and level.

### Comparing incoming damage

The [15-second pressure table](Highlands-pressure.csv) covers every non-practice definition. Run `python Tools/HighlandsPressure.py` with Python and PyYAML to print it. It reads the profile ledger snapshot and current class and special assets. Refresh the ledger and starter kit constants before using it for a different revision.

The model gives an equal-level Orc in starting equipment a fixed 15 seconds of exposure, excluding the endpoint. The character makes no attacks or heals. It estimates average damage after armor, avoidance, block and crit. It reserves time for lightning casts, resets the swing after casting, and budgets an initial Invader clap. It ignores movement, animation windup, pushback and the indirect cost of slows. An enemy can keep attacking throughout this comparison even if an active player would normally kill it sooner.

Across the 39 placed combat definitions, this costs 20.5–34.2% of Warrior HP, 24.9–45.6% of Shaman HP and 35.4–75.3% of Mage HP. An ogre costs about 34% of a Warrior's bar and 67% of a Mage's. The Mystic spends two bolts and three staff hits in this window, costing 30% and 66% respectively. The new caster is still tough in a camp. Test line of sight and adjacent pulls there first. These numbers are a design check separate from Unity encounter trials.

## Resolution and player power

- A single player-versus-creature melee roll spends probability on miss, dodge, frontal parry, ordinary attack glancing, crit and normal hit in that order. At capped weapon skill the reference points are 5% miss, 5% dodge and 5% frontal parry at equal level. Three levels up they become 8%, 6.5% and 14%. The [8% miss versus 9% hit cap distinction](https://us.forums.blizzard.com/en/wow/t/question-about-hit-percentage-caps/243268) matters. We have no hit rating. Each higher target level subtracts one crit percentage point. Parry above +3 holds at 14%. Dodge caps at 14% so an untrained weapon can still improve. Avoided attacks share the existing Miss event and can alert an idle enemy without granting loot rights.
- [Glancing hits](https://warcraft.wiki.gg/wiki/Glancing_blow) occur only on ordinary swings against equal or higher creatures. The chance occupies 10 points plus two per missing weapon skill up to 60 points, subject to remaining table space. At +3 with trained skill this gives 40% at 55–75% damage. At +4 it gives 50% at 30–60%. This is why a hit can connect and accomplish very little. Physical specials roll contact and crit without glancing. A failed strike cannot apply its bleed or snare. Charge movement can still complete.
- Incoming [crushing blows](https://warcraft.wiki.gg/wiki/Crushing_blow) here are a Vanilla-inspired approximation. For enemy ordinary attacks conditional on passing avoidance and failing to crit, +3/+4/+5 give 15/25/35% chance of 1.5× damage, capped at 85%. Block remains a separate flat reduction. Spell and melee crits still both double damage locally. Duels do not use the creature attack table.
- Direct hostile spells against creatures use miss chances of 4/5/6/17/28/39% at gaps 0–5, clamped to 1–99%. The [archived spell table](https://www.bluetracker.gg/wow/topic/eu-en/1015913266-chance-to-hit-with-spells-spell-hit-rating/) is later-era evidence used as a design estimate. Channels roll per missile. Periodic effects already applied do not reroll. Wand shots keep their own weapon-skill roll. NPC spells, pure healing and friendly buffs keep their existing resolution.
- Instant player abilities start 1.5 seconds of shared recovery. A cast must wait for that lock, then uses its own cast time. There is no extra lock after completing a cast. Stances, tracking, racials and ordinary attacks including wand shots are exempt. Both Bash ranks share recovery even on a miss. Aggressive detection uses the authored radius plus one unit per creature level above the player, minus one per level below, limited to ±4. This adapts the [aggro radius principle](https://warcraft.wiki.gg/wiki/Aggro_radius) to existing local spacing. Docile units keep their disposition.

### Class and item review

The [class growth table](Progression.md) separates naked stats from gear. For example the [Orc Warrior reference](https://www.warcrafttavern.com/wow-classic/guides/warrior/) has 26 Strength and 24 Stamina. Applying the older [AP convention](https://warcraft.wiki.gg/wiki/Attack_power) of 3 × level + 2 × Strength − 20 gives 35 AP. Local stats start on a different scale. The starting profile already includes starting Stamina in its HP. Compare effective swings and resources before changing primary attributes.

| Class | Old → new starting pools | Reasoning |
|---|---|---|
|Warrior|125 → 100 HP, Orc AP 45 → 35 and Troll 40 → 30|Starter sword plus AP goes from about 9.4 to 8 damage per 2 s on Orc. [Heroic Strike](https://classicdb.ch/?spell=78) spends Rage and replaces a swing. Bash is still an independent free action. Its first rank now adds about 11 at level 1. Both ranks scale with weapon quality. Blood Fury loses the flat 20 AP, retaining its 15% AP and 10% speed. Berzerkitis haste falls from 50% to 25%.|
|Mage|80 HP retained, mana 80 → 100|[First Fireball](https://classicdb.ch/?spell=133) and [the next rank](https://classicdb.ch/?spell=143) suggest quick early decisions. Fireball now deals 20 + .57 spell damage in 2 s for 20, then 42 + .69 in 2.4 s for 40 at 8. Five first-rank casts give room to miss. The cost of repeated casting is visible in the wolf result.|
|Shaman|105 → 95 HP, mana 30 → 45|A starter [Lightning Bolt](https://classicdb.ch/?spell=403) gives an opener before melee and Healing Beam. Local Bolt deals 18 + .46 in 1.6 s for 14. Two casts leave 17 mana, one short of a heal. Spending decisions start immediately. Empower still scales with maximum mana and weapon speed.|

The gains still produce 30/10/20 extra HP per level for Warrior/Mage/Shaman, 5/3 AP for Warrior/Shaman and 45/30 mana for Mage/Shaman. At 10 the naked Orc Warrior has 370 HP and 80 AP. At 60 those become 1,870 and 330. The approach keeps continuous progression through 60. Future high-level ranks and gear remain projections. Compare upgrades at the same skill, then check a newly learned weapon separately.

Classic's [early dagger](https://classicdb.ch/?item=2494) and [uncommon training sword](https://classicdb.ch/?item=8178) illustrate different item budgets. The [revised 33 melee weapons](Oathfire-weapons.md) open the gap between initial equipment, reliable purchases and uncommon rewards. The starter sword stays at 1.5 listed DPS. A level 5 Tusknotch Saber is 3.33, a level 6 Barracks Maul 4.29 and a level 10 Bellfoundry Maul 6.86. Armor, shield block, wands, item IDs, skill caps, prices, XP, drop rates and quest payouts remain as in the previous pass. All six starting kits use 19 cloth armor. With naked armor and buckler, a starting Orc Warrior has 78 armor, Shaman 66 and Mage 38 without a shield.

### How to interpret the tests

[Encounter results](Highlands-encounter-results.csv) contain 26 scenarios at 256 deterministic trials each. The [Unity fixture](../Assets/_Project/Scripts/Editor/Tests/MMOEncounterBalanceTests.cs) constructs actors using actual archetypes, level gains, items, ability assets, weapon skill caps and realm damage resolution. Each trial starts at full health. A ready melee swing or completed opener is time zero. The creature swings after one full interval. The Warrior uses Bash on cooldown, the Mage casts Fireball until empty then uses a staff, the Shaman opens with a bolt, swings and heals under 55% HP, with Empower already active from 8. Contact percentage counts ordinary swings and the selected caster attacks, excluding Bash and heals. Times are until the fight ends, averaged over wins and losses.

| Controlled case | Before | After |
|---|---|---|
|Orc Warrior 1 vs wolf|8.3 s, 111.7/125 HP|12.2 s, 76/100 HP|
|Orc Warrior 1 vs Bristleback|9.1 s, 108.6/125 HP|17.4 s, 62.9/100 HP|
|Orc Warrior 1 vs level 5 Orjin|256 wins, 23.1 s|0 wins, 20.6 s, enemy averaged 61.3/109 HP left|
|Orc Warrior 5 vs ogre|18.9 s, 188.7/245 HP|24.1 s, 95.3/220 HP in starter gear. With upgraded sword, shield and chest, 17.1 s and 152.4/230 HP|
|Orc Warrior 10 vs level 10 Ash Canyon|24.4 s in starter gear|30.6 s in starter gear, 15.2 s with maul and chest, 17.3 s with sword, shield and chest|

Against the wolf a level 1 Orc Mage averaged 4.2 s after the first cast landed and spent 61.6 mana. A Shaman averaged 14.6 s and spent 14.6. With 8 Spirit the Warrior needs about 8.6 s of eligible natural recovery to regain the average 24 HP lost. The Mage's 1.65 mana/s would need about 37 s after the five-second rule for full replacement without drinks. Neither needs to wait for a completely full bar before the next pull. Check the interaction with movement, supplies and wand finishes on a live trip.

The [route model](../Tools/HighlandsRoutes.py) still shows a reason to take side trips. In 1,000 solo samples, Oathfire took a median 53 kills and awarded 13,111 total XP. Including that carry, 299/1,000 reached level 10 on the 30-kill quiet Redwater route and 1,000/1,000 on the 47-kill main route. Five-person parties reached 10 in 0/1,000 on the main route and 1,000/1,000 with all six side letters. This is reward arithmetic assuming completed objectives, without modeled combat deaths or travel time. The 75 copper removed from the Shaman training bill affects spendable funds, not those rewards.

These are contact benchmarks. They exclude travel, simultaneous pulls, player reactions, range advantage, spell pushback, full cooldown rotations, ongoing regeneration and network timing. They cannot certify a live play experience. Follow the [route checks](Progression-validation.md) with matching clients and server. Prioritize actual first-ten-minute recovery, caster packs, undertrained weapons, Trog casts, Invader slows, and the overlapping Cinderhook camps. Record the distinction between damage avoided through positioning, mana spent and a lucky crit. No Rage, talents or new creature spell schools were added.

### Compatibility

Protocol 47 requires a matching server and clients. Characters resolve profiles and equipment by existing IDs. Saved health and mana clamp at the new maxima. Existing Shamans receive the starting spell through their archetype. The old purchase is removed from trainer stock. No refunds, save resets, live migration or spawn reserialization are part of this update.
