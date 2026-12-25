#!/bin/sh
# Läuft bei jedem Bauen des Images. Die oberste Version in changelog.html gilt,
# auf den anderen Seiten muss dieselbe stehen, sonst bricht das Bauen ab.
cd "${1:-.}" || exit 1
lies() { grep -o '<span class="version">[^<]*' "$1" | cut -d'>' -f2; }

soll=$(lies changelog.html | head -n 1)
echo "$soll" | grep -Eqx '[0-9]+\.[0-9]+\.[0-9]+' || { echo "FEHLER: keine gültige Version in changelog.html: '$soll'"; exit 1; }
fehler=0
for datei in index.html de/index.html; do
  ist=$(lies "$datei")
  [ "$ist" = "$soll" ] || { echo "FEHLER: $datei zeigt '$ist', erwartet ist $soll"; fehler=1; }
done
[ "$(lies changelog.html)" = "$(lies de/neuerungen.html)" ] || { echo "FEHLER: changelog.html und de/neuerungen.html nennen verschiedene Versionen"; fehler=1; }
[ $fehler = 0 ] || exit 1
echo "Version $soll steht überall gleich."

offen=$(grep -lE '\[(PLATZHALTER|PLACEHOLDER)' ./*.html de/*.html)
[ -z "$offen" ] || echo "HINWEIS: noch offene Platzhalter in" $offen
