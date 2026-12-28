# Character statistics

Press **C** and choose **Statistics**. Choose **Character** to return to equipment. The existing character window closes and reopens on the equipment page.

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
