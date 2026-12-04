#!/bin/bash
# 2D crayon picture-book style (the Speech Blubs look). usage: gen.sh name aspect prompt
# Objects/animals: sheet on white, then cut (split.js or Tools/art/cutout.js). Names bg_* get the
# background style. Tuned 2026-12-04 against SB screenshots: animals need "standing on all four legs
# seen from the side … not standing upright like people, not chibi … colored-pencil scribble strokes".
# The model still adds small people to backgrounds — erase them with Tools/art/erase.js (one box).
cd "$(dirname "$0")"
mkdir -p raw
name="$1"; ar="$2"; p="$3"
STYLE="Children's app illustration in a hand-drawn crayon style like Speech Blubs: a bold dark charcoal outline of even thickness around every shape, flat bright colors filled with visible colored-pencil scribble texture, no gradients, no 3D shading, simple rounded shapes, cute simple faces with small black oval eyes with a tiny white highlight. No text, no letters."
BGSTYLE="Bright cheerful cartoon background for a kids app in soft crayon pastel like Speech Blubs: NO outlines at all, big simple rounded shapes (fluffy clouds, round trees, rounded hills), saturated happy colors, soft slightly blurry with gentle colored-pencil texture, calm enough that drawn characters on top stand out. Absolutely no characters, no people, no animals. No text, no letters."
case "$name" in
  bg_*) suf="$BGSTYLE";;
  story_*) suf="$STYLE Soft painterly crayon background scene, gentle light.";;
  *) suf="$STYLE Every item separate and fully visible, nothing overlapping, isolated on a plain pure white background, no shadows.";;
esac
[ -s "raw/$name.png" ] && { echo "have $name"; exit 0; }
for attempt in 1 2 3; do
  out=$(higgsfield generate create z_image --prompt "$p. $suf" --aspect_ratio "$ar" --wait 2>&1)
  url=$(echo "$out" | grep -o 'https://[^ ]*\.png' | tail -1)
  if [ -n "$url" ]; then curl -s -o "raw/$name.png" "$url" && echo "ok $name"; exit 0; fi
  echo "retry $name: $(echo "$out" | tail -1)"
  sleep 10
done
echo "FAIL $name"
