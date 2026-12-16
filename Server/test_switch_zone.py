import json
import sqlite3
import tempfile
from pathlib import Path
import unittest
from contextlib import closing

from realm_store import RealmStore
from switch_zone import HIGHLANDS, VALLEY, ZERO, switch


class ZoneSwitchTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.path = Path(tmp.name) / "test.sqlite"
        self.store = RealmStore(self.path)
        self.character = dict(accountId="account", characterId="a", characterName="Sample",
                              sceneName=VALLEY, position=dict(x=-61, y=12, z=5),
                              rotationEuler=dict(x=0, y=120, z=0), level=3, activeQuests=[{"id":"a"}])
        self.store.import_roster("account", {"characters":[self.character]})

    def current(self):
        return self.store.roster("account")["characters"][0]

    def test_round_trip(self):
        self.assertEqual(switch(self.path, "highlands"), (1, 0))
        new = self.current()
        self.assertEqual(new, dict(self.character, sceneName=HIGHLANDS, position=ZERO, rotationEuler=ZERO))
        new.update(position=dict(x=1000, y=11, z=1234), level=4)
        with closing(sqlite3.connect(self.path)) as db, db:
            db.execute("UPDATE characters SET state=?", (json.dumps(new),))
        self.assertEqual(switch(self.path, "valley"), (1, 1))
        self.assertEqual(self.current(), dict(self.character, level=4))
        self.assertEqual(switch(self.path, "highlands"), (1, 1))
        self.assertEqual(switch(self.path, "highlands"), (0, 0))
        self.assertEqual(self.current(), new)

    def test_invalid_scene_aborts_all(self):
        with closing(sqlite3.connect(self.path)) as db, db:
            db.execute("INSERT INTO characters(id,account,name,state) VALUES(?,?,?,?)",
                       ("b", "other", "Other", json.dumps(dict(characterId="b", sceneName="unknown"))))
        with self.assertRaises(ValueError):
            switch(self.path, "highlands")
        self.assertEqual(self.current(), self.character)

    def test_new_character_without_valley_bookmark(self):
        with closing(sqlite3.connect(self.path)) as db, db:
            db.execute("UPDATE characters SET state=?", (json.dumps(dict(self.character, sceneName=HIGHLANDS)),))
        self.assertEqual(switch(self.path, "valley"), (1, 0))
        self.assertEqual(self.current()["position"], ZERO)

