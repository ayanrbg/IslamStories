# Nooria — новая стилистика «книжная гуашь»

> **⚠ ОТМЕНЕНО 2026-12-03.** Пользователь вернул рисовку «как у Speech Blubs» (мелковой 2D-рисунок с обводкой, `Tools/avatar-art/gen.sh`). Гуашь не используем. Документ оставлен для истории; из него ещё полезны таблица «известные ошибки модели» и правила интерфейса (§4). Актуальные правила стиля — [`STYLE_RULES.md`](STYLE_RULES.md), план — `NOORIA_PRODUCT_PLAN.md`.

Документ для перевода Nooria в новую рисовку. Доски: [`style_board.png`](style_board.png) (сцены и экраны), [`cast_board.png`](cast_board.png) (герои). Эталоны лежат в [`ref/`](ref/).

Эталон стиля — сцена «бабушка угощает внуков баурсаками» ([`ref/paint_dinner.png`](ref/paint_dinner.png)).

## 1. Что это за стиль

- Плоская детская книжная иллюстрация в технике мягкой гуаши с лёгкой фактурой кисти.
- Тёплый, золотистый свет. Мягкие тени, без пластика и без 3D.
- Живые глаза: белок, большая карая радужка, блик, веко, у девочек и женщин ресницы. Брови, румяные щёки, открытая улыбка.
- Нормальные детские пропорции: голова крупная, но не «чиби».
- Палитра спокойная и тёплая: кремовые стены, красные казахские ковры, зелёная степь, мятный, сиреневый и жёлтый в одежде героев.

**Чем заменяет старый стиль.** Мелковой стиль с глазами-точками и вырезанными фотоголовами больше не используется для новых экранов. Иллюстрации сказок не трогаем: они остаются как есть.

## 2. Главное правило: экран — это целая сцена

Стиль держится, только когда модель рисует **сцену целиком**: героя в комнате, в степи, у раковины. Если просить героя отдельно на белом фоне, выходит плоский клипарт с большой головой, совсем не похожий на эталон (проверено, см. `Design/Investor/games/style_book_preview.png`).

Поэтому:

1. На каждый экран рисуется своя сцена с героем внутри.
2. Интерфейс (кнопки, подсказки, карточки, звёзды) накладывается сверху кодом.
3. Отдельно на белом можно рисовать только **предметы** (еду, животное для раскраски), но не героев.
4. В сцене герой стоит в левой половине, а правая половина спокойная, без деталей: туда ложится интерфейс. Это нужно прописывать в промпте.

## 3. Генерация

Скрипт: [`tools/gen_scene.sh`](tools/gen_scene.sh) — Higgsfield, модель `z_image`, 0.15 кредита за картинку, формат 16:9. Результат сохраняется в `Design/StyleGuide/raw/<имя>.png`.

```
tools/gen_scene.sh <имя> 16:9 "<описание сцены>"
```

### Стилевая часть промпта (добавляется скриптом сама)

```
Warm cozy modern children's picture book illustration, soft digital gouache painting with gentle brush texture,
warm golden evening light, soft shading and depth, expressive cartoon faces with big natural eyes (white of the eye,
brown iris, highlight, eyelids, eyelashes), clear eyebrows, rosy cheeks, detailed soft hair, friendly emotions,
rich but calm colors. No text, no letters.
```

### Описания героев: вставлять слово в слово в каждый промпт

Герои **без имён** (решено 2026-12-03): девочка или мальчик — это сам ребёнок-пользователь (пол по выбору, в текстах его имя), взрослые — его семья. Названия ниже только для файлов и промптов.

| Герой | Описание для промпта |
|---|---|
| **Девочка** (ребёнок-пользователь; файлы `aisha`) | `a little Kazakh girl about 6 years old wearing a lilac hijab headscarf that covers all her hair and neck and a long yellow dress` |
| **Мальчик** (ребёнок-пользователь; файлы `ali`) | `a little Kazakh boy about 6 years old with short black hair wearing a white taqiyah cap and a long mint green shirt` |
| **Әже** (бабушка) | `a kind smiling Kazakh grandmother in a white kerchief and a dark green velvet vest over a long grey dress` |
| **Ата** (дедушка) | `a grandfather with a long white beard in a white taqiyah cap and a beige long shirt` |
| **Ана** (мама) | `a young mother in a soft pink hijab and a long peach dress` |
| **Әке** (папа) | `a young father with a short dark beard in a white taqiyah cap and a long grey shirt` |

Светская версия (логопед): **Айым** — `a little Kazakh girl about 5 years old with dark brown hair in two pigtails with red ribbons, wearing a yellow dress with a white collar`; **Ерлан** — `a little Kazakh boy about 5 years old with short black hair, wearing an orange hoodie and blue jeans`. В конце промпта: `No religious clothing or symbols.`

### Пример промпта сцены

```
Inside a cosy Kazakh home in the evening: <Мальчик> sits at a round table with a colourful tablecloth, an empty white plate
in front of him, he looks at the viewer with a hopeful hungry smile, hands on the table; behind him a red Kazakh carpet
on the wall and a window with dusk sky on the left; the right third of the picture is calm empty wall
```

### Известные ошибки модели и как их обходить

