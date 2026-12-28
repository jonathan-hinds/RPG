"""Compare incoming damage against both the old and current player growth. Python 3.9+ and PyYAML.

Equal-level, constant melee contact for [0,15) seconds. No player actions or
regeneration. This is a paper estimate to compare builds, not an AI simulation.
Run python Tools/HighlandsPressure.py from any working directory.
"""
import csv
from functools import lru_cache
from pathlib import Path
import sys

import yaml

PROJECT = Path(__file__).resolve().parents[1]
CONFIG = PROJECT / "Assets/_Project/Configs"
WINDOW = 15


@lru_cache(None)
def asset(name):
    text = (CONFIG / (name + ".asset")).read_text(encoding="utf-8-sig")
    return yaml.load(text.split("MonoBehaviour:", 1)[1],
                     Loader=getattr(yaml, "CSafeLoader", yaml.SafeLoader))


def incoming_attacks(row):
    """Reserve cast time. Restart the enemy swing after each cast."""
    speed = float(row["swingSeconds"])
    swings = 0
    spells = 0
    incoming_magic = 0
    incoming_physical = 0
    skills = set(row["skills"].split(" / ")) - {"Auto_Attack"}
    if skills == {"Trog_Lightning_Bolt"}:
        bolt = asset("Abilities/Trog_Lightning_Bolt")
        effect = bolt["effects"][0]
        damage = round(effect["flatAmount"] + float(row["base_spellPower"]) * effect["coefficient"])
        spell_crit = .05 + float(row["base_intellect"]) / 6000
        available = int(row["mana"]) // bolt["manaCost"]
        start = 0
        while start < WINDOW and available:
            release = start + bolt["castTimeSeconds"]
            if release >= WINDOW:
                break
            spells += 1
            available -= 1
            incoming_magic += damage * (1 + spell_crit)
            start = release + bolt["cooldownSeconds"] if available else WINDOW
            first_swing = release + speed
            while first_swing < min(start, WINDOW):
                swings += 1
                first_swing += speed
    else:
        swings = int((WINDOW - .0001) / speed)
        if skills == {"BristlebackInvader_Thunderclap"}:
            clap = asset("Abilities/BristlebackInvader_Thunderclap")
            effect = clap["effects"][0]
            spells = int((WINDOW - .0001) / clap["cooldownSeconds"]) + 1
            incoming_physical = spells * round(effect["flatAmount"] + int(row["ap"]) * effect["coefficient"])
        elif skills:
            raise ValueError("Price the new special before comparing " + row["definition"])
    return swings, spells, incoming_physical, incoming_magic


def pressure(row):
    level = int(row["level"])
    swings, specials, physical, magic = incoming_attacks(row)
    result = dict(population=row["population"], definition=row["definition"], level=level, spawns=row["spawns"],
                  swings=swings, specials=specials)
    crit = .05 + int(row["base_agility"]) / 2000
    average = (float(row["rawMin"]) + float(row["rawMax"])) / 2
    for job in ("Warrior", "Shaman", "Mage"):
        hero = asset(f"Characters/Orc_{job}")
        growth = asset(f"Progression/{job}_Level_Progression")
        overrides = {r["level"]: r["statGains"] for r in growth["levelOverrides"] if r["overrideStatGains"]}
        default = growth["defaultStatGainsPerLevel"]
        gains = [overrides.get(l, default) for l in range(2, level + 1)]

        def value(stat):
            return hero["baseStats"][stat] + sum(gain[stat] for gain in gains)

        # Protocol 47 threadbare set, with Recruit's Buckler on the two shield users.
        shield = job != "Mage"
        armor = value("armor") + value("agility") * 2 + 19 + (18 if shield else 0)
        old_hp = hero["maxHealth"] + (level - 1) * default["stamina"] * 10
        hp = hero["maxHealth"] + sum(gain["stamina"] for gain in gains) * 10
        result[job + "PreviousHp"] = old_hp
        result[job + "Hp"] = hp
        spirit = value("spirit")
        per_point = {"Warrior": .35, "Shaman": .14, "Mage": .07}[job]
        result[job + "RecoveryPerSecond"] = round(min(8, spirit) * .35 + max(0, spirit - 8) * per_point, 2)
        taken = 1 - min(.75, armor / (400 + 85 * level + armor))
        contact = .95 * (1 - .03 - value("agility") / 2000)
        expected_block = .05 * (1 + value("strength") // 20) if shield else 0
        melee = swings * contact * (average * (1 + crit) * taken - expected_block)
        total = melee + physical * taken + magic
        result[job + "PreviousPctHp"] = round(100 * total / old_hp, 1)
        result[job + "Damage"] = round(total, 1)
        result[job + "PctHp"] = round(100 * total / hp, 1)
    return result


if __name__ == "__main__":
    with (PROJECT / "Docs/Highlands-regional-combat.csv").open(encoding="utf-8") as source:
        rows = [pressure(r) for r in csv.DictReader(source) if int(r["experienceReward"])]
    writer = csv.DictWriter(sys.stdout, fieldnames=rows[0], lineterminator="\n")
    writer.writeheader()
    writer.writerows(rows)
