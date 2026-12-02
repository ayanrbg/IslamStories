#!/bin/bash
# one character, reference-like eyes, drawn 2D. usage: gen_one.sh name prompt
cd "$(dirname "$0")"; name="$1"; p="$2"
ST="2D storybook illustration like a classic hand-painted children's picture book: clear dark brown outlines around everything, flat base colours with only gentle hand-painted shading on cheeks and clothing folds, light paper texture, not 3D, not CGI, no plastic look. The face is detailed and expressive: large wide oval eyes with big visible white sclera, large warm brown iris with black pupil and a white catchlight, a thick dark upper eyelid line with a few lashes, expressive eyebrows, small nose, open happy smile, rosy cheeks, natural child proportions. Full body from head to shoes, standing, front three-quarter view, centered, isolated on a plain pure white background, no shadow. No text."
[ -s "raw/$name.png" ] && { echo "have $name"; exit 0; }
for a in 1 2 3; do
  out=$(higgsfield generate create z_image --prompt "$p. $ST" --aspect_ratio 3:4 --wait 2>&1)
  url=$(echo "$out" | grep -o 'https://[^ ]*\.png' | tail -1)
  if [ -n "$url" ]; then curl -s -o "raw/$name.png" "$url" && echo "ok $name"; exit 0; fi
  echo "retry $name: $(echo "$out" | tail -2)"; sleep 8
done; echo "FAIL $name"
