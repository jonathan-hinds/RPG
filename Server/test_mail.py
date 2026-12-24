import tempfile
import time
import unittest
import uuid
from pathlib import Path

from realm_api import RealmApplication
from realm_store import RealmStore, RealmError


class MailTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.store = RealmStore(Path(tmp.name) / "mail.sqlite")
        self.addCleanup(self.store.close)
        for account, names in [("one", ["Tor", "Alt"]), ("two", ["Rina", "Rio", "Rig", "Ria", "Maris", "Aria"])]:
            self.store.import_roster(account, dict(characters=[
                dict(accountId=account, characterName=n, characterId=n.lower(), copper=5000) for n in names]))
        self.a = self.join("one", "tor")

    def join(self, account, cid):
        return self.store.consume(self.store.ticket(account, cid)["ticket"])

    def ask(self, actor, kind="list", **kwargs):
        return self.store.mail(dict(lease=actor["lease"], kind=kind, page=0, **kwargs))

    def send(self, to="rina", cod=0, copper=5):
        dest = self.ask(self.a, "send", name=to)["destination"]
        self.a["characterData"]["copper"] -= 60 + copper
        return dict(kind="send", destination=dest, parcel=dict(
            sender=to, subject="A gift", body="Safe travels.", cod=cod, copper=copper,
            stacks=[dict(item="glimmer_dust", quantity=3), dict(item="boots~v~speed", quantity=1)]))

    def save(self, actor, op):
        actor["mail"] = op
        request = dict(checkpointId=uuid.uuid4().hex, actors=[actor])
        result = self.store.checkpoint(request)
        self.store.checkpoint(request)
        actor["revision"] += 1
        return result

    def test_offline_alt_restart_atomic_send(self):
        op = self.send("ALT")
        self.a["revision"] = 9
        with self.assertRaises(RealmError):
            self.save(self.a, op)
        self.assertEqual(self.store.roster("one")["characters"][0]["copper"], 5000)
        self.a["revision"] = 0
        self.save(self.a, op)
        self.store.close()
        self.store = RealmStore(self.store.path)
        self.addCleanup(self.store.close)
        alt = self.join("one", "alt")
        letters = self.ask(alt)["letters"]
        self.assertEqual(len(letters), 1)
        msg = letters[0]
        self.assertEqual(msg["stacks"][1]["item"], "boots~v~speed")
        self.assertEqual(msg["body"], "Safe travels.")
        self.assertEqual(self.save(alt, None), [msg["id"]])
        self.ask(alt, "read", id=msg["id"])
        self.assertEqual(self.save(alt, None), [""])
        self.assertEqual(self.store.roster("one")["characters"][0]["copper"], 4935)

    def test_exact_and_indexed_suggestions(self):
        matches = self.ask(self.a, "names", name="ri")["names"]
        self.assertEqual(matches, ["Ria", "Rig", "Rina", "Rio", "Aria"])
        self.assertEqual(self.ask(self.a, "names", name="%")["names"], [])
        with self.assertRaisesRegex(RealmError, "No such player"):
            self.send("Ri")
        with self.assertRaises(RealmError):
            self.send("Tor")

    def test_private_single_claim_and_delete(self):
        self.save(self.a, self.send())
        b = self.join("two", "rina")
        mid = self.ask(b)["letters"][0]["id"]
        with self.assertRaises(RealmError):
            self.ask(self.a, "take", id=mid)
        with self.assertRaises(RealmError):
            self.ask(b, "delete", id=mid)
        self.assertEqual(self.ask(b, "take", id=mid)["parcel"]["copper"], 5)
        op = dict(kind="take", id=mid, index=-1)
        b["characterData"]["copper"] += 5
        self.save(b, op)
        with self.assertRaises(RealmError):
            self.save(b, op)
        msg = self.ask(b)["letters"][0]
        self.assertTrue(msg["opened"])
        self.assertEqual(msg["stacks"], [])
        self.ask(b, "delete", id=msg["id"])
        self.assertFalse(self.ask(b)["letters"])

    def test_cod_paid_only_once_after_partial_take(self):
        self.save(self.a, self.send(cod=300, copper=0))
        b = self.join("two", "rina")
        mid = self.ask(b)["letters"][0]["id"]
        b["characterData"]["copper"] -= 300
        self.save(b, dict(kind="take", id=mid, index=1))
        with self.assertRaises(RealmError):
            self.ask(b, "take", id=mid)
        msg = self.ask(b)["letters"][0]
        self.assertEqual(msg["cod"], 0)
        self.assertEqual(len(msg["stacks"]), 1)
        self.save(b, dict(kind="take", id=msg["id"], index=-1))
        self.assertEqual([m["copper"] for m in self.ask(self.a)["letters"]], [300])

    def test_return_and_expiry(self):
        self.save(self.a, self.send())
        b = self.join("two", "rina")
        self.ask(b, "return", id=self.ask(b)["letters"][0]["id"])
        with self.assertRaises(RealmError):
            self.ask(self.a, "return", id=self.ask(self.a)["letters"][0]["id"])
        self.save(self.a, self.send(cod=100, copper=0))
        with self.store.connect() as db:
            db.execute("UPDATE mail SET expires=? WHERE recipient='rina'", (time.time() - 150,))
        self.save(b, None)
        self.assertEqual(self.ask(b)["letters"], [])
        self.assertEqual(len(self.ask(self.a)["letters"]), 2)

    def test_no_public_or_expired_lease_access(self):
        app = RealmApplication(self.store, "secret", {}, tokens=object())
        with self.assertRaises(RealmError):
            app.route("POST", "/internal/mail", {}, dict(lease=self.a["lease"], kind="list"))
        self.store.release(self.a["lease"])
        with self.assertRaises(RealmError):
            self.ask(self.a)

    def test_name_reader_does_not_need_the_write_lock(self):
        from concurrent.futures import ThreadPoolExecutor
        with self.store.connect() as writer, ThreadPoolExecutor(2) as readers:
            writer.execute("UPDATE characters SET revision=revision WHERE id='tor'")
            tasks = [readers.submit(self.ask, self.a, "names", name="ri") for _ in range(10)]
            self.assertTrue(all(len(f.result(timeout=2)["names"]) == 5 for f in tasks))
        with self.store.mail_reader() as db:
            self.assertEqual(1, db.execute("PRAGMA query_only").fetchone()[0])

    def test_existing_roster_index_backfill_and_legacy_checkpoint(self):
        # Recreate the schema before mail was installed, with characters already present.
        with self.store.connect() as db:
            db.execute("DROP TRIGGER add_mail_name")
            db.execute("DROP TRIGGER remove_mail_name")
            db.execute("DROP TABLE mail_names")
        self.store.close()
        self.store = RealmStore(self.store.path)
        self.addCleanup(self.store.close)
        self.a = self.join("one", "tor")
        self.assertIn("Maris", self.ask(self.a, "names", name="ris")["names"])
        self.assertEqual(self.save(self.a, {"kind": ""}), [""])

    def test_pages_and_non_item_letter(self):
        for i in range(8):
            op = dict(kind="send", destination="rina", parcel=dict(
                sender="Rina", subject=str(i), body="Hello!", cod=0, copper=0, stacks=[]))
            self.a["characterData"]["copper"] -= 30
            self.save(self.a, op)
        b = self.join("two", "rina")
        page = self.ask(b)
        self.assertTrue(page["more"])
        self.assertEqual(len(page["letters"]), 7)
        last = self.store.mail(dict(lease=b["lease"], kind="list", page=1))
        self.assertFalse(last["more"])
        self.assertEqual(len(last["letters"]), 1)
        self.assertEqual(last["letters"][0]["body"], "Hello!")

    def test_deleted_recipient_refund(self):
        op = self.send()
        self.store.edit_roster("two", {"characters":[]}, {})
        self.save(self.a, op)
        msg = self.ask(self.a)["letters"][0]
        self.assertEqual(msg["sender"], "Postmaster")
        self.assertEqual(msg["copper"], 65)
        self.assertEqual(len(msg["stacks"]), 2)
