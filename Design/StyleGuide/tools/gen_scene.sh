#!/bin/bash
# painterly picture-book style (reference: warm family-dinner storybook frame). usage: gen_paint.sh name aspect prompt [white]
cd "$(dirname "$0")/.."; mkdir -p raw; name="$1"; ar="$2"; p="$3"
STYLE="Warm cozy modern children's picture book illustration, soft digital gouache painting with gentle brush texture, warm golden evening light, soft shading and depth, expressive cartoon faces with big natural eyes (white of the eye, brown iris, highlight, eyelids, eyelashes), clear eyebrows, rosy cheeks, detailed soft hair, friendly emotions, rich but calm colors. No text, no letters."
[ "${name#kbg_}" != "$name" ] && STYLE="Warm cozy modern children's picture book illustration, soft digital gouache painting with gentle brush texture, warm golden light, soft shading and depth, rich but calm colors. Absolutely no people, no faces, no characters. No text, no letters."
[ "$4" = white ] && STYLE="$STYLE Characters separate with a gap, fully visible, isolated on a plain pure white background, no shadows."
[ -s "raw/$name.png" ] && { echo "have $name"; exit 0; }
for a in 1 2 3; do
  out=$(higgsfield generate create z_image --prompt "$p. $STYLE" --aspect_ratio "$ar" --wait 2>&1)
  url=$(echo "$out" | grep -o 'https://[^ ]*\.png' | tail -1)
  if [ -n "$url" ]; then curl -s -o "raw/$name.png" "$url" && echo "ok $name"; exit 0; fi
  echo "retry $name: $(echo "$out" | tail -2)"; sleep 8
done; echo "FAIL $name"
