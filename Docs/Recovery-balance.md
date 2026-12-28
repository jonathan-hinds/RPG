# Early health, combat and recovery · protocol 49

## What was wrong with the level 3 example?

A five-point hit is plausible. A Bristleback has 76 HP and rolls 5–8 every 2.4 seconds before mitigation. The blue cave creatures were likely [Vile Familiars](https://classicdb.ch/?npc=3101). Their database range is 70–86 HP and 5–7 damage at levels 3–4. [Scorpid Workers](https://classicdb.ch/?npc=3124) have 72 HP and 5–6 damage. Farther into Durotar, [Clattering Scorpids](https://classicdb.ch/?npc=3125), [Razormane Scouts](https://classicdb.ch/?npc=3112) and [Razormane Battleguards](https://classicdb.ch/?npc=3114) rise to 102–123, 136–156 and 185–213 HP respectively. Their listed damage ranges rise to 11–14, 14–18 and 20–24. These community estimates establish scale. Armor, attack timing, spells and nearby enemies all change the actual encounter.

Protocol 48 left a level 4 Warrior at 190 HP before gear. With a quick kill and enough time to loot and walk, health lost in one fight could come back almost entirely before the next. A useful comparison is how many swings land before the kill and what fraction of the health bar remains several fights later.

## Reference points

I calculated unbuffed estimates from the [CMaNGOS Classic base and race tables](https://github.com/cmangos/mangos-classic/blob/master/sql/base/mangos.sql) and [health calculation](https://github.com/cmangos/mangos-classic/blob/master/src/game/Entities/StatSystem.cpp). For example, a level 4 Orc Warrior has 47 class HP and 27 Stamina, giving 47 + 20 + 7 × 10 = 137 HP. CMaNGOS is a community reconstruction. These numbers are estimates for comparison, without direct measurements on WoW Forever.

| Class | Reference race | Reference HP at 1 / 3 / 4 / 10 | Highlands 48 | Highlands 49 |
|---|---|---|---|---|
| Warrior | Orc | 80 / 118 / 137 / 251 | 100 / 160 / 190 / 370 | 100 / 120 / 140 / 250 |
| Shaman | Orc | 77 / 111 / 128 / 230 | 95 / 135 / 155 / 275 | 95 / 115 / 135 / 235 |
| Mage | Troll | 61 / 82 / 97 / 187 | 80 / 100 / 110 / 170 | 80 / 100 / 110 / 190 |

Both local races retain their starting health. Level 1 is deliberately more forgiving. Only Stamina growth changes on levels 2–20. Each additional Stamina still gives 10 HP. Existing characters use the same progression on reconstruction. Default gains resume at 21 and the cumulative differences persist. Levels beyond the current zone still need their own encounter tests. See the [class curves](Progression.md).

## Warrior actions and equipment

Classic [Charge](https://classicdb.ch/?spell=100) supplies Rage and a brief stun. [Heroic Strike](https://legacyofwarcraft.com/db/classic/spell/78.html) spends Rage on the next swing. [Thunder Clap](https://classicdb.ch/?spell=6343) costs 20 Rage and increases time between attacks by 10%. The [Classic leveling guide](https://www.icy-veins.com/wow-classic/arms-warrior-leveling-guide-1-60) discusses how weapon upgrades and Rage management shape the rotation. Our Warrior still uses free cooldowns alongside normal swings. Protocol 49 limits how much extra damage those actions add.

| Action | Previous | Current |
|---|---|---|
| Charge | 5 + 17.5% AP | 1 + 5% AP |
| Bash I | 3 + 10% AP + 3 × weapon DPS | 4.25 + 10% AP + 2 × weapon DPS |
| Bash II | 5 + 10% AP + 4 × weapon DPS | 5 + 10% AP + 3 × weapon DPS |
| Thunderclap | 8 + 12.5% AP, enemy speed × 0.75 | 5 + 7.5% AP, enemy speed × 0.90 |
| Gouge bleed | 14 + 20% AP + 4 × weapon DPS | 10 + 12% AP + 2 × weapon DPS |

Values precede rounding, defenses and attack outcomes. Gouge keeps its opening strike. The local slow increases the interval by about 11%. The level 1 starter Bash still rounds to 11. With 45 AP at level 3, Charge drops from about 13 to 3 raw damage.

Cleaver’s Stone Maul rolls 6–10 over 3.5 seconds. That gives 2.29 listed DPS and, with 45 AP, an average 19.25 raw damage per trained swing. For scale, the [level 4 Double-bladed Axe](https://classicdb.ch/?item=2499) rolls 12–19 over 3.2 seconds. The upgrade remains valuable. There are no changes to weapons, armor, creatures, loot, quests or XP in this pass.

## Recovery

Health arrives in two-second pulses while eligible outside combat. A Warrior with 10 Spirit still recovers 3.5 HP/s, or 7 per pulse. [Class differences in regeneration](https://github.com/cmangos/mangos-classic/blob/master/src/game/Entities/Unit.cpp) and [player reports on WoW Forever](https://eu.forums.blizzard.com/en/wow/t/health-regeneration-scales-with-spirit-using-classlevel-ratios-wrath-style-tables-intended/635182) informed the cadence and class distinction. Exact rules vary between versions. The local rates are design choices. Shaman and Mage gain two and three Spirit per level, respectively. They now receive smaller health returns above eight Spirit so automatic Spirit gains for mana do less to erase combat damage. Mana recovery stays unchanged.

## Encounter measurements

The [combat roster](Highlands-regional-combat.csv) covers 52 profiles and 726 regional placements. [Incoming damage estimates](Highlands-regional-pressure.csv) use 15 seconds of equal-level contact, basic gear, bucklers on Warrior and Shaman, no player actions and no healing. They include modeled spells, NPC abilities and mitigation. Weighting by spawn count, the expected percentage of maximum HP lost moves from 28.2 to 39.4 for Warrior, 36.6 to 43.2 for Shaman and 56.7 to 54.4 for Mage. This comparison isolates durability. Actual fights end at different times. Run `python Tools/HighlandsPressure.py` with PyYAML to repeat.

The [six-fight results](Highlands-pull-recovery.csv) use [MMOPullRecoveryTests](../Assets/_Project/Scripts/Editor/Tests/MMOPullRecoveryTests.cs) with 128 seeded attempts per row, per version. Each starts at full health with trained weapon skill. The test carries health and cooldowns across six single enemies, allows four eligible recovery seconds between fights and stops on death. It uses game assets and combat resolution with scripted actions, a full swing interval to first incoming contact and no consumables. Actual chase, extra enemies, procs, latency, combat exit and travel time can change the outcome. These cases model melee opponents. They do not test a live quest route or network behavior.

| Warrior and target | First kill seconds 48 → 49 | First HP spent 48 → 49 | Completed all six out of 128, 48 → 49 |
|---|---:|---:|---:|
| 3, Bristleback, starter | 11.1 → 12.8 | 22.0 → 25.3 | 128 → 118 |
| 3, Bristleback, maul | 9.2 → 10.9 | 17.4 → 21.8 | 128 → 127 |
| 3, Bristleback, maul and opener buffs | 6.5 → 8.1 | 13.6 → 17.2 | 128 → 128 |
| 3, Briar Wolf, maul | 8.9 → 10.1 | 21.0 → 24.1 | 128 → 120 |
| 3, Thistle Boar, maul | 10.0 → 11.3 | 24.3 → 26.9 | 128 → 97 |
| 4, Orjin, maul | 10.8 → 13.3 | 36.1 → 44.7 | 103 → 7 |
| 5, Orjin, saber, shield and vest | 9.5 → 11.6 | 29.1 → 39.6 | 128 → 87 |
| 5, Orchard Ogre, maul | 14.2 → 16.8 | 62.9 → 79.3 | 10 → 0 |
| 8, Ironhide Boar, sledge and hauberk | 8.6 → 10.3 | 44.8 → 56.1 | 128 → 87 |
| 10, Furnace Stalker, maul and hauberk | 10.0 → 11.4 | 59.8 → 76.8 | 128 → 28 |

Each row won all 128 first fights. At level 3 with the maul, average health after the Bristleback series fell from 114.8/160 to 58.1/120. Adding Tollgate Gauntlets and a Boarhide Cape raised that to 96.6/150. The CSV columns `first` and `cost` describe the first fight. `win` and `clears` count successful first fights and full series. `kills`, `hpLeft`, `recovered` and `hits` are averages over all attempts, including deaths.

Two older single-fight checks assumed a high win rate with the starting kit even against a level 5 Orjin at level 3 and a Furnace Stalker at level 10. The revised tests keep both undergeared cases with explicit lower and upper bounds. The high win targets apply with accessible upgrades. Against the Orjin, a level 3 Warrior went from 189 wins in 256 attempts in starter gear to 234 with the maul. At level 10, the starter kit won 143 times against the Stalker, a Garrison Greatsword won 251 times and a Patrol Hammer and Roadwarden’s Guard won 256 times. These isolated encounter tests use a separate rotation and begin each fight at full health.

In play, four two-second pulses at 3.5 HP/s give back 28 HP, enough to replace the average 22 HP spent on the first Bristleback. Fast pulls use up the reserve. Longer walks can still make eating unnecessary. Check level 4 Orjins and level 5 Ogres in particular for excessive downtime. Compare a worn weapon and a trained reward weapon, and record HP, enemy swings, travel seconds and extra rest separately.
