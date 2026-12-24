"""Mail lives outside character JSON. Only the lease-holding simulation can
move valuables, in the same transaction as its inventory/wallet checkpoint.
"""
import json
import re
import secrets
import time

DAY = 86400
PAGE = 7

SCHEMA = """
CREATE TABLE IF NOT EXISTS mail (
    id TEXT PRIMARY KEY, recipient TEXT NOT NULL, sender TEXT NOT NULL,
    author TEXT NOT NULL, subject TEXT NOT NULL, body TEXT NOT NULL,
    stacks TEXT NOT NULL, copper INTEGER NOT NULL, cod INTEGER NOT NULL,
    final INTEGER NOT NULL, opened INTEGER NOT NULL, sent REAL NOT NULL, expires REAL NOT NULL);
CREATE INDEX IF NOT EXISTS inbox ON mail(recipient, sent DESC, id);
CREATE INDEX IF NOT EXISTS unread ON mail(recipient, opened, expires);
CREATE INDEX IF NOT EXISTS outbox ON mail(sender);
CREATE INDEX IF NOT EXISTS expiration ON mail(expires);
CREATE TABLE IF NOT EXISTS mail_names (
    suffix TEXT NOT NULL COLLATE NOCASE, id TEXT NOT NULL, PRIMARY KEY(suffix,id));
CREATE INDEX IF NOT EXISTS names_by_id ON mail_names(id);
CREATE TRIGGER IF NOT EXISTS remove_mail_name AFTER DELETE ON characters
BEGIN DELETE FROM mail_names WHERE id=old.id; END;
CREATE TRIGGER IF NOT EXISTS add_mail_name AFTER INSERT ON characters
BEGIN
  INSERT OR IGNORE INTO mail_names
  WITH RECURSIVE parts(x) AS (VALUES(new.name) UNION ALL SELECT substr(x,2) FROM parts WHERE length(x)>1)
  SELECT x,new.id FROM parts;
END;
"""


def initialize(db):
    needs_index = not db.execute("SELECT 1 FROM sqlite_master WHERE name='mail_names'").fetchone()
    db.executescript(SCHEMA)
    if needs_index or db.execute("SELECT 1 FROM characters c WHERE NOT EXISTS "
                                 "(SELECT 1 FROM mail_names n WHERE n.id=c.id) LIMIT 1").fetchone():
        db.execute("BEGIN IMMEDIATE")
        for cid, name in db.execute("SELECT id,name FROM characters"):
            db.executemany("INSERT OR IGNORE INTO mail_names VALUES(?,?)",
                           ((name[i:], cid) for i in range(len(name))))


def suggestions(db, cid, term):
    if not re.fullmatch("[A-Za-z'-]{1,20}", term):
        return []
    # Two bounded index walks. The suffix index supports infix searches without
    # LIKE '%text%' or sorting the realm's entire character directory.
    result = []
    for sql in ("SELECT name FROM characters WHERE name LIKE ? AND id<>? ORDER BY name LIMIT 5",
                "SELECT c.name FROM mail_names n JOIN characters c ON c.id=n.id "
                "WHERE n.suffix LIKE ? AND n.id<>? ORDER BY n.suffix LIMIT 100"):
        for row in db.execute(sql, (term + "%", cid)):
            if row[0] not in result:
                result.append(row[0])
                if len(result) == 5:
                    return result
    return result


def status(db, cid, now):
    row = db.execute("SELECT id FROM mail WHERE recipient=? AND opened=0 AND expires>? "
                     "ORDER BY expires DESC LIMIT 1", (cid, now)).fetchone()
    return row[0] if row else ""


def letter(row, now):
    return dict(id=row["id"], sender=row["author"], subject=row["subject"], body=row["body"],
                stacks=json.loads(row["stacks"]), copper=row["copper"], cod=row["cod"],
                final=bool(row["final"]), opened=bool(row["opened"]), seconds=max(1, int(row["expires"] - now)))


def deliver(db, recipient, sender, author, subject, body, stacks, copper, cod, final, now):
    db.execute("INSERT INTO mail VALUES(?,?,?,?,?,?,?,?,?,?,0,?,?)",
               (secrets.token_hex(16), recipient, sender, author, subject, body, stacks, copper, cod,
                final, now, now + (3 if cod else 30) * DAY))


def bounce(db, row, now):
    if db.execute("SELECT 1 FROM characters WHERE id=?", (row["sender"],)).fetchone():
        name = db.execute("SELECT name FROM characters WHERE id=?", (row["recipient"],)).fetchone()
        deliver(db, row["sender"], row["recipient"], name[0] if name else "Postmaster",
                "Returned: " + row["subject"], row["body"], row["stacks"], row["copper"], 0, True, now)


