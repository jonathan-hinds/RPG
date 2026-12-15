#!/bin/bash
set -euo pipefail
release="${1:?release name required}"
[[ "$release" =~ ^dedicated-[a-zA-Z0-9_-]+$ ]] || exit 2
destination="/opt/rpg-clone/releases/$release"
test ! -e "$destination"
test -f /home/ubuntu/rpg-realm-candidate/Api/realm_api.py
test -f /home/ubuntu/rpg-realm-candidate/Game/RPGCloneServer.x86_64
install -d -m 0755 "$destination"
cp -a /home/ubuntu/rpg-realm-candidate/Api "$destination/Api"
cp -a /home/ubuntu/rpg-realm-candidate/Game "$destination/Game"
chown -R root:root "$destination"
chmod 755 "$destination/Game/RPGCloneServer.x86_64" "$destination/Api/stop_realm.sh"
install -m 0644 "$destination/Api/creation_templates.json" /etc/rpg-clone/creation_templates.json
install -m 0644 "$destination/Api/rpg-realm-api.service" /etc/systemd/system/rpg-realm-api.service
install -m 0644 "$destination/Api/rpg-realm.service" /etc/systemd/system/rpg-realm.service
install -m 0644 "$destination/Api/rpg-realm-backup.service" /etc/systemd/system/rpg-realm-backup.service
install -m 0644 "$destination/Api/rpg-realm-backup.timer" /etc/systemd/system/rpg-realm-backup.timer
if test -L /opt/rpg-clone/current; then
    systemctl stop rpg-realm.service
    systemctl stop rpg-realm-api.service
    previous="$(readlink /opt/rpg-clone/current)"
    ln -sfn "$previous" /opt/rpg-clone/previous
fi
ln -sfn "$destination" /opt/rpg-clone/current
systemctl daemon-reload
systemctl enable --now rpg-realm-api.service
for attempt in $(seq 1 20); do
    if curl --fail --silent --cacert /etc/rpg-clone/realm.crt https://135.148.16.173:8443/health >/dev/null; then break; fi
    sleep 1
done
curl --fail --silent --cacert /etc/rpg-clone/realm.crt https://135.148.16.173:8443/health
systemctl enable --now rpg-realm.service
for attempt in $(seq 1 30); do
    if ss -H -lun 'sport = :7777' | grep -q .; then break; fi
    sleep 1
done
if ! ss -H -lun 'sport = :7777' | grep -q .; then
    systemctl stop rpg-realm.service
    echo 'The candidate did not open its game socket; deployment is not ready.' >&2
    exit 1
fi
systemctl enable --now rpg-realm-backup.timer
ufw allow 7777/udp comment 'RPG dedicated game transport'
ufw allow 8443/tcp comment 'RPG authenticated realm API'
systemctl is-active rpg-realm-api.service rpg-realm.service
