"""Read-only Highlands projections. Run with Python 3 and PyYAML.
The Unity tests check the actual reward functions. This model assumes independent
personal loot, aligned quest acceptance, shared kills, all members in range,
no trade and immediate turn-ins. X denotes a level 10 opponent.
"""
from bisect import bisect_right
from itertools import accumulate
from pathlib import Path
import random
import yaml

ROOT = Path(__file__).resolve().parents[1] / "Assets/_Project/Configs"


def asset(path):
    source = path.read_text(encoding="utf-8-sig").split("MonoBehaviour:", 1)[1]
    return yaml.load(source, Loader=getattr(yaml, "CSafeLoader", yaml.SafeLoader))


quests = {q["displayName"]: q for q in map(asset, (ROOT / "Quests").rglob("*.asset"))
          if "questId" in q}
redwater = {q["questId"].removeprefix("redwater_"): q for q in quests.values()
            if q["questId"].startswith("redwater_")}
curve = asset(ROOT / "Progression/Warrior_Level_Progression.asset")["levelOverrides"]
thresholds = [0] + list(accumulate(row["experienceRequired"] for row in curve))


def chance(table, item):
    loot = asset(ROOT / f"Loot/{table}.asset")
    guid = next(ROOT.rglob(item + ".asset.meta"))
    key = guid.read_text().split("guid: ")[1].split()[0]
    return next(row["dropChance"] for row in loot["entries"] if row["item"]["guid"] == key)


pelt = chance("Wolf_Trash_Loot", "Matted_Pelt")
meat = chance("Wolf_Trash_Loot", "Wolf_Meat")
charm = chance("Bristleback_Trash_Loot", "Bristleback_War_Charm")
core = chance("Ash_Canyon_Quest_Loot", "Ember_Core")
tusk = chance("Boar_Trash_Loot", "Cracked_Tusk")


