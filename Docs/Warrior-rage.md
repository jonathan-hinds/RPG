# Warrior Rage · protocol 50

Warriors start a realm session with an empty red bar. A connected auto-attack earns Rage, as does a hit taken from an opponent. A landed Charge earns 10. Points carry between fights, falling by one per second outside combat. The bar caps at 100, clears on death and survives equipment, stance and level changes. The server tracks fractions, so even a hit worth less than one point contributes to the next cast.

## What to use

| Action | Rage | Reason |
|---|---:|---|
| Auto-attack | Generates | A steady way to start fighting from zero |
| Charge | +10 on hit | Opens enough for Thunderclap at its trained level |
| Bash | −15 | First single-target spender |
| Bash rank 2 | −10 | Training improves efficiency for one-handers and adds 2 base damage over protocol 49 |
| Thunderclap | −10 | One payment for the whole area, even with several targets |
| Gouge | −15 | Each fresh cast costs Rage, including one after a cooldown reset. Bleed ticks are free |
| Protective Stance, Berzerkitis, Press the Attack and racials | 0 | Defensive setup and cooldowns remain accessible at zero |

A valid action spends once when executed, including on a miss. A failed prerequisite, insufficient Rage, invalid target or cooldown rejection spends nothing. Costs appear on tooltips. Action slots dim when unaffordable. Player, target and party frames use the same red Rage bar and switch back to the normal mana display on caster targets.

## Research and design choices

