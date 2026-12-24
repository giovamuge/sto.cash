#!/usr/bin/env bash
# Inside the pretix container (integrations/live.sh): the plugin installed, an
# empty SQLite database, and the server the events are posted to.
set -euo pipefail

mkdir -p /data /etc/pretix
cat >/etc/pretix/pretix.cfg <<'CFG'
[pretix]
instance_name=Tickets
url=http://tickets
currency=EUR
datadir=/data
# The API is on the containers' own network here.
allow_http_to_private_networks=true
[database]
backend=sqlite3
[mail]
from=tickets@example.com
CFG

cp -r /plugin /tmp/plugin
pip3 install -q --no-deps --root-user-action=ignore /tmp/plugin
cd /pretix/src
python3 -m pretix migrate >/tmp/migrate.log 2>&1 || { tail -20 /tmp/migrate.log; exit 1; }
nohup gunicorn pretix.wsgi --bind 0.0.0.0:80 --workers 1 --timeout 120 >/tmp/web.log 2>&1 &
