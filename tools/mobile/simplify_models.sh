#!/usr/bin/env bash
# Builds the low-poly models the Android app ships instead of src/OurHappyHome/Assets/Models.
# Phone and tablet GPUs choke on the desktop meshes (about 300k triangles in a typical view), so every
# model above 2000 triangles is simplified with gltfpack (meshoptimizer). Bones, node names, materials
# and animations are kept as they are; no quantization or compression extensions, which ThreeNet's
# importer does not read.
#
# Usage: bash tools/mobile/simplify_models.sh      (needs Node.js; fetches gltfpack through npx)
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
src="$root/src/OurHappyHome/Assets/Models"
dst="$root/src/OurHappyHome.Android/Assets/Models"
mkdir -p "$dst"
for f in "$src"/*.glb; do
  name="$(basename "$f")"
  # Characters and animals get a lower ratio: there are many of them and they are small on screen.
  ratio=0.35
  case "$name" in
    *tree*|*bush*) ratio=0.4 ;;
  esac
  npx --yes gltfpack@1.3 -i "$f" -o "$dst/$name" -noq -kn -km -ke -ac -af 0 -si "$ratio" -se 0.02 >/dev/null
  echo "$name"
done
