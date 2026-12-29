# Character statistics

Press **C** and use the right-side tabs. The shield opens Character, the scroll opens Statistics and the hammer opens Skills. Press **K** to toggle Skills directly. The existing character window closes and reopens on the equipment page.

| Section | What counts |
|---|---|
| Adventure | Time connected to the realm on this character, including time spent idle. Completed quests and total XP come from the existing quest log and experience component. |
| Wealth | The starting wallet plus gross receipts from quests, loot, sales, mail and trades. Spending, restoring a balance and reversing a failed purchase never increase this total. Current money is the spendable balance. |
| Combat | Total kills follow party kill credit even without a matching quest. Killing blows count the credited source. Hits use the resolved combat amount after mitigation, including critical and periodic hits. Deaths include environmental deaths. |
| Duels | Both participants get credit when the countdown reaches active play. Wins follow the realm's winner decision, including forfeits. A duel that ends at one health is not a death. |

Existing characters retain saved quest completions and XP. The first updated admission uses the saved balance as the minimum accumulated amount. Earlier spending, playtime, combat and duels cannot be recovered from older saves.

## Network and persistence

Use updated client and dedicated server builds together. Statistics are stored in the existing character JSON at the normal realm checkpoint. The public participant snapshot and movement messages stay unchanged. A server build predating this feature can discard the new field on its next checkpoint.

The client sends a one-byte open or close flag. On open the authenticated actor sends a private 48-byte snapshot. Subsequent changes are combined at the existing half-second publishing interval. At most two statistics updates per second are sent to a viewer, excluding transport overhead. The displayed clock advances from the received duration using local elapsed time. There are no statistics updates for a closed or unchanged page.

## Connected checks

1. Log in with a returning character, open the page and compare the quest log, wallet and saved XP. Spend money and confirm only the balance drops. Sell an item and verify both totals increase by the sale price.
2. Group two accounts. Kill an enemy near both players and repeat outside credit range. Compare total kills and killing blows. Check that the highest hit agrees with the combat log.
3. Decline a duel, then fight one to completion and forfeit a rematch. Check both characters' totals, wins and deaths.
4. Inspect the named message `realm_statistics_v1` on each client. Leave one page closed, open the other and idle, then deal several hits within one update. Verify only the viewer receives updates. Close the page, log out and reconnect after a delay. Verify counters persist and offline time is excluded.

## Skills and gathering

The Skills page shows learned weapon skills, primary professions and secondary skills. Click a section heading to collapse or expand it. Weapon ranks come from the character's weapon entries and the cap follows level. Profession caps come from the profession assets. The two-slot count excludes secondary professions.

The red button next to a profession opens a confirmation. Unlearning deletes its progress, purchased recipes, tracking and related action-bar bindings. Items stay in the inventory. The trainer charges the usual price to relearn a profession. First-time training starts at 1. Relearning starts at 0 and restores free starter recipes. A trained character at 0 can still use rank-one resources and recipes. Only the forgotten IDs persist between unlearning and retraining.

The [Classic skills screenshot](https://dotesports.com/wow/news/how-to-unlearn-profession-world-of-warcraft-classic) informed the collapsible sections, blue bars and removal control. The [Forever character panel](https://www.method.gg/wow-forever/understanding-wow-forevers-ui) informed the right-hand icon tabs. The game draws its own HUD symbols. Add pages through `AddTab` on the character presenter. Only the visible page ticks and the Statistics subscription ends on tab change or window close.

The [Classic manual](https://us.media.blizzard.com/manuals/wow/wow-classic-manual-enUS.pdf#page=123) and [skinning guide](https://www.gamebanshee.com/news/78462-world-of-warcraft-official-strategy-guide-excerpt-7.html) describe opening loot after gathering. Protocol 52 reuses the standard loot presenter. Click the stack, wait for the existing auto-loot timer or close with Escape, the close button or movement. The realm grants the material and rolls skill only on a successful claim. This keeps closing and retrying from farming skill. A full bag leaves the roll available. A reservation ends on release, source expiry, moving away or after 60 seconds. Ordinary personal corpse loot remains independent.

New node professions use the gathering catalog and the same cast and claim logic. Supply a profession, item, yield, skill bands, tool if needed, timing and sites. A new source that is not a resource node must validate its own identity and eligibility at cast and claim and send its result through the same gather offer. Only the realm holds the item roll, source reservation and skill decision. The client submits the one-use offer ID.

### Verification

Check a single connected player and two eligible party members. Race the same herb and the same skin. Close before auto-loot, retry with full bags, then free space and claim. Verify one grant, at most one skill point, no success message, shared depletion and preservation of other players' personal loot. Reconnect after unlearning, after retraining at zero and after the first gain. Check the trainer, spellbook, map, action bar, recipes and other skills at each step.

This change leaves item values, yields, XP, equipment, timers for casting and respawn, and training costs unchanged. At any gear level and group size, waiting for the default two-second auto-loot on ten successful gathers adds up to 20 seconds per trip versus the previous immediate grant. Clicking can reduce that delay. This is a timing projection, pending connected playtests.
