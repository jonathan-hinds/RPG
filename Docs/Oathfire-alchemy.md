# Oathfire Alchemy

Velra teaches Alchemy for 10 copper on the west side of the Oathfire Trade District (X 2042, Z 456). Alchemy takes one of two primary profession slots. Herbalism pairs well with it. Any character can use a finished brew.

Open the spellbook and click Alchemy. The first two recipes come with training. Each craft takes three seconds while standing still out of combat. Return to Velra for additional recipes. The number in the skill column is also the copper cost of each additional lesson.

| Skill | Recipe | Reagents | Effect |
|---|---|---|---|
| 1 | Rosewell Potion | Dawnstar | 75 health |
| 1 | Starwell Potion | Mistwillow | 60 mana |
| 10 | Briarheart Elixir | Dawnstar, Mistwillow | Restores 2 health every 5 seconds, including in combat |
| 18 | Craghide Elixir | Dawnstar, Wild Tallow | +50 armor |
| 25 | Galestride Potion | Mistwillow, Cindercoil | +50% movement speed for 12 seconds |
| 35 | Elixir of Thorns | 2 Dawnstar, Cindercoil | Returns 2 Nature damage to melee attackers and generates threat |
| 40 | Elixir of Defiance | Cindercoil, Orjin Secretion | +10% threat from attacks |
| 45 | Potion of Quickening | 2 Mistwillow, Frostvein Shard | +15% melee attack speed and casting speed for 10 seconds |
| 55 | Dawnsong Elixir | Dawnstar, Mistwillow, Golden Sap | +10 healing power |
| 60 | Starflare Elixir | 2 Mistwillow, Cindercoil, Frostvein Shard | +10 spell power for one hour |
| 65 | Elixir of the Guardian Spirit | Dawnstar, Mistwillow, Cindercoil, Golden Sap | Direct healing spells shield the target for 10 damage for 8 seconds |

Dawnstar and Mistwillow require Herbalism 1. Cindercoil requires 15. Boars drop Wild Tallow, Orjin drop Orjin Secretion, Trog Casters drop Frostvein Shards and Embercrests drop Golden Sap. See [Wild loot](Highlands-Wild-Loot.md) for additional sources.

Potions share a two-minute cooldown. Elixirs share a separate three-second cooldown. Different elixir effects coexist for one hour or until death. Drinking another of the same kind refreshes its timer. The realm tracks damage-based threat per enemy independently of kill credit. Defiance affects new attacks only.

## Connected play checks

Use matching protocol 23 client and realm builds. On a character with an open primary slot, learn Alchemy, make two Rosewell Potions and a Starwell Potion, and drag one of each to the action bar. Take damage, then drink a Rosewell Potion from the bag while moving. Both action buttons and both stacks should show the same clockwise reveal and countdown. Verify that a second use during cooldown spends nothing and reconnecting preserves the remaining time. Repeat from the action bar after expiry.

For a threat check, have two players attack the same enemy. A player dealing 100 damage with Defiance should hold attention over a player dealing 105 without it. At 111 damage the second player should take aggro. Check that death and retreat reset the encounter.

Check Thorns against a melee attacker and a ranged caster. Only the melee hits should return damage. With Quickening active, a two-second Healing Beam should take about 1.74 seconds. A cast already in progress keeps its original duration. Cooldowns stay unchanged.

With Starflare active, check that Spell Damage and Healing Power each increase by 10. Drink another after the cooldown to refresh the hour without doubling the bonus. Add Dawnsong and verify that Healing Power is now 20 above its original value while Spell Damage stays 10 above it.

With Guardian Spirit active, cast Healing Beam on yourself or an ally, including a full-health target. A hit dealing 4 damage after mitigation should leave 6 absorption. Heal again to refresh the shield to 10 for a new 8 seconds. A recipient with only the shield cannot grant it to others.

## Thumbnail production

The replacement brews retain their original recipe IDs and thumbnails. Thorns uses `bloodbloom_potion`, Quickening uses `nightfall_potion` and Guardian Spirit uses `dawnfire_potion`.

The built-in image generator made each [256 px thumbnail](../Assets/_Project/UI/Icons/Items/Alchemy/) independently. The two in-project references were `Consumables/consumables_springwater_flask_256.png` and `WildLoot/orjin_secretion.png`. The final prompt for each file combined this text with the corresponding subject below.

> Create a companion square item thumbnail for the very same game. Use both supplied game icons as direct style references. Closely match the first reference springwater flask framing and size, with the second reference glass painting quality and rich painterly color. Single centered beginner apothecary bottle, whole cork and bottom visible with 12% breathing room at top and bottom, 76% total height. Thick hand-blown glass, chunky faceted painterly highlights, luminous translucent colored liquid, natural cork. High quality hand painted digital gouache brush strokes, strong simple silhouette, no black outlines. Background is a muted contrasting colored brushy halo fading to dark painted vignette in the corners, edge to edge. No frame, no gems or metal decoration, no letters, no symbols, no other objects. New subject:

| File | Subject |
|---|---|
| `alchemy.png` | single modest glass alchemy retort with a curved spout and purple bubbling liquid, green sprig tied at neck; simple, iconic profession emblem |
| `rosewell_potion.png` | a simple small round glass potion with bright ruby red liquid, cork, twine and one rose petal |
| `starwell_potion.png` | a simple squat triangular potion of electric sapphire blue liquid with cork and silver twine |
| `briar_elixir.png` | tall cylindrical glass vial of leaf green liquid with one small sprig tied to the cork |
| `gale_potion.png` | slightly tilted teardrop flask of bright turquoise liquid with a single white feather tied at neck |
| `challenge_elixir.png` | small square flask of fiery orange liquid, dark leather cord |
| `crag_elixir.png` | squat hexagonal glass bottle of opaque slate silver liquid with a dark leather cord |
| `grace_elixir.png` | tall pear-shaped vial of golden yellow liquid with one tiny white daisy tied at neck |
| `bloodbloom_potion.png` | wide angular bottle of dark crimson liquid with red cloth wrap at neck |
| `nightfall_potion.png` | wide diamond flask of deep indigo liquid with blue cloth wrap at neck |
| `dawnfire_potion.png` | rounded triangle flask of bright purple liquid with a pink and blue twine wrap at neck |

The built-in image generator used `grace_elixir.png`, `crag_elixir.png` and `challenge_elixir.png` as references for [Starflare](../Assets/_Project/UI/Icons/Items/Alchemy/starflare_elixir.png). Its full prompt follows.

> Create one square fantasy RPG inventory icon for Starflare Elixir, a spell power brew. The three input images are style references from the same inventory. Match their brushwork, scale, values and lighting closely. A single upright, stout, flat-bottomed clear glass flask with a distinctive tall hexagonal body, broad cut shoulders tapering inward at the base, short narrow neck, thick lip and chunky warm cork. Wrap the neck with a simple dark violet cord with a small four-pointed gold star charm hanging on the right shoulder. Inside, luminous icy periwinkle liquid with one swirling ribbon of pale cyan starlight melting into violet at the bottom and two tiny star glints. Crisp white angular reflections on thick glass. Simple bold hand-painted shapes readable at 40 pixels. Center the whole bottle filling 80% of height. Opaque dark muted petrol-teal painted vignette with visible broad diagonal brushstrokes and a soft contact shadow exactly like the references. No border, label, text, UI, extra objects or effects outside the bottle.
