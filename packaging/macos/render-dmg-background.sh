#!/usr/bin/env bash
# Renders dmg-background.svg to the PNGs the .dmg uses (1x and @2x for Retina). Needs rsvg-convert; the
# game's own Rajdhani (Assets/Fonts) is used. Run it after editing the SVG and commit the PNGs.
set -euo pipefail
cd "$(dirname "$0")"
conf="$(mktemp)"
trap 'rm -f "$conf"' EXIT
printf '<?xml version="1.0"?><!DOCTYPE fontconfig SYSTEM "fonts.dtd"><fontconfig><include ignore_missing="yes">/etc/fonts/fonts.conf</include><dir>%s</dir></fontconfig>\n' "$(cd ../../Assets/Fonts && pwd)" > "$conf"
export FONTCONFIG_FILE="$conf"
rsvg-convert -w 640 -h 400 dmg-background.svg -o dmg-background.png
rsvg-convert -w 1280 -h 800 dmg-background.svg -o dmg-background@2x.png
echo "Rendered dmg-background.png and dmg-background@2x.png"
