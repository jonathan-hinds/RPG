# Highlands armor and physical damage

The current quest path covers levels 1–10. The item budgets below are for that range. They do not change the level cap, unlocks, starting gear, prices, loot chances or character saves.

## Classic references

At required level 6, three item-level 11 chests give a useful comparison. [Journeyman’s Robe](https://classicdb.ch/?item=6511) has 21 armor, [Burnt Leather Vest](https://classicdb.ch/?item=2961) has 58 and [Warrior’s Tunic](https://classicdb.ch/?item=2965) has 115. At required level 5, [Brown Linen Robe](https://classicdb.ch/?item=6238) has 19 and [Copper Chain Vest](https://classicdb.ch/?item=3471) has 108. A [Militia Buckler](https://classicdb.ch/?item=2249) alone has 161 armor and 3 block.

The Highlands use roughly the same separation between materials. The absolute budgets are lower because a character can equip most early vendor pieces without a level gate, everyone starts with four cloth pieces, and warriors and shamans already receive a buckler. Giving the starting warrior the Classic buckler alone would add 161 armor on top of 60 from stats and cloth, for 31.3% reduction against level 1. The shipped buckler gives 18 armor and 1 block, for 13.9% reduction.

## Item budgets

| Four body slots | Cloth | Leather | Mail |
| --- | ---: | ---: | ---: |
| Threadbare starter | 19 | — | — |
| Early common | 32 | 80 | 153 |
| Level 5 vendor sets | 47 | 127 | 249 |
| Redwater through Paid Twice | 59 | 154 | 300 |

Chest carries the most armor, followed by legs, boots and gloves. The level 5 chests give 15, 40 and 78. The level 9 Caravan Guard reward gives 22, 56 and 108. A level 10 Stormglass Tunic gives 24 and Last Stand Hauberk gives 116. The best available leather chest in this band gives 56. Across all four body slots, the highest available totals by level 10 are 69 cloth, 183 leather and 342 mail. Shields add armor separately. Runa’s Roadwarden’s Guard adds 90 at level 10. Compare the secondary attributes when choosing between drops and quest rewards. See [wild drops](Highlands-Wild-Loot.md) and [quest choices](Redwater-implementation.md).

## Hit resolution

Use the [Classic mitigation curve](https://us.forums.blizzard.com/en/wow/t/the-armor-cap/318067) and [separate armor and block mechanics](https://www.wowhead.com/classic/guide/classic-wow-stats-and-attributes-overview). The character sheet shows the reduction against an equal-level attacker. For each direct physical hit the realm uses the actual attacker's level.

    reduction = min(0.75, armor / (armor + 400 + 85 × attackerLevel))

For example, 250 total armor prevents 30.5% against level 2, 23.3% against level 5 and 16.7% against level 10. Armor includes two points per agility. Agility still grants dodge, each extra stamina adds 10 health, and a shield's block value includes one point per 20 strength. The base chance to block remains 5% at equal skill.

Player melee against creatures can miss, be dodged or be parried from the front. Ordinary swings can glance. Higher-level creatures can land crushing blows. A critical hit doubles damage before armor. The defender carries rounding fractions within combat so that a small upgrade can prevent a point across several hits. Successful blocks subtract their flat value after armor and can fully stop the physical part. Empower Weapon adds elemental damage separately. Spells, wand shots and periodic damage including Gouge's bleed bypass armor. Water Shield acts on the remaining damage. A client receiving resolved damage never applies mitigation again.

Natural hostile swings use the final profile damage range and base speed. Armed enemies use the equipped weapon plus AP. The former 12–22% hostile bonus has been removed. See [current combat rules](Classic-combat.md) and the [future armor budget](Progression.md).

## Historical balance check before protocol 46

The following numbers used the old fallback attack and hostile multiplier. Do not use them to tune current enemies.

These are estimates from 100,000 attempted swings per case with Orc profiles, equal trained skills, no food and no healing. The models include misses, dodge, critical hits, block and secondary attributes. The shaman uses Water Shield from level 3. The first encounter is a level 2 boar against level 1 starters. The others use a level 3 hostile creature, level 5 and 8 boars, and a level 10 Ash Canyon creature. Shields are the starter buckler, Watchman’s Tower Shield at 5 and Reinforced Mill Buckler at 8–10.

| Player level and outfit | Mage damage before → after | Shaman | Warrior |
| --- | ---: | ---: | ---: |
| 1 starter | 5.70 → 6.03 | 5.64 → 5.72 | 4.88 → 5.61 |
| 3 early common | 5.81 → 6.24 | 4.74 → 4.60 | 4.89 → 4.97 |
| 5 vendor | 8.46 → 9.52 | 5.83 → 6.20 | 7.44 → 7.11 |
| 8 Redwater | 11.61 → 14.07 | 9.42 → 9.56 | 11.40 → 10.74 |
| 10 mixed drops and rewards | 15.61 → 18.58 | 12.48 → 13.07 | 14.46 → 14.32 |

The biggest exposure is sustained melee against cloth. A level 8 boar has 260 HP and 70 armor including agility. A 24-damage Fireball now lands for 24 instead of 23. Without critical hits that takes 11 casts instead of 12. At 2.5 seconds per cast, that saves about one incoming swing. The level 8 mage in the table has 160 HP, about 11 average swings at the new values. Range, control and spell choice matter. These estimates do not measure real clear times, pathing, downtime or multi-enemy pulls. Check those in a connected session before extending the curve beyond level 10.
