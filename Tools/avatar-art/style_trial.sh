#!/bin/bash
# Character style trials (2026-12-06): the same three people drawn in different styles, to pick a
# new, friendlier character look. usage: style_trial.sh name "style description"
cd "$(dirname "$0")"; mkdir -p raw
name="$1"; style="$2"
CAST="Three friendly Muslim family characters for a children's learning app, each standing separately with wide empty space between them, full body, isolated on a plain pure white background, no shadows, no text: a 5-year-old girl in a lilac hijab that fully covers her hair and a long yellow dress, waving hello with a big warm smile; a 6-year-old boy in a white kufi cap, mint shirt and dark trousers, smiling and holding his open hands out happily; their young mother in a pink hijab covering all her hair and a long peach dress, gently smiling with one hand on her heart. Relaxed natural friendly poses, slight three-quarter turn, kind happy faces that look at the viewer."
[ -s "raw/$name.png" ] && { echo "have $name"; exit 0; }
out=$(higgsfield generate create z_image --prompt "$CAST Style: $style" --aspect_ratio 16:9 --wait 2>&1)
url=$(echo "$out" | grep -o 'https://[^ ]*\.png' | tail -1)
[ -n "$url" ] && curl -s -o "raw/$name.png" "$url" && echo "ok $name" || echo "FAIL $name: $(echo "$out" | tail -2)"
