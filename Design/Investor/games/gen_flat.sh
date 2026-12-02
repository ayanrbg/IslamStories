#!/bin/bash
# flat drawn style, natural eyes. usage: gen_flat.sh name aspect "style" "prompt"
cd "$(dirname "$0")"; name="$1"; ar="$2"; st="$3"; p="$4"
EYES="Faces drawn like a modern storybook illustration: natural almond-shaped eyes with white of the eye, brown iris, dark pupil and a small white highlight, an upper eyelid line with short eyelashes, expressive eyebrows, small nose, gentle smile, rosy cheeks, natural child proportions, not chibi, not big-headed."
NO3D="Strictly flat 2D drawing, no 3D, no CGI, no volumetric rendering, no soft airbrush shading. Both characters separate with a wide gap, full body from head to shoes, isolated on a plain pure white background, no shadows. No text."
[ -s "raw/$name.png" ] && { echo "have $name"; exit 0; }
for a in 1 2 3; do
  out=$(higgsfield generate create z_image --prompt "$p. $EYES $st $NO3D" --aspect_ratio "$ar" --wait 2>&1)
  url=$(echo "$out" | grep -o 'https://[^ ]*\.png' | tail -1)
  if [ -n "$url" ]; then curl -s -o "raw/$name.png" "$url" && echo "ok $name"; exit 0; fi
  echo "retry $name: $(echo "$out" | tail -2)"; sleep 8
done; echo "FAIL $name"
