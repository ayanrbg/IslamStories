#!/bin/bash
# 2D crayon picture-book style (the Speech Blubs look). usage: gen.sh name aspect prompt
# Objects/animals: sheet on white, then cut (split.js or Tools/art/cutout.js). Names bg_* get the
# background style. Tuned 2026-12-04 against SB screenshots: animals need "standing on all four legs
# seen from the side … not standing upright like people, not chibi … colored-pencil scribble strokes".
# The model still adds small people to backgrounds — erase them with Tools/art/erase.js (one box).
# int_* — a room (bathroom, kitchen): the background style without trees, hills and clouds.
# obj_* — objects with no faces; part_* — body parts for flashcards, each alone, not in a face.
# Body parts in the app's crayon look came out best from Seedream with the approved stickers as
# references (game 4, 2026-12-05): higgsfield generate create seedream_5_0_flash --image-references …
cd "$(dirname "$0")"
mkdir -p raw
name="$1"; ar="$2"; p="$3"
STYLE="Children's app illustration in a hand-drawn crayon style like Speech Blubs: a bold dark charcoal outline of even thickness around every shape, flat bright colors filled with visible colored-pencil scribble texture, no gradients, no 3D shading, simple rounded shapes. No text, no letters."
ANIMAL_EYES="Animals and objects have cute simple faces with small black oval eyes with a tiny white highlight."
PEOPLE_EYES="People have friendly cartoon faces with real eyes, NOT dot eyes: each eye drawn with a visible white of the eye, a round brown iris, a dark pupil and a white highlight, a thin dark upper eyelid line, small eyelashes for girls and women, small soft eyebrows, a small nose, a smiling mouth and pink cheeks."
BGSTYLE="Bright cheerful cartoon background for a kids app in soft crayon pastel like Speech Blubs: NO outlines at all, big simple rounded shapes (fluffy clouds, round trees, rounded hills), saturated happy colors, soft slightly blurry with gentle colored-pencil texture, calm enough that drawn characters on top stand out. Absolutely no characters, no people, no animals. No text, no letters."
INTSTYLE="Bright cheerful cartoon interior background for a kids app in soft crayon pastel like Speech Blubs: NO outlines at all, big simple rounded shapes, saturated happy colors, soft slightly blurry with gentle colored-pencil texture, calm enough that drawn characters on top stand out. Indoors only, the room fills the whole picture edge to edge: no outdoor scenery, no trees, no hills, no clouds, no plants. Absolutely no characters, no people, no animals. No text, no letters."
case "$name" in
  int_*) suf="$INTSTYLE";;
  part_*) suf="$STYLE Body parts for a kids flashcard, each drawn completely alone as its own sticker, not inside a head or a face, no extra faces. Matte, no shine. Every item separate and fully visible, far apart, nothing overlapping, isolated on a plain pure white background, no shadows.";;
  bg_*) suf="$BGSTYLE";;
  story_*) suf="$STYLE Soft painterly crayon background scene, gentle light.";;
  obj_*) suf="$STYLE Plain objects and food with NO faces, no eyes, no mouths, matte, no shine, no highlights. Every item separate and fully visible, far apart, nothing overlapping, isolated on a plain pure white background, no shadows.";;
  ppl_*) suf="$STYLE $PEOPLE_EYES Every person separate and fully visible, nothing overlapping, isolated on a plain pure white background, no shadows.";;
  *) suf="$STYLE $ANIMAL_EYES Every item separate and fully visible, nothing overlapping, isolated on a plain pure white background, no shadows.";;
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
