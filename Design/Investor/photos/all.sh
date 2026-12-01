for i in 1 2 3; do
bash gen.sh girl_$i 4:3 "Head and shoulders portrait of a cheerful Kazakh Central Asian girl about six years old, soft lavender hijab neatly covering hair, modest long-sleeve cream dress, looking straight into the camera like on a video call, mouth open saying a word with joy, plenty of empty space above the head, centered"
bash gen.sh boy_$i 4:3 "Head and shoulders portrait of a cheerful Kazakh Central Asian boy about six years old, short black hair, white embroidered Kazakh takiya cap, mint green long-sleeve shirt, looking straight into the camera like on a video call, mouth open speaking clearly and smiling, plenty of empty space above the head, centered"
done
for i in 1 2; do
bash gen.sh girlb_$i 4:3 "Head and shoulders portrait of a happy Kazakh Central Asian girl about five years old, two dark braids, modest pastel yellow long-sleeve dress, looking straight into the camera, smiling with mouth slightly open, plenty of empty space above the head, centered"
bash gen.sh mom_$i 16:9 "Kazakh Central Asian mother in a soft rose hijab and her six year old daughter in a lavender hijab sitting at a dinner table with bread and soup bowls, hands raised open in front of them in dua before eating, smiling at each other, medium shot"
bash gen.sh cover_$i 16:9 "Kazakh Central Asian girl about six years old in lavender hijab lying on a sofa, holding a smartphone horizontally with both hands, delighted look at the phone screen, seen from the side, the back of the phone faces the camera, golden evening light, empty wall on the left side"
bash gen.sh voice_$i 16:9 "Kazakh Central Asian mother in a soft rose hijab reading aloud from a smartphone to her small son on a bed in the evening, warm bedside lamp, cosy, boy leaning on her shoulder"
done
echo DONE
