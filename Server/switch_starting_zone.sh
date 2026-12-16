#!/bin/bash
# This release pair only. Keep the same canonical roster and per-zone positions.
set -Eeuo pipefail
[[ $EUID == 0 ]] || exit 2
exec 9>/run/rpg-zone-switch.lock
flock -n 9 || exit 3
base=/opt/rpg-clone
valley="$base/releases/dedicated-20261215-08"
highlands="$base/releases/dedicated-20261215-11"
previous_highlands="$base/releases/dedicated-20261215-10"
db=/var/lib/rpg-clone/realm-v1-test.sqlite
case "${1:-}" in
    highlands) target=$highlands; prior=$valley; old=valley ;;
    valley) target=$valley; prior=$highlands; old=highlands ;;
    oathfire) target=$highlands; prior=$previous_highlands; old=highlands
        cmp "$target/Api/creation_templates.json" "$prior/Api/creation_templates.json" ;;
    foliage) target=$previous_highlands; prior=$highlands; old=highlands
        cmp "$target/Api/creation_templates.json" "$prior/Api/creation_templates.json" ;;
    *) echo 'Expected valley, highlands, oathfire or foliage'; exit 2 ;;
esac
[[ "$(readlink -f "$base/current")" == "$prior" ]] || { echo "Unexpected current release"; exit 4; }
for release in "$target" "$prior"; do
    test -x "$release/Game/RPGCloneServer.x86_64"
    test -s "$release/Api/creation_templates.json"
done
test -s "$highlands/Api/switch_zone.py"
cmp /etc/rpg-clone/creation_templates.json "$prior/Api/creation_templates.json"
health(){ curl -fsS --max-time 4 --cacert /etc/rpg-clone/realm.crt https://135.148.16.173:8443/health; }
health | python3 -c 'import sys,json; s=json.load(sys.stdin)["simulation"]; sys.exit(0 if s["ready"] and s["connectedPlayers"]==0 else "Realm busy or not ready")'
systemctl is-active --quiet rpg-realm.service
switch_data(){ runuser -u rpg-server -- python3 -B "$highlands/Api/switch_zone.py" "$db" "$1"; }
activate(){
    install -m 0644 "$1/Api/creation_templates.json" /etc/rpg-clone/creation_templates.json
    ln -sfn "$1" "$base/current"
    systemctl start rpg-realm-api.service
    for attempt in {1..30}; do
        if health >/dev/null 2>&1; then break; fi
        sleep 1
    done
    health >/dev/null
    systemctl start rpg-realm.service
}
changed=0
recover(){
    trap - ERR
    echo "Switch failed. Returning to $prior" >&2
    systemctl stop rpg-realm.service
    systemctl stop rpg-realm-api.service
    if [[ $changed == 1 ]]; then switch_data "$old"; fi
    activate "$prior"
    exit 1
}
trap recover ERR
systemctl stop rpg-realm.service
systemctl stop rpg-realm-api.service
backup=/var/backups/rpg-clone/zone-switch-$(date -u +%Y%m%dT%H%M%SZ)
install -d -m 0700 "$backup"
cd "$prior/Api"
python3 -B -c 'import backup_realm,sys; assert backup_realm.create_backup(sys.argv[1],sys.argv[2])' "$db" "$backup"
echo "Verified pre-switch backup in $backup"
if [[ "$1" == valley || "$1" == highlands ]]; then
    switch_data "$1"
    changed=1
fi
prior_health=$(stat -c %y /var/lib/rpg-clone/realm-health.json)
activate "$target"
for attempt in {1..90}; do
    if [[ "$(stat -c %y /var/lib/rpg-clone/realm-health.json)" != "$prior_health" ]] && health | python3 -c '
import sys,json
s=json.load(sys.stdin)["simulation"]
n,v={"valley":(87,3),"foliage":(222,4),"oathfire":(222,5),"highlands":(222,5)}[sys.argv[1]]
ok=s.get("ready") and s.get("gameProtocol")==v and s.get("enemies")==s.get("navigationAgents")==s.get("agentsOnNavMesh")==n and s.get("worldObjects")==22
sys.exit(0 if ok else 1)' "$1" && ss -H -lun 'sport = :7777' | grep -q .; then
        ln -sfn "$prior" "$base/previous"
        trap - ERR
        health
        echo
        exit 0
    fi
    sleep 1
done
recover
