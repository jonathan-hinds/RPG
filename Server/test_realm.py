import base64
import copy
import json
import tempfile
import time
import unittest
from pathlib import Path

from cryptography.hazmat.primitives import hashes
from cryptography.hazmat.primitives.asymmetric import padding, rsa

from realm_api import ISSUER, PROJECT, UnityTokens
from realm_store import RealmError, RealmStore


class StoreTests(unittest.TestCase):
    def setUp(self):
        self.directory = tempfile.TemporaryDirectory()
        self.store = RealmStore(Path(self.directory.name) / "realm.sqlite")
        self.first = dict(characterId="a" * 32, accountId="account1", characterName="First", normalizedCharacterName="first", race=0, characterClass=0, copper=10)
        self.second = dict(characterId="b" * 32, accountId="account2", characterName="Second", normalizedCharacterName="second", race=0, characterClass=0, copper=20)
        self.store.import_roster("account1", {"characters": [self.first]})
        self.store.import_roster("account2", {"characters": [self.second]})

    def tearDown(self):
        self.directory.cleanup()

    def admission(self, account, character):
        return self.store.consume(self.store.ticket(account, character)["ticket"])

    def test_dead_character_keeps_body_across_release_and_reconnect(self):
        point = dict(x=1420, y=46, z=918)
        for phase, position in [(1, point), (2, dict(x=1050, y=33, z=1080))]:
            actor = self.admission("account1", self.first["characterId"])
            state = actor["characterData"]
            death = dict(phase=phase, revision=phase, corpse=point, yaw=55,
                         secondsLeft=83 if phase == 1 else 0)
            state.update(currentHealth=0, position=position, death=death, deathSavedAt=1735040000000)
            self.store.checkpoint(dict(checkpointId=f"death-{phase}", actors=[actor]))
            self.store.release(actor["lease"])
            next_actor = self.admission("account1", self.first["characterId"])
            restored = next_actor["characterData"]
            self.assertEqual(0, restored["currentHealth"])
            self.assertEqual(position, restored["position"])
            self.assertEqual(death, restored["death"])
            self.assertEqual(state["deathSavedAt"], restored["deathSavedAt"])
            self.store.release(next_actor["lease"])

    def test_foreign_character_and_ticket_replay_are_rejected(self):
        with self.assertRaises(RealmError):
            self.store.ticket("account1", self.second["characterId"])
        ticket = self.store.ticket("account1", self.first["characterId"])["ticket"]
        self.store.consume(ticket)
        with self.assertRaises(RealmError):
            self.store.consume(ticket)
        with self.assertRaises(RealmError):
            self.store.ticket("account1", self.first["characterId"])

    def test_two_character_checkpoint_rolls_back_if_either_revision_is_stale(self):
        first = self.admission("account1", self.first["characterId"])
        second = self.admission("account2", self.second["characterId"])
        first["characterData"]["copper"] -= 5
        second["characterData"]["copper"] += 5
        second["revision"] = 99
        with self.assertRaises(RealmError):
            self.store.checkpoint({"checkpointId": "trade1", "actors": [first, second]})
        self.assertEqual(self.store.roster("account1")["characters"][0]["copper"], 10)
        self.assertEqual(self.store.roster("account2")["characters"][0]["copper"], 20)
        second["revision"] = 0
        request = {"checkpointId": "trade1", "actors": [first, second]}
        self.store.checkpoint(request)
        self.store.checkpoint(request)
        self.assertEqual(self.store.roster("account1")["characters"][0]["copper"], 5)
        self.assertEqual(self.store.roster("account2")["characters"][0]["copper"], 25)

    def test_client_roster_edit_cannot_grant_progress_or_reimport_legacy(self):
        modified = copy.deepcopy(self.first)
        modified["copper"] = 999999
        self.store.edit_roster("account1", {"characters": [modified]}, {})
        self.store.import_roster("account1", {"characters": [modified]})
        self.assertEqual(self.store.roster("account1")["characters"][0]["copper"], 10)

    def test_live_character_cannot_be_deleted(self):
        self.admission("account1", self.first["characterId"])
        with self.assertRaises(RealmError):
            self.store.edit_roster("account1", {"characters": []}, {})


class TokenTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.key = rsa.generate_private_key(public_exponent=65537, key_size=2048)
        public = cls.key.public_key().public_numbers()
        cls.jwk = dict(kty="RSA", alg="RS256", kid="test-key", n=cls.encode(public.n.to_bytes(256, "big")), e=cls.encode(public.e.to_bytes(3, "big")))

    @staticmethod
    def encode(value):
        return base64.urlsafe_b64encode(value).rstrip(b"=").decode("ascii")

    def token(self, **overrides):
        claims = dict(iss=ISSUER, project_id=PROJECT, sub="account1", exp=time.time() + 60, nbf=time.time() - 5)
        claims.update(overrides)
        header = self.encode(json.dumps(dict(alg="RS256", kid="test-key")).encode())
        payload = self.encode(json.dumps(claims).encode())
        message = (header + "." + payload).encode()
        return message.decode() + "." + self.encode(self.key.sign(message, padding.PKCS1v15(), hashes.SHA256()))

    def verifier(self):
        return UnityTokens(fetch=lambda _: {"keys": [self.jwk]})

    def test_valid_signature_and_project(self):
        self.assertEqual(self.verifier().verify(self.token()), "account1")

    def test_expired_future_wrong_project_and_forged_tokens_are_rejected(self):
        invalid = [self.token(exp=time.time() - 1), self.token(nbf=time.time() + 600), self.token(project_id="other-project"), self.token(iss="https://attacker.invalid")]
        valid = self.token()
        parts = valid.split(".")
        claims = json.loads(base64.urlsafe_b64decode(parts[1] + "=" * (-len(parts[1]) % 4)))
        claims["sub"] = "victim"
        parts[1] = self.encode(json.dumps(claims).encode())
        invalid.append(".".join(parts))
        for token in invalid:
            with self.subTest(token=token[:30]), self.assertRaises(RealmError):
                self.verifier().verify(token)


if __name__ == "__main__":
    unittest.main()