def expire(db, now):
    # A short grace covers an in-flight claim up to the lease deadline.
    for row in db.execute("SELECT * FROM mail WHERE expires<=? ORDER BY expires LIMIT 32", (now - 120,)).fetchall():
        if not row["final"] and (row["stacks"] != "[]" or row["copper"]):
            bounce(db, row, row["expires"])
        db.execute("DELETE FROM mail WHERE id=?", (row["id"],))


def lookup(store, request, error):
    kind = request["kind"]
    connection = store.mail_reader if kind in ("names", "send", "take", "list") else store.connect
    with connection() as db:
        now = time.time()
        owner = db.execute("SELECT character FROM leases WHERE lease=? AND expires>?",
                           (request["lease"], now)).fetchone()
        if not owner:
            raise error("Simulation lease expired", 403)
        cid = owner[0]
        term = request.get("name", "").strip()
        if kind == "names":
            return dict(names=suggestions(db, cid, term))
        if kind == "send":
            dest = db.execute("SELECT id FROM characters WHERE name=?", (term,)).fetchone()
            if not dest:
                raise error("No such player exists.")
            if dest[0] == cid:
                raise error("Choose another character.")
            return dict(destination=dest[0])
        if kind == "list":
            page = max(0, min(request["page"], 10000))
            rows = db.execute("SELECT * FROM mail WHERE recipient=? AND expires>? ORDER BY sent DESC,id "
                              "LIMIT ? OFFSET ?", (cid, now, PAGE + 1, page * PAGE)).fetchall()
            return dict(letters=[letter(r, now) for r in rows[:PAGE]], more=len(rows) > PAGE)
        row = db.execute("SELECT * FROM mail WHERE id=? AND recipient=? AND expires>?",
                         (request["id"], cid, now)).fetchone()
        if not row:
            raise error("That letter is no longer available.")
        if kind == "take":
            if not row["copper"] and row["stacks"] == "[]":
                raise error("Nothing left to collect.")
            return dict(parcel=letter(row, now))
        if kind == "read":
            db.execute("UPDATE mail SET opened=1 WHERE id=?", (row["id"],))
        elif kind == "return" and not row["final"]:
            if not db.execute("SELECT 1 FROM characters WHERE id=?", (row["sender"],)).fetchone():
                raise error("The sender no longer exists.")
            bounce(db, row, now)
            db.execute("DELETE FROM mail WHERE id=?", (row["id"],))
        elif kind == "delete" and not row["copper"] and row["stacks"] == "[]":
            db.execute("DELETE FROM mail WHERE id=?", (row["id"],))
        else:
            raise error("Collect or return the contents first.")
        return dict(ok=True)


def commit(db, state, operation, now, error):
    cid, author = state["characterId"], state["characterName"]
    if operation["kind"] == "send":
        dest = operation["destination"]
        msg = operation["parcel"]
        stacks = json.dumps(msg.get("stacks") or [])
        if not db.execute("SELECT 1 FROM characters WHERE id=? AND name=?", (dest, msg["sender"])).fetchone():
            # Roster deletion between exact lookup and checkpoint. Never redirect to a reused name.
            deliver(db, cid, dest, "Postmaster", "Undeliverable: " + msg["subject"], msg["body"],
                    stacks, msg["copper"] + 30 * max(1, len(msg.get("stacks") or [])), 0, True, now)
            return
        deliver(db, dest, cid, author, msg["subject"], msg["body"], stacks, msg["copper"], msg["cod"], False, now)
        return
    row = db.execute("SELECT * FROM mail WHERE recipient=? AND id=?", (cid, operation["id"])).fetchone()
    if not row or operation["kind"] != "take":
        raise error("Invalid mail transfer", 409)
    stacks, copper, index = json.loads(row["stacks"]), row["copper"], operation["index"]
    if index == -1 and (stacks or copper):
        stacks, copper = [], 0
    elif index == -2 and copper:
        copper = 0
    elif 0 <= index < len(stacks):
        stacks.pop(index)
    else:
        raise error("Already collected", 409)
    if row["cod"]:
        deliver(db, row["sender"], cid, author, "C.O.D.: " + row["subject"], "", "[]", row["cod"], 0, True, now)
    if not stacks and not copper and not row["body"]:
        db.execute("DELETE FROM mail WHERE id=?", (row["id"],))
    else:
        # Rotate the id so an old slot number cannot collect a different item after a partial take.
        db.execute("UPDATE mail SET id=?, stacks=?, copper=?, cod=0, opened=1, final=? WHERE id=?",
                   (secrets.token_hex(16) if stacks or copper else row["id"], json.dumps(stacks), copper,
                    row["final"] or bool(row["cod"]) or not (stacks or copper), row["id"]))
