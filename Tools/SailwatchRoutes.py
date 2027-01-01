"""Replay the itinerary in Docs/Sailwatch.md with actual asset XP and copper.

Each leg includes optional contacts. Travel, gear and recovery are assumptions,
not measurements from a connected realm. Run with python Tools/SailwatchRoutes.py.
"""
from HighlandsRoutes import Route, thresholds, quests

JOBS = {int(q["questId"].split("_")[1]): q for q in quests.values()
        if q["questId"].startswith("sailwatch_")}
# Kilometres, enemy contacts at levels 9 through 13, hand-ins in order.
# Same itinerary. Budget two salvagers, two additional nest defenders, three
# signalmen, two scavengers and two drummers for a direct solo approach.
LEGS = (
    (2.30, (3, 4, 0, 0, 0), (1, 2)),
    (2.25, (0, 12, 9, 0, 0), (4, 5, 6, 7)),
    (3.55, (0, 4, 14, 4, 0), (8, 9, 11, 10)),
    (2.70, (0, 0, 15, 4, 0), (12, 13, 14, 3)),
    (4.65, (0, 0, 4, 11, 4), (15, 16, 17, 18)),
    (3.15, (0, 0, 4, 9, 6), (19, 20)),
    (.80, (0, 0, 0, 0, 0), (21,)),
)


def replay(size, start):
    session = Route(size, 10)
    session.xp += start
    initial = session.xp
    completed = []
    for _, counts, handins in LEGS:
        for level, count in enumerate(counts, 9):
            for _ in range(count):
                session.fight(level)
        for n in handins:
            session.turn(JOBS[n])
            completed.append(n)
    assert sorted(completed) == sorted(JOBS) == list(range(1, 22))
    assert session.copper == 1200 and session.xp - initial - session.combat == 19800
    stationary = 31 + sum(km for km, _, _ in LEGS) * 1000 / (7.25 * 60) + session.kills * 8 / 60
    print(f"Party {size}, entry {start:+} from 10, {session.xp-initial} XP, "
          f"{session.copper} guaranteed copper, level {session.level} +{session.xp-thresholds[session.level-1]}")
    for gear, weight in (("outdated", 1.33), ("ordinary", 1), ("exceptional", .83)):
        minutes = [round(stationary + seconds * session.kills * weight * {1: 1, 2: .65, 5: .35}[size] / 60)
                   for seconds in (20, 25, 23)]
        print(f"  {gear} minutes (Warrior / Mage / Shaman) {minutes}")


if __name__ == "__main__":
    for group, offset in ((1, 0), (1, 6542), (2, 2312), (5, -493)):
        replay(group, offset)
