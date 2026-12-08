#!/usr/bin/env bash
set -euo pipefail
[[ $EUID -eq 0 && $# -eq 1 ]]
stage=$(realpath "$1")
id=$(date -u +%Y%m%d%H%M%S)
release="/opt/cartes-api-fnaf/releases/$id"
backup="/var/backups/cartes-api/fnaf-g3/$id"
dropin=/etc/systemd/system/cartes-api@g3.service.d/zz-onboarding.conf
install -d -m 0755 "$release"
cp -a "$stage/publish/." "$release/"
chown -R root:root "$release"
find "$release" -type d -exec chmod 0755 {} +
find "$release" -type f -exec chmod 0644 {} +
python3 "$stage/verify_candidate.py" "$release"
install -d -m 0700 "$backup"
cp -a "$dropin" "$backup/dropin.before"
cp -a "$stage/src" "$stage/verify_candidate.py" "$backup/"
rollback() {
  code=$?
  systemctl stop cartes-api@g3.service || true
  cp -a "$backup/dropin.before" "$dropin"
  if [[ -f "$backup/market.before" ]]; then cp -a "$backup/market.before" /var/lib/cartes-api/g3/market.json; fi
  systemctl daemon-reload
  systemctl start cartes-api@g3.service || true
  echo 'G3: échec, restauration de la version et des données précédentes.' >&2
  exit "$code"
}
trap rollback ERR
systemctl stop cartes-api@g3.service
cp -a /var/lib/cartes-api/g3/market.json "$backup/market.before"
cat > "$dropin" <<EOF
[Service]
WorkingDirectory=$release
ExecStart=
ExecStart=/usr/local/bin/dotnet $release/CartesAutomobiles.Api.dll
EOF
systemctl daemon-reload
systemctl start cartes-api@g3.service
ready=false
for _ in {1..60}; do
  if curl -fsS 'http://127.0.0.1:6103/cards?pageSize=50' 2>/dev/null | jq -e '.total == 27 and (.items | all(has("name") and (has("year") | not)))' >/dev/null; then ready=true; break; fi
  sleep .5
done
[[ $ready == true ]]
trap - ERR
echo "G3 FnafTCG actif. release=$release backup=$backup"
