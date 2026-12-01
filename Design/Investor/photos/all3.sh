PR="Head and shoulders portrait, looking straight into the camera, warm friendly smile, centered, space above the head, plain soft beige wall"
bash gen.sh momp_1 1:1 "Beautiful Kazakh mother about thirty years old, East Asian Kazakh features, soft rose hijab fully covering hair and neck, cream modest blouse. $PR"
bash gen.sh dadp_1 1:1 "Kazakh father about thirty three years old, East Asian Kazakh features, short neat dark beard, white takiya cap, light grey collarless shirt. $PR"
bash gen.sh apa_1 1:1 "Kazakh grandmother about sixty five years old, East Asian Kazakh features, kind wrinkled face, white headscarf fully covering hair, purple modest dress. $PR"
bash gen.sh ata_1 1:1 "Kazakh grandfather about sixty eight years old, East Asian Kazakh features, white beard, embroidered dark green takiya cap, beige shirt. $PR"
bash gen.sh narrw_1 1:1 "Young Kazakh woman narrator about twenty five years old, lavender grey hijab fully covering hair and neck. $PR"
bash gen.sh narrm_1 1:1 "Young Kazakh man narrator about twenty eight years old, clean short beard, navy shirt, short dark hair. $PR"
for i in 1 2; do
bash gen.sh table_$i 16:9 "Exactly two people: beautiful Kazakh mother about thirty years old in a soft rose hijab fully covering hair, and her six year old Kazakh daughter with chubby cheeks in a lavender hijab, sitting close together at a kitchen table with soup bowls and round bread, smiling at each other happily, daughter speaking, both in the upper half of the frame, empty table in the lower third, wide shot"
bash gen.sh cheer_$i 3:4 "Six year old Kazakh girl with chubby cheeks in a lavender hijab fully covering hair and cream modest long sleeve dress, laughing with joy, both fists raised in celebration at shoulder height, looking into the camera, plain warm beige wall, centered, space above the head"
done
echo DONE3
