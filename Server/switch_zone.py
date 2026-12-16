"""Offline switch between the two starting zones. Stop both services first."""
from contextlib import closing
import json
from pathlib import Path
import sqlite3
import sys

VALLEY = "OrcishStarterValley"
HIGHLANDS = "Experimental_ClassicInspiredWorld"
ZONES = {"valley": VALLEY, "highlands": HIGHLANDS}
ZERO = dict(x=0, y=0, z=0)


def switch(path, destination):
    target = ZONES[destination]
    moved = restored = 0
    with closing(sqlite3.connect(Path(path).resolve().as_uri() + "?mode=rw", uri=True)) as db:
        db.execute("PRAGMA foreign_keys=ON")
        db.execute("PRAGMA synchronous=FULL")
        with db:
            db.execute("BEGIN IMMEDIATE")
            db.execute("""CREATE TABLE IF NOT EXISTS realm_locations(
                character TEXT NOT NULL REFERENCES characters(id) ON DELETE CASCADE,
                scene TEXT NOT NULL, position TEXT NOT NULL, rotation TEXT NOT NULL,
                PRIMARY KEY(character, scene))""")
            for cid, encoded in db.execute("SELECT id,state FROM characters").fetchall():
                state = json.loads(encoded)
                source = state.get("sceneName") or VALLEY
                if source not in ZONES.values() or state.get("characterId") != cid:
                    raise ValueError("Unexpected character location or identity. No changes applied.")
                if source == target:
                    continue
                db.execute("""INSERT OR REPLACE INTO realm_locations VALUES(?,?,?,?)""",
                           (cid, source, json.dumps(state.get("position") or ZERO),
                            json.dumps(state.get("rotationEuler") or ZERO)))
                previous = db.execute("""SELECT position,rotation FROM realm_locations
                    WHERE character=? AND scene=?""", (cid, target)).fetchone()
                # Unity's zero position requests the active scene's player spawn.
                state["position"], state["rotationEuler"] = (
                    tuple(map(json.loads, previous)) if previous else (ZERO, ZERO))
                state["sceneName"] = target
                db.execute("UPDATE characters SET state=?,revision=revision+1 WHERE id=?",
                           (json.dumps(state, allow_nan=False), cid))
                moved += 1
                restored += int(previous is not None)
            if db.execute("PRAGMA integrity_check").fetchall() != [("ok",)]:
                raise RuntimeError("SQLite integrity error")
    return moved, restored


if __name__ == "__main__":
    print("Moved, restored from bookmark:", switch(sys.argv[1], sys.argv[2]))
