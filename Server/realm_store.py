"""Durable realm data. Only the simulation may write existing gameplay state.

The legacy Cloud Save roster is read once, never overwritten. This makes the
dedicated realm and its rollback independent of the old client's save format.
"""
import contextlib
import copy
import hashlib
import json
import re
import secrets
import sqlite3
import threading
import time

import realm_mail


class RealmError(Exception):
    def __init__(self, message, status=400):
        super().__init__(message)
        self.status = status


class RealmStore:
    def __init__(self, path):
        self.path = str(path)
        self._mail_lock = threading.Lock()
        self._mail_reader = None
        with self.connect() as db:
            db.executescript("""
                PRAGMA journal_mode=WAL;
                CREATE TABLE IF NOT EXISTS accounts (
                    account TEXT PRIMARY KEY, imported_at REAL NOT NULL,
                    original_roster TEXT NOT NULL);
                CREATE TABLE IF NOT EXISTS characters (
                    id TEXT PRIMARY KEY, account TEXT NOT NULL,
                    name TEXT NOT NULL UNIQUE COLLATE NOCASE,
                    state TEXT NOT NULL, revision INTEGER NOT NULL DEFAULT 0);
                CREATE TABLE IF NOT EXISTS checkpoints (
                    id TEXT PRIMARY KEY, created_at REAL NOT NULL);
                CREATE TABLE IF NOT EXISTS tickets (
                    hash TEXT PRIMARY KEY, account TEXT NOT NULL,
                    character TEXT NOT NULL, expires REAL NOT NULL);
                CREATE TABLE IF NOT EXISTS leases (
                    account TEXT PRIMARY KEY, character TEXT NOT NULL UNIQUE,
                    lease TEXT NOT NULL UNIQUE, expires REAL NOT NULL);
            """)
            realm_mail.initialize(db)
            # Simulation never survives an API restart: old leases must not
            # authorize a second server instance to write stale state.
            db.execute("DELETE FROM leases")
            db.execute("DELETE FROM tickets")

    @contextlib.contextmanager
    def mail_reader(self):
        # The HTTP server uses short-lived request threads. Reuse one read-only
        # handle across them, never a writer. Release its WAL snapshot per query.
        if not self._mail_lock.acquire(timeout=.25):
            raise RealmError("The post is busy. Try again.", 503)
        try:
            if self._mail_reader is None:
                db = sqlite3.connect(self.path, timeout=.25, isolation_level=None, check_same_thread=False)
                db.row_factory = sqlite3.Row
                db.execute("PRAGMA query_only=ON")
                self._mail_reader = db
            db = self._mail_reader
            db.execute("BEGIN")
            try:
                yield db
            finally:
                db.rollback()
        finally:
            self._mail_lock.release()

    def close(self):
        with self._mail_lock:
            if self._mail_reader is not None:
                self._mail_reader.close()
                self._mail_reader = None

    @contextlib.contextmanager
    def connect(self):
        db = sqlite3.connect(self.path, timeout=10, isolation_level=None)
        db.row_factory = sqlite3.Row
        db.execute("PRAGMA synchronous=FULL")
        db.execute("PRAGMA foreign_keys=ON")
        try:
            db.execute("BEGIN IMMEDIATE")
            yield db
            db.commit()
        except BaseException:
            db.rollback()
            raise
        finally:
            db.close()

    def is_imported(self, account):
        with self.connect() as db:
            return db.execute("SELECT 1 FROM accounts WHERE account=?", (account,)).fetchone() is not None

    def import_roster(self, account, roster):
        characters = roster.get("characters", [])
        if not isinstance(characters, list) or len(characters) > 100:
            raise RealmError("Invalid legacy roster")
        with self.connect() as db:
            if db.execute("SELECT 1 FROM accounts WHERE account=?", (account,)).fetchone():
                return
            for source in characters:
                if not isinstance(source, dict) or source.get("accountId") != account:
                    continue
                state = copy.deepcopy(source)
                character = state.get("characterId", "")
                name = state.get("characterName", "")
                if not re.fullmatch(r"[A-Za-z0-9_-]{1,64}", character) or not name:
                    raise RealmError("Legacy character identity is invalid")
                # Never silently discard a colliding character. An explicit
                # rename/migration is preferable to losing the existing save.
                try:
                    db.execute("INSERT INTO characters(id,account,name,state) VALUES(?,?,?,?)",
                               (character, account, name, json.dumps(state)))
                except sqlite3.IntegrityError as exc:
                    raise RealmError("Legacy character identity/name conflict; migration requires a rename", 409) from exc
            db.execute("INSERT INTO accounts VALUES(?,?,?)", (account, time.time(), json.dumps(roster)))

    def roster(self, account):
        with self.connect() as db:
            rows = db.execute("SELECT state FROM characters WHERE account=? ORDER BY rowid", (account,))
            return {"characters": [json.loads(row["state"]) for row in rows]}

    def edit_roster(self, account, requested, templates):
        desired = requested.get("characters", [])
        if not isinstance(desired, list) or len(desired) > 10:
            raise RealmError("A roster may contain up to ten characters")
        ids = [c.get("characterId") for c in desired if isinstance(c, dict)]
        if len(ids) != len(desired) or len(set(ids)) != len(ids):
            raise RealmError("Invalid character list")
        with self.connect() as db:
            if db.execute("SELECT 1 FROM leases WHERE account=? AND expires>?", (account, time.time())).fetchone():
                raise RealmError("Leave the world before editing the roster", 409)
            existing = {r["id"]: r for r in db.execute("SELECT * FROM characters WHERE account=?", (account,))}
            for character in desired:
                cid = character["characterId"]
                if cid in existing:
                    # Existing progress is always the canonical server copy.
                    continue
                if not isinstance(cid, str) or not re.fullmatch(r"[a-f0-9]{32}", cid):
                    raise RealmError("Invalid new character ID")
                name = str(character.get("characterName", "")).strip()
                if not re.fullmatch(r"[A-Za-z][A-Za-z'-]{1,19}", name):
                    raise RealmError("Character name must contain 2–20 letters")
                key = f'{character.get("race")}:{character.get("characterClass")}'
                if key not in templates:
                    raise RealmError("Unsupported character archetype")
                state = copy.deepcopy(templates[key])
                state.update(characterId=cid, accountId=account, characterName=name, normalizedCharacterName=name.lower())
                for field in ("headStyleId", "faceId", "hairstyleId", "hairColorId"):
                    value = str(character.get(field, ""))
                    if not re.fullmatch(r"[A-Za-z0-9_-]{1,64}", value):
                        raise RealmError("Invalid character appearance")
                    state[field] = value
                try:
                    db.execute("INSERT INTO characters(id,account,name,state) VALUES(?,?,?,?)", (cid, account, name, json.dumps(state)))
                except sqlite3.IntegrityError as exc:
                    raise RealmError("Character name or ID already exists", 409) from exc
            for cid in existing.keys() - set(ids):
                if db.execute("SELECT 1 FROM mail WHERE recipient=? OR (sender=? AND final=0 AND "
                              "(copper>0 OR stacks<>'[]')) LIMIT 1", (cid, cid)).fetchone():
                    raise RealmError("Clear your mailbox and outstanding parcels before deleting this character.", 409)
                db.execute("DELETE FROM characters WHERE id=? AND account=?", (cid, account))

    def ticket(self, account, character):
        value = secrets.token_urlsafe(32)
        now = time.time()
        with self.connect() as db:
            if not db.execute("SELECT 1 FROM characters WHERE id=? AND account=?", (character, account)).fetchone():
                raise RealmError("Character does not belong to this account", 403)
            if db.execute("SELECT 1 FROM leases WHERE account=? AND expires>?", (account, now)).fetchone():
                raise RealmError("This account is already in the world", 409)
            db.execute("DELETE FROM tickets WHERE account=? OR expires<?", (account, now))
            db.execute("INSERT INTO tickets VALUES(?,?,?,?)", (self.digest(value), account, character, now + 30))
        return {"ticket": value}

    def consume(self, ticket):
        now = time.time()
        with self.connect() as db:
            row = db.execute("SELECT * FROM tickets WHERE hash=? AND expires>?", (self.digest(ticket), now)).fetchone()
            if row is None:
                raise RealmError("Join ticket expired or already used", 403)
            if db.execute("SELECT 1 FROM leases WHERE account=? AND expires>?", (row["account"], now)).fetchone():
                raise RealmError("Account already connected", 409)
            db.execute("DELETE FROM leases WHERE account=?", (row["account"],))
            db.execute("DELETE FROM tickets WHERE hash=?", (row["hash"],))
            lease = secrets.token_urlsafe(32)
            db.execute("INSERT INTO leases VALUES(?,?,?,?)", (row["account"], row["character"], lease, now + 60))
            character = db.execute("SELECT state,revision FROM characters WHERE id=?", (row["character"],)).fetchone()
            return {"lease": lease, "characterData": json.loads(character["state"]), "revision": character["revision"]}

    def mail(self, request):
        return realm_mail.lookup(self, request, RealmError)

    def checkpoint(self, request):
        checkpoint_id = request.get("checkpointId", "")
        actors = request.get("actors", [])
        if not checkpoint_id or len(checkpoint_id) > 64 or not isinstance(actors, list) or len(actors) > 32:
            raise RealmError("Invalid checkpoint")
        now = time.time()
        with self.connect() as db:
            if db.execute("SELECT 1 FROM checkpoints WHERE id=?", (checkpoint_id,)).fetchone():
                return
            seen = set()
            for actor in actors:
                state = actor["characterData"]
                cid = state["characterId"]
                if cid in seen:
                    raise RealmError("Duplicate actor in checkpoint")
                seen.add(cid)
                lease = db.execute("SELECT * FROM leases WHERE lease=? AND character=? AND expires>?", (actor["lease"], cid, now)).fetchone()
                if lease is None or lease["account"] != state["accountId"]:
                    raise RealmError("Simulation lease expired", 409)
                row = db.execute("SELECT revision,state FROM characters WHERE id=?", (cid,)).fetchone()
                previous = json.loads(row["state"])
                if actor["revision"] != row["revision"]:
                    raise RealmError("Stale simulation checkpoint", 409)
                for key in ("characterName", "normalizedCharacterName", "race", "characterClass"):
                    if state.get(key) != previous.get(key):
                        raise RealmError("Canonical character identity changed", 409)
                if (actor.get("mail") or {}).get("kind"):
                    realm_mail.commit(db, state, actor["mail"], now, RealmError)
                db.execute("UPDATE characters SET state=?, revision=revision+1 WHERE id=?", (json.dumps(state), cid))
                db.execute("UPDATE leases SET expires=? WHERE lease=?", (now + 60, actor["lease"]))
            db.execute("INSERT INTO checkpoints VALUES(?,?)", (checkpoint_id, now))
            db.execute("DELETE FROM checkpoints WHERE created_at<?", (now - 86400,))
            realm_mail.expire(db, now)
            return [realm_mail.status(db, a["characterData"]["characterId"], now) for a in actors]

    def release(self, lease):
        with self.connect() as db:
            db.execute("DELETE FROM leases WHERE lease=?", (lease,))

    @staticmethod
    def digest(value):
        return hashlib.sha256(value.encode("ascii")).hexdigest()
