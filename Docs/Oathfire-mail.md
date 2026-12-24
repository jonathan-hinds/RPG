# Oathfire Post

Right-click the [mailbox](Cinderpost.png) by Branna at X 2078, Z 469. The [wax-sealed envelope](MailIndicator.png) on the minimap shows unread mail. It clears after you read the last unread letter. Use the mailbox within five metres, outside combat, crafting and trades.

## Sending

Click **Send mail**. Type part of a name to see up to five characters, including logged-out characters. Prefix matches come first. Keep typing over the highlighted suffix, press Tab or pick a name. Verify the full name on the confirmation button. The realm requires an exact character name, ignoring case. You can send to another character on your account. Characters must have been imported into this realm.

Right-click an item in a bag or drag it to an attachment slot. Click an attachment to remove it. Split a stack in your bags first if you want to send less. Unequip gear or bags before attaching them. Quest items are excluded. A letter can hold up to twelve stacks. Postage is 30 copper for a letter or 30 copper per attached stack. Use gold, silver and copper fields to include money. Switch **Send money** to **C.O.D.** to request payment for items instead. Enter a subject or let an attachment fill it in.

## Receiving

The inbox shows seven letters per page. Click a letter to read, reply, copy the message text, collect a stack, take coins, collect everything or return an eligible parcel. Shift-click a row to collect everything in one transaction. A full bag leaves a bulk claim untouched. C.O.D. always needs confirmation, including after Shift-click. Taking the first stack pays the entire price. The sender receives the money through the post. Delete is available once all valuables are collected.

Ordinary letters last 30 days. Unpaid C.O.D. expires after three days. Unclaimed original parcels return once. Returned parcels and paid C.O.D. contents expire without a second return. Clear mail and resolve pending outgoing valuables before deleting a character.

## Realm and verification

Use matching protocol 28 clients and simulation with `realm_api.py`, `realm_store.py` and `realm_mail.py`. The API creates the mail tables and character-name suffix index at startup. The existing online SQLite backup includes them. Mail stays on the realm. It is excluded from character JSON and public snapshots. Manual delivery delays are disabled. Delivery occurs when the realm commits the bag and wallet changes together with the mail transfer. The sender may then log into an alt.

Autocomplete waits 160 ms after typing. The server limits outstanding mail API requests to four, reads through a separate query-only SQLite connection, and sends unread changes through targeted messages. Name queries and inbox browsing do not request world saves. Mail transfers can bring the next checkpoint forward at most twice per second. Each checkpoint sweeps at most 32 expired letters after a two-minute grace period to cover transfers already in flight.

Before release, test with two authenticated remote clients and an alt. Verify exact recipient rejection, alerts while online, reconnect, full bags, enchanted equipment and C.O.D. Compare simulation frame times and checkpoint latency while players search and transfer during combat elsewhere. Local database and EditMode tests do not measure live network performance.

The [Classic manual](https://us.media.blizzard.com/manuals/wow/wow-classic-manual-enUS.pdf#page=149) describes the original one-attachment mailbox. This implementation uses the [multi-attachment mail workflow](https://warcraft.wiki.gg/wiki/Mail) and [Shift-click collection](https://www.curseforge.com/wow/addons/ultimatepostal/files/10098670). Realm-wide substring matching and immediate delivery are project choices. Copy text uses the clipboard. It does not create a new inventory item.

## Art sources

[Editable Blender model](../ArtSource/Oathfire/Cinderpost.blend) and [Unity prefab](../Assets/Resources/RPGClone/Cinderpost.prefab). From the project root, run `python ArtSource/Oathfire/Post.py` with Pillow and NumPy, then `blender --factory-startup -b -P ArtSource/Oathfire/Forge.py` in Blender 5.1 to regenerate the atlas, mesh and Blender source. The HUD draws the letter directly in `MMOHudGraphic`.
