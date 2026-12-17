#!/bin/bash
# Saiko no sutoka - Skip Launcher (Linux / Steam Deck). Run again to undo. Optional: game folder as argument.
H=e45f4048653003e0e398e615f621df2e6540d582c733f242f6a84e2c7cabb350
for d in "$1" "$(dirname "$(readlink -f "$0")")" "$HOME/.local/share/Steam/steamapps/common/Saiko no sutoka" "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam/steamapps/common/Saiko no sutoka"; do
  [ -n "$d" ] && [ -f "$d/Saiko no sutoka_Data/globalgamemanagers" ] && { F="$d/Saiko no sutoka_Data/globalgamemanagers"; break; }
done
[ -z "$F" ] && { echo "Game not found. Usage: $0 \"/path/to/Saiko no sutoka\""; exit 1; }
hash() { sha256sum "$1" 2>/dev/null | cut -d' ' -f1; }
if [ "$(hash "$F")" = $H ]; then cp -p "$F" "$F.orig" && printf '\0' | dd of="$F" bs=1 seek=4384 conv=notrunc status=none && echo "Done: launcher window removed. Run again to undo."
elif [ "$(hash "$F.orig")" = $H ]; then cp -p "$F.orig" "$F" && echo "Original restored."
else echo "This game version is not supported; nothing was changed."; exit 1; fi
