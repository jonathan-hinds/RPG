# Protective Stance and Guardian abilities

Highlands protocol 51 requires matching builds. Existing Warriors keep their learned stance. The three new spells come from Warrior trainers and appear in Guardian. They are absent from level-one creation templates. This release adds no dungeon, equipment or change to healing threat.

| Ability | Level | Copper | Rage | Cooldown | Use |
|---|---:|---:|---:|---:|---|
| Protective Stance | 9 | 275 | 0 | 5 s | Toggle with a shield. Each switch starts the lock. |
| Challenge | 10 | 300 | 0 | 10 s | Within 15 m, match the highest valid threat on one hostile creature and hold its attention for 3 s. |
| Brace | 12 | 375 | 10 | 12 s | For 5 s gain 40 percentage points of block chance and 50% more block value on top of the stance. |
| Shield Reprisal | 14 | 450 | 5 | 6 s | Within 3 m, spend one recent block for 8 plus current block value in raw physical damage and 25 flat threat on a damaging hit. |

Challenge, Brace and Shield Reprisal share the ordinary instant-action cooldown and require an active stance. The toggle sits outside that cooldown. A block in stance opens or refreshes one five-second opportunity. Casting consumes it even on a miss. Leaving clears Brace and the opportunity. Removing the shield immediately ends the benefits and starts the switch lock. Swapping early retains the PvP damage penalty through the original lock.

## Numbers to check

- With an equal shield skill matchup, block chance rises from 5% to 20%, or 60% during Brace. The shield enchant adds another two points. Only attacks eligible for a block use those chances. Block happens after armor. No passive magic resistance is added.
- Double the shield's own armor. Double the sum of the shield's block value and one per 20 Strength, or triple the sum during Brace. The external Build Planner offers both comparisons in Shield defense.
- Apply 75% outgoing damage against creatures and 50% against player targets at each impact. A 100-point unmitigated PvE hit now deals 75 and creates 150 threat, compared to 50 and 150 before the change. Defiance still multiplies the damage-based portion. Add 15 per creature damaged by Thunderclap or 25 for Shield Reprisal after multiplying. Neither bonus deals damage.
- Challenge adds no damage or kill credit. Damage continues to build threat during the forced interval. At expiry the highest valid score wins and the current target wins a tie. Challenge never forces a player to change targets.

### Level 14 estimates

For 530 armor before the shield, 42 Strength and a 38-point landed ordinary hit from a level 14 creature, the estimates below include block probability and omit integer rounding, avoidance and crits. Compare equal skill without enchants.

| Shield armor / base block | No stance | Protective Stance | During Brace |
|---|---:|---:|---:|
| 66 / 3, Cartside | 27.4 | 24.8 | 17.8 |
| 110 / 6, proposed common | 26.7 | 22.6 | 11.4 |
| 135 / 7, proposed exceptional | 26.3 | 21.7 | 10.1 |

Brace can cap a block at the entire hit. Fast enemies are particularly sensitive. Test heavy swings and magic separately. The existing Rage rules credit a blocked hit even if it deals zero damage. Check a cold pull with Charge into Thunderclap, then a second pull with cooldowns still running.

For a controlled trip benchmark, assume ten same-level normal kills at 115 XP, ten seconds of movement per kill, two minutes of travel and no quests or rests. With 16/10/5 seconds per fight in a one-player session, pair and full party, projected trip times are 380/320/270 seconds. Personal XP is 1,150/630/320 after rounding. At 5 copper per kill per player the gross is 50 each, before supplies and training. These are illustrative inputs. The three new lessons cost 1,125 copper combined. No XP, drops or quest payouts changed. Compare whole trips with an old, typical and exceptional shield, recording food, drinks, healing, recovery, pulls lost, XP and net copper. Treat these as projections until measured on the connected realm.

## Connected checks

1. Have a damage dealer build a lead, then Challenge. Keep attacking through the three seconds. Stop before expiry and check that the creature retargets without another hit. Repeat with a tie, a dead tank, another Challenge and a leash reset.
2. Hit a pack with Thunderclap and compare each creature's target with a Mage opening Flamestrike. Check single misses and an unhit nearby enemy. Compare the healer's mana with and without Brace.
3. Block twice, spend one Reprisal, and verify a second cannot be banked. Test a full block, barrier, server rejection, shield removal, death and a late observer. Compare action-bar tint and cooldowns on geographically separate clients.
4. Duel with and without the stance. Check direct hits, critical hits, bleed ticks, retaliation and an early shield swap. Challenge must fail without starting its cooldown. Confirm that a creature and player hit in the same cast take different multipliers.

[Visual study](SpellVFX.md#guardian-abilities)
