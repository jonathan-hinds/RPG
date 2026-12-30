# Progression and combat standard

Razorcrag Highlands is the first part of a 60-level game. The current route ends around 10. Extend the zone toward 14 when its encounters, rewards and trainers are ready. See [protocol 51 Guardian abilities](Warrior-guard.md), the [protocol 50 Warrior Rage review](Warrior-rage.md), [protocol 49 growth and recovery review](Recovery-balance.md), [protocol 48 regional creatures and loot](Regional-creatures.md), [protocol 47 combat audit](Classic-combat.md), [earlier implementation audit and playtest plan](Progression-validation.md) and [Classic evidence](Progression-research.md). All money here is copper unless specified.

## Use this when adding content

1. Pick a fixed level L, the trip in which the player will meet the content, and the job it should do. Price an upgrade against a guaranteed alternative. Balance normals around trained, ordinary equipment. Test one neglected slot, one unusually good item and a fresh weapon skill separately.
2. Use the runtime rules below for existing systems and the **authoring estimates** for new content. The estimates are starting values for serialized assets. Never scale an enemy at runtime to its opponent. Preserve intentional differences and document departures in the content review.
3. Count kills, quest gates, turn-ins, copper and minutes per circuit before setting rewards. Re-evaluate old trips if a new objective overlaps one. Include the one-player network session, a pair and a full group.
4. Use [population-based kill objectives](Regional-creatures.md#quest-authoring) for every hunt. Keep required visits separate from kill credit.
5. Update the definition, the authoring installer if one exists, both relevant catalogs, the actual scene or placement source and any trainer or vendor. Keep stable IDs. Validate in the shared realm path, regenerate creation templates when starter data changes and refresh the external planner. See [multiplayer rules](../MULTIPLAYER_REMOTE_PARITY.md).

## Rules implemented in the game

For n = L − 1, these are naked Orc baselines. Health and mana start at the profile maxima. Each **additional** Stamina gives 10 HP, Intellect 15 mana. Do not add the starting attributes a second time. The 59 authored XP transitions use the class assets under `Assets/_Project/Configs/Progression`. Read each level's override before falling back to the default gains. The starter fallback is not a fourth class.

| Class | HP at levels 1 / 3 / 4 / 10 / 20 / 60 | Mana | Str / Agi / Sta / Int / Spirit at 1 | Default gains in that order | AP | Armor including Agi |
|---|---|---:|---|---|---|---|
| Warrior |100 / 120 / 140 / 250 / 450 / 1650|0|16/9/15/4/8|2/1/3/0/1|35+5n|41+4n|
| Shaman |95 / 115 / 135 / 235 / 415 / 1215|45+30n|12/8/12/6/8|1/1/2/2/2|33+3n|29+3n|
| Mage |80 / 100 / 110 / 190 / 340 / 740|100+45n|6/7/9/7/8|0/1/1/3/3|9|19+2n|

Stamina gains through level 20 depend on the level reached. Warrior gains 1 at 2, 3 and 8 and otherwise 2. Shaman gains 1 at 2, 3, 5, 8, 12 and 16 and otherwise 2. Mage gains 2 on odd levels from 7 through 19 and otherwise 1. Defaults resume at 21. Out of combat, health recovers in two-second pulses. The first eight Spirit give 0.35 HP/s each. Each extra point gives 0.35 for Warrior, 0.14 for Shaman or 0.07 for Mage.

Compare the Troll assets as well. They have +2 Agility, +1 Spirit, −2 Strength, −1 base armor and −1 direct AP. Orc Blood Fury adds 15% AP and 10% swing speed for 15 s. Troll Regeneration multiplies ordinary healing from regeneration by four for 10 s. Check timing outside combat. Keep class milestones distinct.

Melee uses 2 AP per Strength for Warrior and Shaman plus direct AP. Each 14 AP contributes one DPS. Gear, food, buffs and enchants can affect the final stats. Agility adds two armor and 0.05 percentage points each to dodge and melee crit per point. Base dodge is 3%, crit 5%. Spell crit starts at 5% and adds one percentage point per 59.5 Intellect for Mage or 59.2 for Shaman. General spell power benefits both casting roles. Damage-only and healing-only bonuses are separate. There is no automatic spell power per level.

For equipped swings use `(item roll + AP × base seconds / 14) × skill factor`. Divide base seconds by attack speed multiplier once for recovery. Natural hostile attacks use the profile's **total** roll and speed. Reserve profile AP for specials on these enemies. Use the equipped branch for armed NPCs. See [combat audit](Progression-validation.md) before adding a new effect or changing tooltips.

### XP

Let K(L) = 45 + 5L and X(L) be the authored XP to next level. See [all transitions](Progression-research.md#level-costs). At 60 progression stops. For a normal creature of level M author K(M). Compute the recipient's reward as `round(K(L) × authored / K(M) × gap)`. This preserves a named premium and evaluates the gap once. Set practice targets to zero.

- Equal or higher gives gap = min(1.20, 1 + .05 × (M − L)). Reward risk modestly and cap the incentive to carry.
- Gray gives zero, at or below 0 through player level 5 and L − 5 − floor(L/10) thereafter. Other lower enemies give 1 − (L − M) / Z. The Z values for levels ending at 7, 9, 11, 15, 19, 29, 39, 44, 49, 54, 59 and 60 are respectively 5, 6, 7, 8, 9, 11, 12, 13, 14, 15, 16 and 17. This deliberately retains the local brackets.
- Check gray first. Otherwise −3 or lower is green, −2 through +2 yellow, +3/+4 orange and +5 up red. Quest color signals challenge. Quest payments keep full XP through five levels over, then 80%, 60%, 40%, 20% and finally 10%. This allows batched returns.
- For N eligible members, round each positive personal kill reward times `(1 + min(.4, .1 × (N−1))) / N`, minimum one. Equal-level shares are 100/55/40/32.5/28%. Keep personal quest turn-ins whole. A level 10 character gets 81 for a level 9 normal, 95 for 10, 109 for 13, zero for 4. Rounding happens before and after sharing.
- No rested, exploration or profession XP is assumed. Discovery objectives pay through their quests. Only count rewards that exist.

## Authoring estimates for every level

These are design targets to test, including the still-unbuilt levels. Use P50 over whole trips for pace. A time band of 0.8–1.3 times `5 + 3L + .05L²` minutes allows for route knowledge and travel. The center totals about 152 hours through 59, an experienced route with increasing journey time. A first exploration can take 1.5–2 times as long. XP/h is X divided by those hours. Choose a quest share near 75% in the opening, then lower it toward 45% by 40 as world density and grind options grow. Use `max(.45, .78 − .008L)` ±8 percentage points. The remainder comes from kills. Allow overlap of content across zones. Never inflate one creature family to cover a missing trip.

For ordinary creatures start with `H = 28 + 15L + .35L²` HP, ±12%. Use `T = 12 + .26L` seconds for a trained, normally equipped character, and H/T as required landed DPS. Start with `D = (.7 + .86L) / (1 + .01L)` raw DPS including specials. Adjust for what the encounter actually allows. A caster that stops swinging to cast has a different budget from one firing between swings. Expect family variation of roughly 15%. Check named enemies, durable armed guards, early novice fights and multi-pulls separately.

Target equal-level physical reduction around 5–10% for opening wildlife, 10–18% around level 5 and 16–26% for established packs. Keep lower armor on casters. Derive total armor via `A = (400 + 85L) × reduction / (1 − reduction)`, including Agility. Try 80–120% of average hit over 1.8–2.8 seconds. Faster hits favor shields. Use the [profile ledger](Highlands-creature-builds.csv) to check against nearby families. These estimates are for authoring, with no runtime adjustments to HP, armor or damage by opponent.

| L | min | XP/h | quest % | Warrior HP / AP | Mage HP / MP | Shaman HP / MP | H | T s | D | 2H DPS | income target |
|---:|---:|---:|---|---|---|---|---:|---:|---:|---:|---:|
|1|8|2981|77|100 / 35|80 / 100|95 / 45|43|12.3|1.5|1.5|90|
|3|14|5813|76|120 / 45|100 / 190|115 / 105|76|12.8|3.2|2.6|158|
|5|21|7906|74|160 / 55|120 / 280|145 / 165|112|13.3|4.8|3.6|240|
|8|32|10062|72|210 / 70|160 / 415|195 / 255|170|14.1|7.0|5.2|386|
|10|40|11400|70|250 / 80|190 / 505|235 / 315|213|14.6|8.5|6.3|500|
|12|48|12573|68|290 / 90|220 / 595|265 / 375|258|15.1|9.8|7.4|626|
|14|57|13627|67|330 / 100|250 / 685|305 / 435|307|15.6|11.2|8.5|766|
|15|61|14106|66|350 / 105|270 / 730|325 / 465|332|15.9|11.8|9.0|840|
|20|85|16376|62|450 / 130|340 / 955|415 / 615|468|17.2|14.9|11.8|1260|
|25|111|18337|58|600 / 155|390 / 1180|515 / 765|622|18.5|17.8|14.6|1760|
|30|140|20314|54|750 / 180|440 / 1405|615 / 915|793|19.8|20.4|17.5|2340|
|40|205|26546|46|1050 / 230|540 / 1855|815 / 1215|1188|22.4|25.1|23.4|3740|
|50|280|31607|45|1350 / 280|640 / 2305|1015 / 1515|1653|25.0|29.1|29.5|5460|
|60|cap|—|—|1650 / 330|740 / 2755|1215 / 1815|2188|27.6|32.7|35.8|7500|

### Combat and recovery checks

For Warrior, begin at zero Rage and record the time to the first affordable action. Carry Rage and remaining cooldowns over each trip, with one point lost per second out of combat. Use the [current ability costs and measured recovery](Warrior-rage.md) when evaluating new gear, healing barriers and tank encounters.

Multiply T by the class band below at **each** checkpoint. Count attack attempts as 1 + floor(contact seconds / weapon speed) when ready, plus independent specials. Count completed casts as floor(casting seconds / cast time). Record crits, misses, partial ticks, recovery and death separately. A 3.5 s Warrior at 15, 30 and 60 should attempt roughly 4–6, 5–7 and 6–9 whites, respectively. Actual rank timing and distance can change this.

| Style | Kill time | Typical actions when trained | HP lost | Net mana target | Kills before food, water or a deliberate heal |
|---|---|---|---:|---:|---:|
|Warrior|0.75–1.25 T|opener, 1–3 Bash, bleed if it will tick, slow dangerous hitters|12–28%|none|3–6|
|Mage|0.8–1.25 T|4–9 casts, use control or 1–4 wand shots to finish|5–30% at range|25–55%|2–4|
|Shaman|1.0–1.55 T|1–2 bolts then empowered swings and 1–4 shocks, keep a heal in reserve|15–35%|10–35%|3–6|

These ranges describe a developed kit. Allow an opening Mage to use the whole pool and a starter Warrior to rely on Bash. Budget 5–12 s for looting and local movement. Credit natural recovery only while eligible. Track extra seated recovery per kill separately, aiming at 0–6 s Warrior, 3–10 Mage, 1–7 Shaman once supplies are available. Expect an inexperienced player to benefit more from a safe pull than a small stat gain. Measure deaths over at least 100 pulls in each band. Review isolated same-level deaths above 2% for trained solo players. Against −3 levels aim for 60–85% of normal time and little downtime. At +2 aim for 120–160%, at +3 test escape and control. Color alone adds no damage. A second equal enemy without control can deal roughly three single-pull damage budgets in sequence. Two should tax resources, three should favor retreat or grouping. Test patrol timing and caster line of sight before adjusting global stats.

### Gear, ranks and money

- Use a common two-hander reference `W = 1 + .52L + .001L²` listed DPS. This fits a modest starter, about 7.4 at 12 and about 36 at 60, keeping AP relevant without eclipsing the item. Use 0.78–0.90 W one-handed and 0.8–1.0 W on a utility staff. Pick 2.0–2.7 or 3.0–3.7 s, spread average damage ±20–25% and recalculate actual DPS after rounding. Wands are armor-bypassing finishers. Budget 30–50% of current sustained nuke DPS for a guaranteed wand, up to 65% for a prize. Check mana recovered during shooting and the cost of staying in contact.
- Target a guaranteed upgrade every 4–6 levels. Check a 5–12% **landed** offensive gain or a useful defensive swap. Common vendor gear anchors the floor. A crafted or difficult quest item can use uncommon budget. Use +5–10% listed DPS uncommon, +10–16% rare, up to +20% exceptional. Reduce a premium if a proc or attributes already supply it. Check replacement within 6–10 levels for a prize. Vendor, drop, recipe and quest sources must not each stack a separate quality increase.
- For an uncommon chest or 2H use `B = round(2 + .25L)` points, 75% for legs, 50% for hands, boots, cloak, shield or 1H. Ordinary whites can have none. Use up to 1.3B for a rare. One point buys 1 primary, 2 AP, 1 general spell power, 1.5 damage or 2 healing. Round once and limit to two useful stat types per item. Check the whole loadout. A point in Intellect also improves Empower and Stamina can change how many hits a character survives. Value crit, haste and regeneration by measured trip benefit. Never price permanent haste as a primary stat.
- Target geared physical reduction of 8–14% cloth, 15–22% leather and 22–30% mail before shields. Invert the armor equation, subtract naked armor, cloak and other occupied slots, then divide the remaining four-piece budget roughly 33/27/21/19% chest/legs/feet/hands. A shield may add 3–6 percentage points and block about 20–30% of a normal hit before Strength. Test Protective Stance separately. Delay plate decisions until a trainer and a distinct defense budget exist.
- Review ranks every 4–6 levels or when a core spell drops below its role. For a main nuke start with `(H/T) × cast seconds / (1 + crit probability)` after accounting for average spell gear. Subtract expected gear × coefficient to find base damage. Start with cast seconds / 3.5 capped at one, discount slows, persistent area damage and instant burst. Price a full sequence at the class pool fraction above. Check zero spell gear, downranking, overheal, movement and the maximum number of ticks. A heal should restore about 18–28% of same-level Shaman HP, cost 10–16% of mana and trade throughput against efficiency. A HoT buys time to swing, so demand a premium for that freedom. Price area casts against two targets before testing a packed camp.
- For example at 20, H = 468, T = 17.2. With 10 spell damage and 6% crit, try a 2.7 s bolt for 61 + .8 power and 68 mana. Seven casts spend 476 of 955. Try a 2.2 s heal of 100 + .8 healing at 72 mana for a 415 HP, 615 mana Shaman. These are design exercises. Test against earlier ranks before adding either.
- The income column is a proposed ordinary gross budget `C = 60 + 28L + 1.6L²` per level, combining quest coin, loose currency and actual trash sales. At cap use a level-equivalent play interval. Base the next hub on observed purses if these estimates diverge. Spread 60–80% through quest coin, remainder over expected eligible kills, taking resale value into account. Allow 30–50% for priority training averaged over a few levels, 10–20% for food, travel and supplies, leaving room to save. A dependable weapon should cost ~0.5–0.9 C, and sell for 8–20% of that price. Avoid vendor buyback or crafting arbitrage.
- For each band provide plain food and drink restoring roughly 60–100% of an ordinary pool over 10 s. Target 3–6% C per use, with gathered meals saving money or granting a small temporary benefit. Model time spent gathering, vendor reagents, skill failures, sale value forgone, travel and bag pressure. Price a crafted substitute below its vendor counterpart in cash plus common inputs, reserving better stats for scarcer ingredients. Check enchanting plus a meal and alchemy together. Do not require professions, rare loot or trading to clear normals.

### Worked examples for future requests

**Level 18 ridge guard.** H ≈ 411, T ≈ 16.7, D ≈ 13.7. Give 410 HP, 480 total armor (~20%), 22–34 every 2.4 s and one telegraphed 24-damage strike every 12 s. That totals 13.7 DPS assuming the special adds to swings. If the cast replaces swings, measure its actual net damage before changing the cooldown. Give 135 XP. At 32% kill share about 46 kills fund the level's fighting share. At ~1,082c gross and 25% from kills target ~6c per kill including trash, e.g. 3c plus a 50% roll for a 6c scrap before rare resale adjustments. Test 13 m acquisition, 35 m leash, 8 m/s chase and 300 s respawn, isolated on the road and with one avoidable patrol at camp. A named captain might offer 1.4H, 1.15D, 1.25K and a quest. For a group elite start around 2.5H, 1.4D, 2K plus a group objective. Verify time, threat and recovery with intended group size.

**Level 22 uncommon two-handed mace.** Require 22, budget at 22. W = 12.92, choose 39–59 at 3.5 s (14 DPS), +4 Strength and +4 Stamina. Versus common 18 at 10.68 DPS, a level 22 Warrior with 140 AP gains ~19% white DPS including Strength, toward the high end for a difficult reward. Compare also with common 22 (~7.2% gain including Strength). Use a multi-trip finale or a 1–2% named drop with a common merchant alternative around 950c. Sell for 120c. At 2% the chance of still lacking it after 30 eligible kills is 54.5%. Keep that path viable.

**Level 20–24 hub.** Start at 167,200 cumulative XP, finish at 272,300. Across four transitions budget 105,100. At ~61% turn-in share plan 64,000 main XP plus 41,100 combat (~270 equal kills at 152.5 each). Use 16 outings with three objectives each, e.g. 8 short links × 500, 32 field quests × 1,350 and 8 finales × 2,100. Combine 12–14 required and 3–5 incidental fights per outing. Measure the actual recipient level at every hand-in. Include eight optional trips or extensions at 1,250 each plus 40 extra fights. A completionist earns ~121,200 or halfway through 24. A careful player avoiding 60 fights can replace the shortfall with optional objectives. A duo on identical kills needs ~18,500 extra per member and a full group ~29,600. Supply overlapping neighboring routes, extra patrols and group contracts before making this the sole passage.

Allow about six hours centrally, 22–24 minutes per outing. Budget 4–7 minutes of travel, 2–4 for looting, dialogue and town, then measure recovery and contention. At 5 m/s a five-minute round trip allows ~750 m one way before detours. Keep objectives within a short walk of each other. At 17 kills in 10 combat minutes and a five-minute respawn, provide at least 9 usable spawns per independent party plus space for patrols and return traffic. Budget ~5,600c gross across the four levels with ~3,900c guaranteed, two armor choices, a weapon option and a consumable cache. Simulate rare drops as upside. Recheck one crowded evening and one quiet session before expanding.
