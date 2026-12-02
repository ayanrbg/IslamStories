#!/bin/bash
# "dinner scene" picture-book style (9_1_dinner). usage: gen_book.sh name aspect prompt [white]
cd "$(dirname "$0")"; name="$1"; ar="$2"; p="$3"
STYLE="Flat 2D children's picture book illustration in matte gouache: thin dark brown outlines, soft flat colours with gentle hand-painted brush texture and only light shading, warm cosy palette, like a page of a printed storybook, not 3D, not CGI, no plastic look. Faces: big expressive round eyes with white of the eye, large dark brown iris, white catchlight, thin eyelid line, short lashes only for girls and women, eyebrows, rosy cheeks, small nose, happy open smile. No text."
[ "${name#bgb_}" != "$name" ] && STYLE="Flat 2D children's picture book illustration in matte gouache: thin dark brown outlines, soft flat colours with gentle hand-painted brush texture and only light shading, warm cosy palette, like a page of a printed storybook, not 3D. Empty background scene with absolutely no people, no faces, no characters, no animals. No text."
[ "$4" = white ] && STYLE="$STYLE Characters full body from head to shoes, separate with a wide gap, isolated on a plain pure white background, no shadows."
[ -s "raw/$name.png" ] && { echo "have $name"; exit 0; }
for a in 1 2 3; do
  out=$(higgsfield generate create z_image --prompt "$p. $STYLE" --aspect_ratio "$ar" --wait 2>&1)
  url=$(echo "$out" | grep -o 'https://[^ ]*\.png' | tail -1)
  if [ -n "$url" ]; then curl -s -o "raw/$name.png" "$url" && echo "ok $name"; exit 0; fi
  echo "retry $name: $(echo "$out" | tail -2)"; sleep 8
done; echo "FAIL $name"