class Route:
    def __init__(self, size, level=1):
        self.size = size
        self.xp = thresholds[level - 1]
        self.kills = self.combat = self.copper = self.gate_kills = 0

    @property
    def level(self):
        return bisect_right(thresholds, self.xp)

    def fight(self, enemy):
        level = self.level
        assert level <= 15, "Highlands model only"
        gap = enemy - level
        zero = 5 if level <= 7 else 6 if level <= 9 else 7 if level <= 11 else 8
        scale = 1 + gap / zero if gap < 0 else min(1.2, 1 + .05 * gap)
        if level > 5 and enemy <= level - 5 - level // 10:
            scale = 0
        base = round((45 + 5 * level) * scale)
        earned = round(base * (1 + .1 * (self.size - 1)) / self.size)
        self.xp += earned
        self.combat += earned
        self.kills += 1

    def turn(self, quest):
        assert self.level >= quest["minimumLevel"], quest["displayName"]
        reward = quest["rewards"]
        percent = max(10, 100 - 20 * max(0, self.level - quest["questLevel"] - 5))
        self.xp += round(reward["experience"] * percent / 100)
        self.copper += reward["moneyCopper"]

    def oathfire(self, rng):
        def turn(name):
            self.turn(quests[name])

        def hunt(level, need, probability, minimum=0):
            totals = [0] * self.size
            count = 0
            while min(totals) < need or count < minimum:
                self.fight(level)
                count += 1
                for i in range(self.size):
                    totals[i] += rng.random() < probability
            return count

        # Keep wolf meat from the opening circuit, then finish both wolf quests.
        wolves = hunt(2, 5, pelt)
        for name in ("Scraps for the Stores", "Stones That Remember",
                     "Hammer the Line", "Words for the Warchief"):
            turn(name)
        for _ in range(6):
            self.fight(3)
        turn("Bristleback Pressure")
        hunt(3, 3, charm)
        turn("Charms of Challenge")
        while self.level < 3:
            self.fight(3)
            self.gate_kills += 1
        stock = [0] * self.size
        count = 0
        while count < wolves + 6 or min(stock) < 6:
            if count >= wolves:
                self.fight(2)
            count += 1
            for i in range(self.size):
                if rng.random() < meat:
                    stock[i] += rng.randint(1, 2)
        turn("Wolves at the Palisade")
        turn("Meat for the Weaponmaster")
        for _ in range(quests["Break the First Wave"]["objectives"][0]["requiredCount"]):
            self.fight(4)
        turn("Break the First Wave")
        while self.level < 4:
            self.fight(4)
            self.gate_kills += 1
        turn("A Turn of the Blades")
        self.fight(4)
        turn("The Horn That Calls")
        turn("Plans Behind the Tusks")
        turn("Find the Canyon Scout")
        hunt(5, 3, core, quests["Break the Ash Line"]["objectives"][0]["requiredCount"])
        turn("Cores in the Ash")
        turn("Break the Ash Line")
        turn("Cool the Vents")
        hunt(5, 3, tusk)
        turn("Trophies for Doubters")
        turn("Report to the Warchief")
        turn("Orders in the Ash")

    def trips(self, sides="", quiet=False):
        start = self.xp
        self.turn(redwater["road"])
        # Minimum contacts, or the same objectives plus 17 incidental encounters.
        fights = ("7777777777", "77777", "78888", "8888899999", "99XXX", "9999X", "99999XXXXX") if quiet else (
            "77777777777", "7777777", "7888888", "88888999998889", "88999XXX", "9999XXX", "8999999XXXXXX")
        extra = dict(b="77777", c="88888", e="99999", f="99999")
        returns = []
        for key, marks in zip("abcdefg", fights):
            if key in sides:
                marks += extra.get(key, "")
            main = 3 if key in "abcd" else 2
            jobs = [redwater[key + str(i)] for i in range(1, main + 1 + (key in sides))]
            required = sum(o["requiredCount"] for q in jobs for o in q["objectives"]
                           if o["objectiveType"] == 2)
            assert len(marks) >= required and (not quiet or len(marks) == required), key
            for mark in marks:
                self.fight(10 if mark == "X" else int(mark))
            for quest in jobs:
                # A level 6 visitor can turn in both hunts before picking up A Crooked Mile.
                if quest is redwater["a3"]:
                    while self.level < quest["minimumLevel"]:
                        self.fight(7)
                        self.gate_kills += 1
                self.turn(quest)
            returns.append(self.xp - start)
        return returns


if __name__ == "__main__":
    rng = random.Random(154)
    for size in (1, 2, 5):
        runs = [Route(size) for _ in range(1000)]
        for run in runs:
            run.oathfire(rng)
        print("Oathfire", size, "short of 7", sum(r.level < 7 for r in runs), "/ 1000")
        for field in ("xp", "combat", "kills", "gate_kills", "copper"):
            values = sorted(getattr(r, field) for r in runs)
            print(field, "P10 / P50 / P90", *(values[i] for i in (99, 499, 899)))
        for sides in ("quiet", "", "c", "bce", "abcdef"):
            run = Route(size, 7)
            options = {"quiet": True} if sides == "quiet" else {"sides": sides}
            steps = run.trips(**options)
            print("Redwater", size, sides or "main", "kills", run.kills, "copper", run.copper,
                  "XP by return", steps, "gap to 10", thresholds[9] - run.xp)
            # Carry the actual Oathfire XP through the introduction and first two hunts.
            ends = []
            extra_kills = []
            for opening in runs:
                route = Route(size)
                route.xp = opening.xp
                route.trips(**options)
                extra_kills.append(route.gate_kills)
                ends.append(route.xp - thresholds[9])
            print("  Extra kills before A Crooked Mile:", sum(n > 0 for n in extra_kills),
                  "runs, maximum", max(extra_kills))
            print("  With carry, median surplus", sorted(ends)[499],
                  "reached 10", sum(x >= 0 for x in ends), "/ 1000")
