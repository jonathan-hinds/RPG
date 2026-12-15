"""SQLite online backup, integrity check, atomic publication, bounded retention."""
import datetime
import os
from contextlib import closing
from pathlib import Path
import sqlite3


def create_backup(source, destination):
    source, destination = Path(source), Path(destination)
    if not source.exists():
        return
    stamp = datetime.datetime.now(datetime.timezone.utc).strftime("%Y%m%dT%H%M%SZ")
    temporary = destination / (stamp + ".sqlite.tmp")
    final = destination / (stamp + ".sqlite")
    with closing(sqlite3.connect(f"file:{source}?mode=ro", uri=True)) as original:
        with closing(sqlite3.connect(temporary)) as backup:
            original.backup(backup)
            # Publish a closed, self-contained database, never an open WAL set.
            backup.execute("PRAGMA journal_mode=DELETE")
            if backup.execute("PRAGMA integrity_check").fetchone()[0] != "ok":
                raise RuntimeError("Backup integrity check failed")
    os.chmod(temporary, 0o600)
    with temporary.open("r+b") as handle:
        os.fsync(handle.fileno())
    temporary.replace(final)
    for old in sorted(destination.glob("*.sqlite"))[:-14]:
        old.unlink()
    print("Application backup created and verified:", final.name)
    return final


def main():
    create_backup("/var/lib/rpg-clone/realm-v1-test.sqlite", "/var/backups/rpg-clone")


if __name__ == "__main__":
    main()
