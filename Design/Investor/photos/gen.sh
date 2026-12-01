#!/bin/bash
# usage: gen.sh name aspect prompt  (photo stand-ins for the investor screens, z_image)
name="$1"; ar="$2"; p="$3"
P="Candid professional family photograph, natural window light, shallow depth of field, 50mm lens, true skin texture, warm natural colors, sharp focus on the eyes, natural proportions, fully clothed, cosy tidy home. No text, no watermark."
[ -s "$name.png" -o -s "variants/$name.jpg" ] && { echo "have $name"; exit 0; }
for a in 1 2 3; do
  out=$(higgsfield generate create z_image --prompt "$p. $P" --aspect_ratio "$ar" --wait 2>&1)
  url=$(echo "$out" | grep -o 'https://[^ ]*\.png' | tail -1)
  if [ -n "$url" ]; then curl -s -o "$name.png" "$url" && echo "ok $name"; exit 0; fi
  echo "retry $name: $(echo "$out" | tail -2)"; sleep 8
done
echo "FAIL $name"
