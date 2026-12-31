# Skinning at Oathfire

Kavra stands under the eastern shelter, just east of Quartermaster Grakka (X 2082.3, Z 457.6). All classes can train Apprentice Skinning for 10 copper from character level 1, the same starting point as Cooking. Grakka sells a reusable Skinning Knife for [82 copper](https://classicdb.ch/?item=7005). Keep it in your bags. He also carries food, water, bags, cooking supplies and the existing testing coin. Other vendors keep their original inventories.

The trainer and spellbook show how many of the character’s two primary profession slots are occupied. Skinning uses one. Cooking is secondary and remains available even with both slots full. Learning recipes costs no additional slots. Profession definitions default to primary. Mark a new secondary profession with `secondary` on its asset. The realm checks the limit before charging the wallet. The spellbook automatically lists trained professions and treats gathering skills as passive.

## Gathering

Loot a boar, wolf, Orjin, Sunscale Orjin or Embercrest. Once your personal loot is empty, hover for **Skinnable** and right-click within five metres. The realm starts a three-second cast. Stand still on land, out of combat. Escape, movement or entering combat interrupts it. The resulting material appears in the [normal loot window](Character-statistics.md#skills-and-gathering). The knife stays in your inventory.

Only characters eligible for that kill’s personal loot can skin it. The first eligible skinner to finish the cast reserves the shared reward. Claiming it consumes the skin. Closing without taking it leaves the skin available until the corpse disappears. Party members can still collect their own ordinary loot. Empty eligible corpses last 20 seconds, then despawn. Skinning an otherwise empty corpse returns it to the normal short despawn timer.

## Levels and materials

The [Classic Skinning guide](https://www.wow-professions.com/classic/skinning-leveling-guide-classic-wow) informed the knife and creature-level requirements. Skinning 1 allows creatures through level 10. Levels 11–19 require 10 points per level above 10, then level 20 and above require five times the creature level. Apprentice caps at 75, enough for level 17.

The [Classic profession guide](https://www.icy-veins.com/wow-classic/professions-guide) describes gathering difficulty colors and the chance to miss a skill point even on orange beasts. Oathfire uses 90% for orange, 65% for yellow, 25% for green and 0% for gray. Red means the character needs more skill. The yellow threshold is the greater of five times the creature level or the required skill. Green starts 20 points later and gray starts 40 points later or at 75. Level 8 and 9 wildlife can advance Skinning to 75.

These weights are tuned for the Highlands. The table allows rare hides at level 9 so they can drop in the current zone. Rows from level 11 onward are ready for future wildlife.

| Beast level | Leather Scraps | Light Leather | Light Hide | Medium Leather |
| --- | ---: | ---: | ---: | ---: |
| 1–3 | 85% | 15% | 0% | 0% |
| 4–6 | 55% | 45% | 0% | 0% |
| 7–8 | 25% | 75% | 0% | 0% |
| 9–10 | 10% | 85% | 5% | 0% |
| 11–15 | 0% | 90% | 10% | 0% |
| 16–17 | 0% | 60% | 10% | 30% |

Edit the [Skinning table](../Assets/Resources/RPGClone/Professions/SkinningTable.asset) in Unity to register wildlife definitions and set weights. Keep tiers in ascending order and each row at 100. All four outputs are crafting materials. These drops leave wildlife meat and quest tables intact.

## Connected checks for protocol 16

Use matching Windows client and Linux realm builds. The protocol changed because shop indices and corpse commands changed.

1. On a character with Cooking, learn Skinning. Verify one of two primary slots in the trainer and both skills in the spellbook. Reconnect to check progress and gold.
2. Loot a beast without a knife and check the red tool hint. Buy a knife, fill your bags, then try again. Make room, move during a cast and cancel another with Escape. Check that neither attempt grants a point or material.
3. Have two eligible party members cast at the same corpse. Check for exactly one award and at most one point. Repeat with one player retaining unclaimed personal loot. Verify that player can still loot.
4. Reconnect and revisit the spawn. A late request for the previous kill must never take an item or a skin from its replacement. Kill a humanoid and verify it never offers skinning.
