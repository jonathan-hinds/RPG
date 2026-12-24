"""Small authenticated HTTPS service colocated with the Unity simulation.

Public routes never accept gameplay saves. Internal routes require a separately
generated server secret, which is loaded from a root/service-readable file.
"""
import base64
import hmac
import http.server
import json
import logging
import os
import re
import ssl
import threading
import time
import urllib.parse
import urllib.request
from pathlib import Path

from cryptography.hazmat.primitives import hashes
from cryptography.hazmat.primitives.asymmetric import padding, rsa
from realm_store import RealmError, RealmStore

ISSUER = "https://player-auth.services.api.unity.com"
PROJECT = "6f48c206-8f38-4045-90cc-5a5337a04e8b"


def decode64(value):
    return base64.urlsafe_b64decode(value + "=" * (-len(value) % 4))


def fetch_json(url, token=None):
    headers = {"Accept": "application/json"}
    if token:
        headers["Authorization"] = "Bearer " + token
    request = urllib.request.Request(url, headers=headers)
    with urllib.request.urlopen(request, timeout=15) as response:
        data = response.read(2 * 1024 * 1024 + 1)
        if len(data) > 2 * 1024 * 1024:
            raise RealmError("Upstream response too large", 502)
        return json.loads(data)


class UnityTokens:
    def __init__(self, fetch=fetch_json):
        self.fetch = fetch
        self.keys = {}
        self.refreshed = 0
        self.lock = threading.Lock()

    def verify(self, token):
        try:
            if not isinstance(token, str) or len(token) > 8192:
                raise ValueError("Token size")
            header_part, payload_part, signature = token.split(".")
            header = json.loads(decode64(header_part))
            if header.get("alg") != "RS256":
                raise ValueError("Algorithm")
            kid = header.get("kid")
            now = time.time()
            with self.lock:
                if now - self.refreshed > 28800 or (kid not in self.keys and now - self.refreshed > 30):
                    jwks = self.fetch(ISSUER + "/.well-known/jwks.json")
                    self.keys = {key["kid"]: key for key in jwks["keys"] if key.get("kty") == "RSA" and key.get("alg") == "RS256"}
                    self.refreshed = now
                key = self.keys.get(kid)
            if key is None:
                raise ValueError("Signing key")
            public_key = rsa.RSAPublicNumbers(int.from_bytes(decode64(key["e"]), "big"), int.from_bytes(decode64(key["n"]), "big")).public_key()
            public_key.verify(decode64(signature), (header_part + "." + payload_part).encode("ascii"), padding.PKCS1v15(), hashes.SHA256())
            claims = json.loads(decode64(payload_part))
            if claims.get("iss") != ISSUER or claims.get("project_id") != PROJECT:
                raise ValueError("Issuer/project")
            if float(claims["exp"]) <= now or float(claims.get("nbf", 0)) > now + 10:
                raise ValueError("Lifetime")
            account = claims.get("sub", "")
            if not re.fullmatch(r"[A-Za-z0-9_-]{1,128}", account):
                raise ValueError("Subject")
            return account
        except RealmError:
            raise
        except Exception as exc:
            raise RealmError("Authentication expired or invalid; sign in again", 401) from exc


