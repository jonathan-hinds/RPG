# Warrior Charge in the Highlands

Use the Charge 52 client for the cancellation visuals. The realm still uses protocol 52. It decides the route, movement, impact, damage and Rage. A client can request the ability but cannot submit an impact.

## Movement and contact

The previous ground check reached only 0.85 m below the Warrior. A normal jump peaks at 1.55 m. Charge now checks for supporting terrain below the jump and blends the Warrior down while moving forward. The deeper check applies at launch, so a jump cannot carry a charge across a missing section of ground.

The old loop could end up a fraction of a millimeter outside 2.5 m. At that point it skipped the remaining step but kept waiting for contact. It also stopped on horizontal distance and tested impact in three dimensions. A moving opponent could close the gap. Docile creatures only respond to damage, even though the realm flags both combatants as engaged at launch.

The realm now checks sight, a complete navigation route, ground support and body clearance before starting the cooldown. A route can bend around a low obstacle. A wall blocking sight rejects the cast. Moving targets can trigger a new route. Movement and arrival use three-dimensional distance with 6 cm of tolerance. After the 0.18 s strike animation, damage requires a living, attackable target still visible within 3.25 m.

If a new obstruction stops movement, the realm releases control and sends a cancellation event. A controller that makes less than 20% of its requested forward progress for 0.12 s also ends the dash. The four-second travel limit remains a last resort. Cancellation after launch keeps the cooldown and awards no impact Rage.

## Classic reference and scope

[Blizzard's Classic beta fixes](https://us.forums.blizzard.com/en/wow/t/wow-classic-beta-and-stress-test-bug-fixes/255823) identify terrain lock during Charge as a bug. [Classic players describe jumping immediately before Charge](https://www.reddit.com/r/classicwow/comments/wkcv8o/). These reports inform the desired feel. The path checks and tolerances above are local implementation choices.

[Classic rank one](https://www.wowhead.com/classic/spell=100/charge) has an 8–25 yard range, a 15 s cooldown, Battle Stance and out-of-combat requirements, 9 Rage and a one-second stun. The Highlands keeps its existing cast rules, 25 m maximum, 15 s cooldown, 18 m/s speed, physical strike and [10 Rage on impact](Warrior-rage.md). No gear, progression, reward or party formulas changed.

## Verification

Unity EditMode tests use the movement controller and navigation geometry. From jump height, 85 of 85 accepted approaches to docile positions and 85 of 85 to aggressive positions reached contact. The sample used up to four approaches per placement, with 94 sampled starts per disposition. Separate tests cover a submillimeter residual, slopes, a moving destination, blocked sight, low barriers, unexpected collisions and cancellation without a target.

Connected gameplay still needs a Warrior and a remote observer. Try standing and jumping into Charge against an untouched Spiralhorn and an aggressive creature, including on slopes. Check one impact, one Rage grant, retaliation, normal controls and the observer's trail. Try a wall before launch and a target killed during travel. Check no cooldown for the wall, no impact on the dead creature and prompt recovery on both screens.
