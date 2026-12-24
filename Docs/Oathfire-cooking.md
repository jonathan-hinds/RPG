# Apprentice Cooking in Oathfire

Right-click Morga, the Cooking Trainer by the food rack in the Oathfire Trade District (X 2055, Z 450). All classes can spend 10 copper to learn Cooking and two starter recipes. Click **Cooking** in the spellbook, select a dish and choose **Create** or **Create All**. No fire or tool is needed. Each serving takes three seconds on the realm. Escape, Cancel, movement, leaving the ground or combat stops the batch. Completed dishes stay in the bag. The unfinished serving costs nothing.

Boars drop Boar Meat, wolves drop Wolf Ribs, and both regular and Sunscale Orjin drop Orjin Meat. Each animal has a 75% chance to yield one or two cuts. These are common crafting materials. Sell Trash leaves them in the bag. The existing Wolf Meat collection quest keeps its own drops. Grakka sells Highland Sage and Rock Salt for 10 copper per five.

## Recipes

Return to Morga for further lessons. Each recipe makes one serving. A meal restores the listed health over 15 seconds. After ten continuous seconds of eating, Well Fed increases **both Stamina and Spirit** by the listed amount for 15 minutes. Another qualifying meal replaces and refreshes the bonus. Death removes it. Vendor food provides no bonus.

| Skill | Dish | Lesson | Ingredients | Health | Well Fed |
| ---: | --- | ---: | --- | ---: | ---: |
| 1 | Seared Boar Chop | Included | Boar Meat | 180 | +1 |
| 1 | Wolf Broth | Included | Wolf Ribs | 210 | +1 |
| 10 | Glazed Wolf Ribs | 10c | Wolf Ribs, Rock Salt | 240 | +1 |
| 18 | Sage-Roasted Haunch | 15c | Boar Meat, Highland Sage | 270 | +2 |
| 26 | Spiralhorn Jerky | 20c | 2 Spiralhorn Meat, Rock Salt | 300 | +2 |
| 35 | Highland Skewers | 25c | Boar Meat, Orjin Meat, Highland Sage, Canyon Peppers | 330 | +2 |
| 44 | Crisp Orjin Strips | 30c | Orjin Meat, Rock Salt, Wild Tallow | 360 | +3 |
| 52 | Hunter's Stew | 35c | Wolf Ribs, Orjin Meat, Highland Sage, Canyon Peppers, Marbled Flank | 390 | +3 |
| 60 | Sage-Roasted Spiralhorn | 40c | 2 Spiralhorn Meat, Rock Salt, Highland Sage | 420 | +3 |
| 68 | Oathfire Feast | 50c | Boar Meat, Wolf Ribs, Orjin Meat, Highland Sage, Rock Salt, Golden Sap | 450 | +4 |

See the [Highlands drop tables](Highlands-Wild-Loot.md#material) for sources and chances. The new ingredients come from personal corpse loot and require no gathering skill.

## Design and tuning

The apprentice cap and trainer path follow [Classic Cooking](https://www.wowhead.com/classic/guide/cooking-leveling-1-300-wow-classic). Recipes use the [Classic difficulty colors](https://www.icy-veins.com/wow-classic/professions-guide). Orange always grants a point, yellow has a 65% chance, green has a 25% chance and gray grants none. The percentages and thresholds are local tuning choices. The realm rolls once per completed serving. Every interval up to 75 has an orange option.

The [classic trade skill layout](https://www.curseforge.com/wow/addons/classic-trade-skill-frame) informed the skill bar, recipe counts, result preview, reagent counts and quantity controls. Green item text describes the eating time, health restored and stat bonus. [Herb Baked Egg](https://classicdb.ch/?item=6888) is the reference for the delay and duration. The existing trainer, spellbook, standard window, slots, tooltip theme and cast bar supply the game visuals.

## Extending the system

The profession asset lives in [Resources](../Assets/Resources/RPGClone/Professions/Cooking.asset). The realm resolves a profession by ID and each recipe by its output item ID. Keep each output unique within its profession and combine repeated ingredients into one entry with a quantity. Level-one lessons with zero cost come with training. The current panel fits ten recipes and up to six ingredients per recipe. Add scrolling for larger catalogs. The spellbook lists learned professions automatically. Add a trainer and an appropriate output summary for each new craft. See [Skinning](Oathfire-skinning.md) for primary slots and gathering interactions.

## Connected acceptance

Use matching protocol 15 Highlands builds. Test with two signed-in accounts on separate machines.

1. Train one character and reconnect. Verify the price is charged once, the two starters persist and the other character has no Cooking entry.
2. Gather all three cuts, sell trash, then buy seasonings. Verify loot cannot be claimed twice and that the ingredients survive selling trash.
3. Start a batch. Move during the second serving. Verify one set of ingredients was spent, one dish appeared and the first skill point persisted. Repeat with Escape and combat. Trade away a required material mid-cast and verify the realm stops without consuming the remaining ingredients.
4. Eat for nine seconds and move. Verify no new Well Fed bonus. Eat for ten seconds, check the buff and maximum health on both clients, then replace it with a higher-tier meal. Check expiration, death and bought jerky.
5. At 75, verify all recipes are gray, the highest lesson can be trained and further servings award no skill.