[Blizzard’s Warrior deep dive](https://worldofwarcraft.blizzard.com/en-us/news/24301514/world-of-warcraft-forever-class-deep-dives-priest-and-warrior) describes weapon-speed normalization, a fixed armor assumption for physical hits taken, and absorption-independent credit. Blizzard initially described a 75% crit bonus. The [October 2 update preserved in the blue-post archive](https://theforeverera.com/en/blue) increased this to 100%. [Marrow’s combat-log analysis](https://marrowwow.com/compendium/rage.html) and [community testing](https://us.forums.blizzard.com/en/wow/t/the-state-of-warrior-in-forever-statistics-testing-and-documented-findings/2445834) give weapon coefficients. These are measured approximations. The [Classic reconstruction](https://github.com/cmangos/mangos-classic/blob/master/src/game/Entities/Player.cpp#L2183-L2204) supplies the damage-taken conversion.

* A landed basic melee swing earns base weapon seconds × 3.46 for a one-hander or × 4.50 for a two-hander. A crit doubles this. Haste increases the number of swings. Attack power, item damage, reduced stance damage and glancing damage leave credit per contact unchanged. Unarmed combat uses the one-hand coefficient. The current combat system has a single melee swing timer.
* Incoming Rage = `2.5 × (0.5 × physical + unarmored) / (0.0091107836 × level² + 3.225598133 × level + 4.2652911)`. Inputs include critical damage and outgoing modifiers, before the victim's defenses. Physical direct damage uses the fixed 50% assumption. Spells that bypass armor, elemental bonuses and periodic damage use their unarmored value.
* Incoming credit is independent of the amount the recipient actually loses. Both partial and complete Guardian Spirit absorption preserve it. The barrier created by a direct heal under Dawnfire Potion lasts eight seconds with ten points of capacity. Applying, refreshing and expiring the barrier grant no Rage. Physical blocks also preserve credit. Misses, dodges and parries never reach the credit calculation.
* Costs, Charge's grant, the continuous decay rate, preserving credit on blocks and retaining Rage through Protective Stance are Highlands design choices. The local abilities and progression differ from Blizzard’s game.

The realm validates and debits abilities and resolves the impact. An extra byte in the authenticated server pose stream carries whole points every 50 ms. Ordinary saves, full inventory refreshes and replayed damage events do not award or restore Rage. Protocol 50 requires matching builds.

## Results

[Repeated encounters](Highlands-rage.csv) compare protocol 49 and the final settings. Each row covers 128 seeded starts with up to six single enemies and four eligible seconds between kills. The first fight begins at zero Rage. Health, Rage and cooldowns carry across the series. The first kill, health cost and remaining HP are averages over attempts. A death contributes zero final HP. `firstBash` is the time of the first Bash in seconds, `afterFirst` is the Rage remaining at the end of the first fight, and `paid` counts Rage spent over the series. The last three columns give average cast counts.

| Warrior and opponent | Average first fight, seconds | HP spent in first fight | Six kills out of 128 |
|---|---:|---:|---:|
| Level 2, starter kit, Briar Wolf | 10.1 → 11.6 | 18.9 → 22.0 | 127 → 125 |
| Level 3, maul, Bristleback | 10.9 → 11.0 | 21.8 → 22.5 | 127 → 127 |
| Level 3, maul, Thistle Boar | 11.3 → 11.6 | 26.9 → 28.7 | 97 → 91 |
| Level 4, maul, Orjin | 13.3 → 13.1 | 44.7 → 44.1 | 7 → 8 |
| Level 5, saber, shield and vest, Orjin | 11.6 → 12.3 | 39.6 → 42.1 | 87 → 82 |
| Level 8, sledge and hauberk, Ironhide Boar | 10.3 → 10.9 | 56.1 → 57.4 | 87 → 84 |
| Level 10, maul and hauberk, Furnace Stalker | 11.4 → 11.8 | 76.8 → 79.5 | 28 → 22 |
| Level 10, saber, shield and hauberk, Furnace Stalker | 13.1 → 14.3 | 82.6 → 92.1 | 9 → 6 |

In the first tuning run, a level 3 Warrior with Cleaver’s Stone Maul averaged 46.24 Rage left after the first Bristleback. Raising Bash I from 10 to 15 brought that to 37.79. At level 10, trying a cost of 15 for Bash II and 10 for Thunderclap left a solo sword-and-shield Warrior at 3.53 kills per series against Furnace Stalkers. Lowering the trained Bash to 10 lifted that to 4.02 kills per series. A separate 256-attempt level 8 check against an Ironhide Boar in starter gear improved from 227 wins at 15 Rage to 233 at 10. The original 90% floor remains. Creature stats, gear and class growth were held constant.

### Barrier and tank checks

The [resource tests](../Assets/_Project/Scripts/Editor/Tests/MMOWarriorRageTests.cs) exercise the real Guardian Spirit effect and damage-absorption calculation. At level 10 a raw 24-point physical hit earns about 0.80 Rage, even when the barrier covers the entire hit. The tests cover 0, 6, 10 and 18 damage after mitigation, with and without a fresh barrier, and accumulate 20 contacts to catch rounding loss.

One minute in Protective Stance with the officer’s saber and Gatekeeper’s Aegis used actual swing rolls, standard costs and a fixed incoming schedule. The model prioritizes Thunderclap, Bash II and Gouge. Each attacker lands a 22-point raw physical hit every 2.4 seconds. A fresh 10-point barrier before each wave absorbs 250 over 25 waves.

| Attackers | Rage spent | Rage left | Thunderclap / Bash II / Gouge | With barrier |
|---|---:|---:|---|---|
| 1 | 225 | 5.78 | 9 / 6 / 5 | Same actions and timing |
| 3 | 250 | 17.51 | 9 / 7 / 6 | Same actions and timing |

This isolates resource availability. It does not measure healer mana, threat against real party members or survival in a live dungeon. The [six-fight test](../Assets/_Project/Scripts/Editor/Tests/MMOPullRecoveryTests.cs) uses scripted melee contact and rotation timing. Movement, extra enemies and player choices can change the results. The fresh-start checks in [encounter tests](../Assets/_Project/Scripts/Editor/Tests/MMOEncounterBalanceTests.cs) also cover Shaman and Mage.