class RealmApplication:
    def __init__(self, store, secret, templates, tokens=None):
        self.store = store
        self.secret = secret
        self.templates = templates
        self.tokens = tokens or UnityTokens()

    def route(self, method, path, headers, body):
        if method == "GET" and path == "/health":
            simulation = {"ready": False}
            health_path = Path(self.store.path).with_name("realm-health.json")
            try:
                if time.time() - health_path.stat().st_mtime < 20:
                    simulation = json.loads(health_path.read_text())
            except (OSError, ValueError):
                pass
            return {"status": "online", "protocol": 1, "simulation": simulation}
        if path.startswith("/internal/"):
            supplied = headers.get("X-Realm-Secret", "")
            if not hmac.compare_digest(supplied, self.secret):
                raise RealmError("Forbidden", 403)
            if method != "POST":
                raise RealmError("Method not allowed", 405)
            if path == "/internal/consume":
                return self.store.consume(body.get("ticket", ""))
            if path == "/internal/mail":
                return self.store.mail(body)
            if path == "/internal/checkpoint":
                return {"ok": True, "unread": self.store.checkpoint(body)}
            if path == "/internal/release":
                self.store.release(body.get("lease", ""))
                return {"ok": True}
            raise RealmError("Not found", 404)
        if path not in ("/v1/roster", "/v1/ticket"):
            raise RealmError("Not found", 404)
        authorization = headers.get("Authorization", "")
        if not authorization.startswith("Bearer "):
            raise RealmError("Sign in required", 401)
        token = authorization[7:]
        account = self.tokens.verify(token)
        if not self.store.is_imported(account):
            key = "character_roster_json_" + account
            url = f"https://cloud-save.services.api.unity.com/v1/data/projects/{PROJECT}/players/{account}/items?keys={urllib.parse.quote(key)}"
            legacy = fetch_json(url, token)
            item = next((item for item in legacy.get("results", []) if item.get("key") == key), None)
            roster = json.loads(item["value"]) if item else {"characters": []}
            self.store.import_roster(account, roster)
        if path == "/v1/roster":
            if method == "POST":
                self.store.edit_roster(account, body, self.templates)
            elif method != "GET":
                raise RealmError("Method not allowed", 405)
            return self.store.roster(account)
        if method == "POST":
            return self.store.ticket(account, body.get("characterId", ""))
        raise RealmError("Method not allowed", 405)


class Server(http.server.ThreadingHTTPServer):
    daemon_threads = True
    request_queue_size = 32

    def __init__(self, address, app, context):
        self.app = app
        self.slots = threading.BoundedSemaphore(16)
        super().__init__(address, Handler)
        self.socket = context.wrap_socket(self.socket, server_side=True, do_handshake_on_connect=False)

    def process_request(self, request, address):
        if not self.slots.acquire(blocking=False):
            request.close()
            return
        super().process_request(request, address)

    def process_request_thread(self, request, address):
        try:
            request.settimeout(20)
            request.do_handshake()
            super().process_request_thread(request, address)
        except (OSError, ssl.SSLError):
            self.shutdown_request(request)
        finally:
            self.slots.release()


class Handler(http.server.BaseHTTPRequestHandler):
    server_version = "Realm/1"
    sys_version = ""

    def log_message(self, *_):
        # Tokens, ticket bodies and URLs never enter request logs.
        pass

    def do_GET(self):
        self.handle_route()

    def do_POST(self):
        self.handle_route()

    def handle_route(self):
        try:
            length = int(self.headers.get("Content-Length", "0"))
            if length < 0 or length > 1024 * 1024 or self.headers.get("Transfer-Encoding"):
                raise RealmError("Invalid request body", 413)
            body = json.loads(self.rfile.read(length)) if length else {}
            if not isinstance(body, dict):
                raise RealmError("JSON object required")
            result = self.server.app.route(self.command, urllib.parse.urlsplit(self.path).path, self.headers, body)
            status = 200
        except RealmError as exc:
            result, status = {"error": str(exc)}, exc.status
        except (ValueError, KeyError, TypeError):
            result, status = {"error": "Invalid request"}, 400
        except Exception:
            logging.exception("Realm request failed")
            result, status = {"error": "Realm service unavailable; retry later"}, 503
        data = json.dumps(result, separators=(",", ":")).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(data)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(data)


def main():
    config = Path(os.environ.get("RPG_CONFIG", "/etc/rpg-clone"))
    state = Path(os.environ.get("RPG_STATE", "/var/lib/rpg-clone"))
    secret = (config / "simulation.secret").read_text().strip()
    templates = json.loads((config / "creation_templates.json").read_text())
    app = RealmApplication(RealmStore(state / "realm-v1-test.sqlite"), secret, templates)
    context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    context.minimum_version = ssl.TLSVersion.TLSv1_2
    context.load_cert_chain(config / "realm.crt", config / "realm.key")
    try:
        Server(("0.0.0.0", 8443), app, context).serve_forever(poll_interval=0.5)
    finally:
        app.store.close()


if __name__ == "__main__":
    main()
