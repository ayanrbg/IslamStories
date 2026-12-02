#!/bin/bash
# crayon art for the 4 game mockups (z_image). usage: gen.sh name aspect prompt
cd "$(dirname "$0")"; name="$1"; ar="$2"; p="$3"
STYLE="Children's picture book illustration, hand drawn with crayons and colored pencils: thick slightly wobbly dark charcoal outlines, soft pastel colors filled with visible grainy crayon texture, flat 2D, almost no shading, cute and friendly. No text, no letters, no people."
case "$name" in bg_*) suf="$STYLE Soft painterly crayon background scene, gentle light, empty open space in the middle and foreground.";;
  *) suf="$STYLE Every item separate, well spaced and fully visible, nothing overlapping, isolated on a plain pure white background, no shadows.";; esac
[ -s "raw/$name.png" ] && { echo "have $name"; exit 0; }
for a in 1 2 3; do
  out=$(higgsfield generate create z_image --prompt "$p. $suf" --aspect_ratio "$ar" --wait 2>&1)
  url=$(echo "$out" | grep -o 'https://[^ ]*\.png' | tail -1)
  if [ -n "$url" ]; then curl -s -o "raw/$name.png" "$url" && echo "ok $name"; exit 0; fi
  echo "retry $name: $(echo "$out" | tail -2)"; sleep 8
done; echo "FAIL $name"