| Проблема | Что помогает |
|---|---|
| Герой на белом фоне выходит клипартом | Не рисовать героев на белом, только в сцене |
| На девочке тюбетейка вместо хиджаба | `lilac hijab headscarf that covers all her hair and neck` |
| Лишние дети, близнецы, отражение | `Exactly one child … No reflection, no second boy` или `Exactly six people … Only one girl and one boy` |
| В пустом фоне появляются лица | Для фонов без людей имя файла начинать с `kbg_` (скрипт тогда убирает из стиля описание лиц) и писать `Absolutely no people, no faces` |
| Чёрная картинка вместо результата | Срабатывает фильтр (например, «мальчик + спальня + зеркало + язык»). Переписать сюжет: кабинет логопеда, другой жест |
| Взрослые выходят детьми (огромная голова, детское тело, «ребёнок с бородой») | `Exactly one adult man about 35 years old: …` и `Tall adult body with realistic adult proportions: the head is about one sixth of the body height, long legs, broad adult shoulders, not a child, not chibi` |
| Бабушка в полный рост не проходит фильтр | Без слов про тело и «gap between arms and body»: `her hands open at her sides a little away from her dress, grown-up proportions like a real grandmother` |
| Руки крупным планом выходят уродливыми | Не делать крупный план рук, показывать действие на общей сцене |
| Сложенные ладони в дуа | Только открытые ладони, проверять каждую картинку |

## 4. Интерфейс поверх сцен

Код-образец: `Design/Investor/games/games.js` (функции `scene`, `say`, `steps`, `stars`, `close`, `pill`, `btn`, `card`). Готовые примеры: `Design/Investor/games/style_scene/`, `games/logoped_games/`.

- **Экран** 1266×585 pt, рендер @2x = 2532×1170. Картинка 16:9 шире не помещается, поэтому кадрируется по высоте: `background-position: center 15–30%`, чтобы не срезать головы.
- **Шрифт:** TT Rounds Neue KZ (Medium, Bold, ExtraBold) из `Assets/Fonts`. Арабский: Noto Naskh Arabic Bold.
- **Подсказка голосом:** белое облако с розовой круглой кнопкой-динамиком слева. Это место, где будет звучать детский голос.
- **Реплика персонажа:** белое облако, крупный текст на казахском, под ним мелкий курсив перевода (серо-фиолетовый).
- **Карточки выбора:** белые, скругление 34, выбранная повёрнута на −3° и обведена.
- **Шаги урока:** белая плашка сверху по центру. Пройденные шаги зелёные с галочкой, текущий розовый.
- **Звёзды:** справа сверху, нашей звездой `reward_star`.
- **Кнопка закрытия:** круглая белая, слева сверху.

| Цвет | Назначение |
|---|---|
| `#2B1F5C` | текст, контуры |
| `#D94A73` | главная кнопка, текущий шаг, микрофон |
| `#1F9D7A` | правильно, пройдено |
| `#F2B84B` | звёзды, выделение выбора |
| `#5A3FB0` | арабский текст |
| `#FFF6E0` / `#FFFFFF` | фон карточек |

## 5. Что перерисовать в Nooria

Сказки (`StreamingAssets/BundledTales`) **не трогаем**.

| Где | Ассеты | Что сделать |
|---|---|---|
| `Assets/UI/Lessons/Art/` | `char_girl`, `char_boy`, `char_friend`, `char_mom`, `char_dad`, `char_grandma`, `char_grandpa` | Перерисовать героев в новом стиле. Отдельные фигуры на прозрачном фоне в этом стиле модель рисует плохо: нужен художник или вырезка из сцен |
| то же | `face_01`–`face_16` | Лица для аватаров. Решить, нужны ли они в новом стиле |
| то же | `story_dinner`, `story_salam`, `story_shukr`, `cover_bismillah`, `cover_night`, `cover_salam`, `cover_shukr`, `bg_day`, `bg_home`, `hero_bg` | Перерисовать сценами |
| то же | `topic_*`, `quiz_*`, `card_*`, `coloring_tile`, `trace_tile` | Иконки и карточки: перерисовать как предметы в новом стиле. `topic_dua` — открытые ладони |
| то же | `tree_*`, `leaf_*`, `reward_star`, `mask_*`, `icon_*` | Оставить или подогнать по цвету, решать по месту |
| `StreamingAssets/BundledLessons/bismillah/media/` | `cover`, `story_1…`, `deed`, `quiz_*`, `friend_head` | Перерисовать сценами урока «Бисмиллә» |
| `Assets/UI/Lessons/Avatar2D/` | рисованные тела + фото-голова ребёнка | **Открытый вопрос:** фото-голова на рисованном теле с новым стилем не сочетается. Варианты: показывать лицо ребёнка только в окне камеры или нарисовать аватары в новом стиле |
| Раскраски | страницы раскраски | Контурные версии новых сцен (контур можно получить из картинки, см. `contour.js`) |

## 6. Файлы

| Файл | Что это |
|---|---|
| `style_board.png`, `cast_board.png` | Доски стиля и героев (собираются `node boards.js`) |
| `ref/` | Эталонные сцены и два готовых экрана |
| `tools/gen_scene.sh` | Генерация сцены в этом стиле |
| `GAMES.md` | Игры по шагам |
| `Design/Investor/games/` | Рабочие файлы макетов: `games.js`, `raw/`, `cut/`, готовые экраны |
