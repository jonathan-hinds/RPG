import sqlite3
import tempfile
import unittest
from contextlib import closing
from pathlib import Path

from backup_realm import create_backup


class BackupTests(unittest.TestCase):
    def test_live_wal_backup_opens_independently_and_keeps_committed_state(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            snapshots = root / "backups"
            snapshots.mkdir()
            with closing(sqlite3.connect(root / "live.sqlite")) as live:
                live.execute("PRAGMA journal_mode=WAL")
                live.execute("CREATE TABLE characters (name TEXT, gold INTEGER)")
                live.execute("INSERT INTO characters VALUES ('First', 27)")
                live.commit()
                snapshot = create_backup(root / "live.sqlite", snapshots)
                live.execute("UPDATE characters SET gold=99")
                live.commit()
                self.assertEqual(list(snapshots.iterdir()), [snapshot])
                # Open the published filename while the original WAL writer is live.
                with closing(sqlite3.connect(f"file:{snapshot}?mode=ro", uri=True)) as restored:
                    self.assertEqual(restored.execute("PRAGMA integrity_check").fetchone()[0], "ok")
                    self.assertEqual(restored.execute("SELECT name,gold FROM characters").fetchall(), [("First", 27)])
                    self.assertEqual(restored.execute("PRAGMA journal_mode").fetchone()[0], "delete")


if __name__ == "__main__":
    unittest.main()
