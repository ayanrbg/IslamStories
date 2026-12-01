using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static FairyTales.Lessons.EditorTools.UI;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// Gives the tale screens (library, tale card, reading, narration) the look of the
    /// lessons: round white buttons with a crayon outline, raised sticker buttons and cards
    /// with a darker base, the reading text on a white sticker card, and TT Rounds Neue for
    /// every text (its fallbacks carry Arabic; Urdu, Bengali and extended Latin come from
    /// the global TMP list, all on the same 0.10 SDF spread). Every object keeps its
    /// GameObject, components and size, so the shared scripts and their references are
    /// untouched.
    ///
    /// The old picture stays on the button's Image, made transparent (it still takes the
    /// taps); the new drawing is a child «Sticker» behind the button's own children.
    /// Running it again rebuilds the stickers. Islam Stories only (the scene is per app).
    ///
    ///   Nooria ▸ Restyle tale screens
    /// </summary>
    public static class TaleButtonsRestyle
    {
        private const string StickerName = "Sticker";

        private static readonly string[] TaleScreens =
            { "LibraryScreen", "TaleDetailScreen", "ReadingScreen", "NarrationSetupScreen", "NarrationProgressScreen", "VoiceRecordingScreen" };
        private static Material _titleMat;
        private static readonly List<string> Log = new();

        [MenuItem("Nooria/Restyle tale screens")]
        public static string Run()
        {
            Shapes.Ensure();
            LoadFonts();
            Log.Clear();
            var mail = Icon("mail");
            var list = Icon("list");
            var soundOn = Icon("speaker");
            var soundOff = Icon("speaker_off");

            // Library: home / settings / mail in the corner, sound on the right, «Открыть все истории».
            Round("LibraryScreen", "TopBar/GameObject (1)/LeftButtons/BtnHome", Shapes.Home, Color.white, Pal.MintDark, 0.5f);
            LeftColumn(Find("LibraryScreen", "TopBar/GameObject (1)/LeftButtons"));
            Round("LibraryScreen", "TopBar/GameObject (1)/LeftButtons/BtnSettings", Shapes.Gear, Color.white, Pal.LavDeep, 0.5f);
            Round("LibraryScreen", "TopBar/GameObject (1)/LeftButtons/BtnMail", mail, Color.white, Pal.Rose, 0.5f);
            Music("LibraryScreen", "TopBar/GameObject (1)/BtnMusic (1)", soundOn, soundOff);
            UnlockAll("LibraryScreen", "TopBar/GameObject (1)/BtnUnlockAll");

            // Tale card: back, sound, «Читать» / «Слушать», the voice cards, «Начать» (parent voice).
            Round("TaleDetailScreen", "MainPanel/UpperTab/BtnBack", Shapes.Home, Color.white, Pal.MintDark, 0.5f);
            Round("TaleDetailScreen", "TopBar/BtnBack", Shapes.Arrow, Color.white, Pal.Sub, 0.42f);
            Music("TaleDetailScreen", "TopBar/BtnMusic (1)", soundOn, soundOff);
            // «Читать» and «Слушать» are equals: same size, same layout, each its own colour.
            ChoiceCard("TaleDetailScreen", "MainPanel/container/btns/BtnRead", "Image", Art("icon_book"), Pal.Rose);
            ChoiceCard("TaleDetailScreen", "MainPanel/container/btns/BtnListen", "Image (1)", Art("icon_headphones"), Pal.LavDeep, "btn img");
            foreach (var (v, art) in new[] { ("BtnVoiceMale", "voice_man"), ("BtnVoiceFemale", "voice_woman"), ("BtnVoiceParent", "voice_parent") })
            {
                Card("TaleDetailScreen", "VoicePanel/VoiceCards/" + v, Color.white, 0.92f, 0.88f, Pal.Ink);
                VoiceIcon("TaleDetailScreen", "VoicePanel/VoiceCards/" + v + "/Icon", Art(art));
            }
            Raised("TaleDetailScreen", "ParentPanel/Content/NewRecordCard/BtnStart", Pal.Rose, 0.94f, 0.66f, Color.white);

            // Reading: home, page count, contents, the page arrows, the contents' close.
            Round("ReadingScreen", "ContentGroup/TopBar/GameObject/BtnBack", Shapes.Home, Color.white, Pal.MintDark, 0.5f);
            Pill("ReadingScreen", "ContentGroup/TopBar/GameObject/page count", Pal.Ink);
            Music("ReadingScreen", "ContentGroup/TopBar/cont/BtnMusic (1)", soundOn, soundOff);
            Round("ReadingScreen", "ContentGroup/TopBar/cont/BtnTOC", list, Color.white, Pal.Sub, 0.44f, 110);
            // Page arrows: big enough for a child to spot at once.
            Round("ReadingScreen", "ContentGroup/GameObject/BtnPrev", Shapes.Arrow, Color.white, Pal.Sub, 0.44f, 150, shiftX: -32);
            Round("ReadingScreen", "ContentGroup/GameObject/BtnNext", Shapes.Arrow, Pal.Rose, Color.white, 0.44f, 150, flip: true, shiftX: 32);
            ReadingPanels();
            Round("ReadingScreen", "TableOfContents/BtnClose", Shapes.Cross, Color.white, Pal.Sub, 0.4f);

            // Narration setup and progress.
            Round("NarrationSetupScreen", "safe area/BtnBack", Shapes.Arrow, Color.white, Pal.Sub, 0.42f);
            Music("NarrationSetupScreen", "safe area/BtnMusic", soundOn, soundOff);
            Raised("NarrationSetupScreen", "GameObject/Cont/tab/BtnRecordNew", Pal.Rose, 0.86f, 0.56f, Color.white);
            Round("NarrationProgressScreen", "SafeArea/BtnBack", Shapes.Cross, Color.white, Pal.Sub, 0.4f);
            Raised("NarrationProgressScreen", "BtnDone", Pal.Rose, 0.86f, 0.5f, Color.white);

            // The onboarding screens get their sound button back as it was (they keep the old look).
            Show(Find("PersonalizationScreen", "GameObject (1)/BtnMusic (1)"));
            Show(Find("LanguageSelectScreen", "GameObject/BtnMusic"));

            TextCard();
            Fonts();
            UnlockAllText();
            PopPanels();

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return string.Join("; ", Log);
        }

        // ─────────────────────────── finding ───────────────────────────

        private static Transform Find(string screen, string path)
        {
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (!t.gameObject.scene.IsValid() || t.name != screen) continue;
                if (t.GetComponent<global::FairyTales.UI.Core.BaseScreen>() == null) continue;
                var found = t.Find(path);
                if (found != null) return found;
            }
            Log.Add("missing " + screen + "/" + path);
            return null;
        }

        private static Sprite Icon(string name)
        {
            var path = $"{Shapes.Dir}/{name}.png";
            if (AssetImporter.GetAtPath(path) is TextureImporter ti
                && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
                Shapes.Import(path, 0, 256);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Clears an earlier sticker, hides the old picture (it keeps taking taps), returns the button's box.</summary>
        private static Box Prepare(Transform t)
        {
            var old = t.Find(StickerName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var img = t.GetComponent<Image>();
            if (img == null) img = t.gameObject.AddComponent<Image>();
            img.color = new Color(1, 1, 1, 0);
            img.raycastTarget = true;
            var rt = (RectTransform)t;
            return new Box { Rt = rt, W = rt.rect.width, H = rt.rect.height };
        }

        private static void Behind(Box sticker) => sticker.Rt.SetAsFirstSibling();

        private static void Target(Transform t, Box face)
        {
            var b = t.GetComponent<Button>();
            if (b != null) b.targetGraphic = face.Go.GetComponent<Image>();
        }

        private static void Recolor(Transform t, Color c)
        {
            foreach (var text in t.GetComponentsInChildren<TMP_Text>(true)) text.color = c;
        }

        // ─────────────────────────── kinds ───────────────────────────

        /// <summary>
        /// Round button: a white (or rose) circle with a crayon ring and our icon, like the
        /// lessons' corner buttons. A button smaller than the circle gets an invisible pad,
        /// so the whole drawing takes the tap.
        /// </summary>
        private static float Round(string screen, string path, Sprite icon, Color bg, Color fg, float iconScale,
            float d = 0, bool flip = false, float shiftX = 0) => RoundAt(Find(screen, path), icon, bg, fg, iconScale, d, flip, shiftX);

        private static float RoundAt(Transform t, Sprite icon, Color bg, Color fg, float iconScale,
            float d = 0, bool flip = false, float shiftX = 0)
        {
            if (t == null) return 0;
            var box = Prepare(t);
            if (d <= 0) d = Mathf.Min(box.W, box.H) * 0.86f;
            var holder = Node(box, StickerName, box.W / 2, box.H / 2, box.W, box.H);
            Shadow(holder, box.W / 2, box.H / 2, d * 0.8f, d * 0.8f, 0.14f, 8);
            var face = Circle(holder, "Face", bg, box.W / 2, box.H / 2, d);
            if (icon != null)
            {
                var iconBox = Img(face, "Icon", icon, d / 2, d / 2, d * iconScale, d * iconScale, A.C, fg);
                if (flip) iconBox.Rt.localRotation = Quaternion.Euler(0, 0, 180);
            }
            OutlineRound(face);
            if (d > Mathf.Min(box.W, box.H))
            {
                var pad = Node(holder, "Hit", box.W / 2, box.H / 2, d + 30, d + 30);
                AddImage(pad, null, new Color(1, 1, 1, 0)).raycastTarget = true;
            }
            // A button turned upside down (the old «back» arrow was the «next» one rotated)
            // keeps its drawing upright.
            bool upsideDown = Mathf.Abs(Mathf.DeltaAngle(t.localEulerAngles.z, 180f)) < 1f;
            if (upsideDown) holder.Rt.localRotation = Quaternion.Euler(0, 0, 180);
            // Moved sideways on screen (the parent of an upside-down button is turned too).
            holder.Rt.anchoredPosition += new Vector2(upsideDown ? -shiftX : shiftX, 0);
            Behind(holder);
            // The old drawing's own icon child, if it had one, gives way to ours.
            var oldIcon = t.Find("Icon");
            if (oldIcon != null) oldIcon.gameObject.SetActive(false);
            Target(t, face);
            Log.Add("round " + t.name);
            return d;
        }

        /// <summary>Raised sticker button: a darker base under a coloured face, crayon outlines, paper grain.</summary>
        private static void Raised(string screen, string path, Color fill, float wk, float hk, Color? text)
        {
            var t = Find(screen, path);
            if (t == null) return;
            var box = Prepare(t);
            float w = box.W * wk, h = box.H * hk;
            var holder = Node(box, StickerName, box.W / 2, box.H / 2, box.W, box.H);
            var face = Sticker(holder, "Body", box.W / 2, box.H / 2 - 4, w, h, h / 2, fill, 10, A.C, 0.1f);
            Behind(holder);
            if (text.HasValue) Recolor(t, text.Value);
            Target(t, face);
            Log.Add("raised " + t.name);
        }

        /// <summary>Sticker card for the big choices (Читать / Слушать, the voices): keeps its icon and label.</summary>
        private static void Card(string screen, string path, Color fill, float wk, float hk, Color? text, string hideChild = null)
        {
            var t = Find(screen, path);
            if (t == null) return;
            var box = Prepare(t);
            if (hideChild != null)
            {
                var old = t.Find(hideChild);
                if (old != null) old.gameObject.SetActive(false);
            }
            float w = box.W * wk, h = box.H * hk;
            var holder = Node(box, StickerName, box.W / 2, box.H / 2, box.W, box.H);
            var face = Sticker(holder, "Body", box.W / 2, box.H / 2 - 6, w, h, 46, fill, 12, A.C, 0.08f);
            Behind(holder);
            if (text.HasValue) Recolor(t, text.Value);
            Target(t, face);
            Log.Add("card " + t.name);
        }

        /// <summary>
        /// The sound button, back where it was: a round white button like its neighbours, with
        /// our speaker for «on» and the crossed speaker for «off» (the screens switch the two
        /// children by the music's mute state).
        /// </summary>
        private static void Music(string screen, string path, Sprite on, Sprite off)
        {
            var t = Find(screen, path);
            if (t == null) return;
            Show(t);
            float d = Round(screen, path, null, Color.white, Pal.Rose, 0.5f);
            foreach (var (name, sprite) in new[] { ("on", on), ("off", off) })
            {
                var c = t.Find(name);
                if (c == null) { Log.Add("no " + name + " in " + t.name); continue; }
                var img = c.GetComponent<Image>();
                img.sprite = sprite;
                img.color = Pal.Rose;
                img.preserveAspect = true;
                img.raycastTarget = false;
                var rt = (RectTransform)c;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = Vector2.one * d * 0.52f;
                rt.localRotation = Quaternion.identity;
            }
        }

        /// <summary>Switches a button back on and undoes the old hiding (faded out, out of the layout).</summary>
        private static void Show(Transform t)
        {
            if (t == null) return;
            t.gameObject.SetActive(true);
            var group = t.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.alpha = 1;
                group.interactable = true;
                group.blocksRaycasts = true;
            }
            var le = t.GetComponent<LayoutElement>();
            if (le != null) le.ignoreLayout = false;
        }

        private static Transform _unlockAll;
        private static readonly Color Gold = Pal.Hex("FFB830"), GoldTop = Pal.Hex("FFD95A"), GoldBase = Pal.Hex("D9761A");

        /// <summary>
        /// «Открыть все истории»: a glossy golden pill (warm gradient, a gloss band on top,
        /// sparkles) with a crayon treasure chest of books popping out on the left, white
        /// text with a brown-gold outline. Now and then a light streak sweeps across it and
        /// it breathes up a little (Shimmer).
        /// </summary>
        private static void UnlockAll(string screen, string path)
        {
            var t = Find(screen, path);
            if (t == null) return;
            var box = Prepare(t);
            float w = 690, h = 118;
            float cx = box.W / 2 + 20, cy = box.H / 2 - 4;
            var holder = Node(box, StickerName, box.W / 2, box.H / 2, box.W, box.H);
            var face = Sticker(holder, "Body", cx, cy, w, h, h / 2, Gold, 10, A.C, 0.1f, GoldBase, 0.24f);
            // Warm gradient under the paper grain, a gloss band over the top half.
            var grad = Inset(face, "Gradient", 0, 0, 0, 0);
            AddImage(grad, Shapes.Gradient("gold_pill2", GoldTop, Pal.Hex("FF9A1F")), Color.white);
            grad.Rt.SetAsFirstSibling();
            var gloss = Node(face, "Gloss", w / 2, 26, w - 70, 30);
            var gl = AddImage(gloss, Shapes.Rounded, new Color(1, 1, 1, 0.42f));
            gl.type = Image.Type.Sliced;
            gl.pixelsPerUnitMultiplier = Shapes.RoundedRadius / 15f;
            // Light streak, clipped by the face's mask.
            var shine = Node(face, "Shine", 0, h / 2, 70, h * 1.8f, A.L);
            AddImage(shine, Shapes.Rounded, new Color(1, 1, 1, 0.5f)).type = Image.Type.Sliced;
            shine.Rt.localRotation = Quaternion.Euler(0, 0, -20);
            Img(face, "Star", Shapes.Sparkle, w - 46, 40, 30, 30, A.L, Color.white);
            Img(face, "Star2", Shapes.Sparkle, w - 70, 84, 18, 18, A.L, Color.white);
            // The chest pops out over the left end (outside the mask).
            var chest = Art("icon_chest");
            if (chest != null) Img(holder, "Chest", chest, cx - w / 2 + 30, cy - 14, 156, 156);
            Img(holder, "Spark", Shapes.Sparkle, cx - w / 2 - 34, cy - 62, 34, 34, A.C, Color.white);
            Behind(holder);
            foreach (var text in t.GetComponentsInChildren<TMP_Text>(true))
            {
                var rt = text.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(20 + 52, 0);
                rt.sizeDelta = new Vector2(w - 210, h - 30);
                text.enableAutoSizing = true;
                text.fontSizeMin = 24;
                text.fontSizeMax = 52;
                text.characterSpacing = 0; // the old label was letter-spaced, which shrank it
                text.wordSpacing = 0;
                text.alignment = TextAlignmentOptions.Center;
                text.enableWordWrapping = false;
            }
            var sh = t.GetComponent<Shimmer>();
            if (sh == null) sh = t.gameObject.AddComponent<Shimmer>();
            sh.shine = shine.Rt;
            sh.pulse = (RectTransform)t;
            Target(t, face);
            _unlockAll = t;
            Log.Add("unlock-all");
        }

        /// <summary>After the font pass: the gold button's label is white with a brown-gold outline.</summary>
        private static void UnlockAllText()
        {
            if (_unlockAll == null) return;
            var mat = TextMat("TextOn_Gold", Pal.Darker(GoldBase, 0.7f), 0.45f, 0.2f, false);
            foreach (var text in _unlockAll.GetComponentsInChildren<TMP_Text>(true))
            {
                Set(text, FontXB, mat);
                text.color = Color.white;
            }
        }

        /// <summary>
        /// «Читать» / «Слушать»: two equal coloured cards, our crayon picture above a white
        /// label with a darker outline of the card's colour.
        /// </summary>
        private static void ChoiceCard(string screen, string path, string iconChild, Sprite art, Color fill, string hideChild = null)
        {
            var t = Find(screen, path);
            if (t == null) return;
            var rt = (RectTransform)t;
            rt.sizeDelta = new Vector2(420, 280);
            Card(screen, path, fill, 0.95f, 0.92f, Color.white, hideChild);
            var face = t.Find(StickerName + "/Body/Face");
            var plateBox = new Box { Rt = (RectTransform)face, W = ((RectTransform)face).rect.width, H = ((RectTransform)face).rect.height };
            var icon = t.Find(iconChild);
            if (icon != null && art != null)
            {
                var img = icon.GetComponent<Image>();
                img.sprite = art;
                img.color = Color.white;
                img.preserveAspect = true;
                var irt = (RectTransform)icon;
                irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = new Vector2(150, 150);
                // 92 px below the face's top; the face centre is 6 px below the button's.
                irt.anchoredPosition = new Vector2(0, -6 + (plateBox.H / 2 - 92));
            }
            foreach (var text in t.GetComponentsInChildren<TMP_Text>(true))
            {
                var trt = text.rectTransform;
                trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 0.5f);
                trt.sizeDelta = new Vector2(380, 70);
                trt.anchoredPosition = new Vector2(0, -6 - plateBox.H / 2 + 52);
                text.enableAutoSizing = true;
                text.fontSizeMin = 26;
                text.fontSizeMax = 48;
                text.alignment = TextAlignmentOptions.Center;
            }
            Log.Add("choice " + t.name);
        }

        /// <summary>A voice card's picture: our crayon portrait, a little bigger, centred above the label.</summary>
        private static void VoiceIcon(string screen, string path, Sprite art)
        {
            var t = Find(screen, path);
            if (t == null || art == null) return;
            var img = t.GetComponent<Image>();
            img.sprite = art;
            img.color = Color.white;
            img.preserveAspect = true;
            var rt = (RectTransform)t;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(118, 118);
            rt.anchoredPosition = new Vector2(0, -24);
        }

        /// <summary>A crayon picture from Assets/UI/Lessons/Art (made with Higgsfield), imported as a single sprite.</summary>
        private static Sprite Art(string name)
        {
            var path = $"Assets/UI/Lessons/Art/{name}.png";
            if (AssetImporter.GetAtPath(path) is not TextureImporter ti) { Log.Add("no art " + name); return null; }
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.maxTextureSize != 512)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.maxTextureSize = 512;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ─────────────────────────── reading text ───────────────────────────

        /// <summary>The page text on a white sticker card that stretches with the panel (its height follows the text).</summary>
        private static void TextCard()
        {
            var t = Find("ReadingScreen", "ContentGroup/GameObject/TextPanel");
            if (t == null) return;
            var box = Prepare(t);
            var holder = Node(box, StickerName, box.W / 2, box.H / 2, box.W, box.H);
            Sticker(holder, "Body", box.W / 2, box.H / 2, box.W, box.H, 44, Color.white, 8, A.C, 0.04f);
            foreach (var rt in new[] { holder.Rt, (RectTransform)holder.Rt.Find("Body") })
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            // The panel sits on the bottom edge of the screen: lift the card a little so its
            // rounded bottom and outline show and it reads as a whole card.
            holder.Rt.offsetMin = new Vector2(0, 18);
            Behind(holder);
            Log.Add("text card");
        }

        // ─────────────────────────── panels ───────────────────────────

        /// <summary>
        /// The reading screen's «≡» menu and text size panel as white sticker cards: menu rows
        /// are soft lavender stickers with a round icon, the size panel has round «A» / big «A»
        /// buttons that step the slider and a thick crayon slider with a big knob.
        /// </summary>
        private static void ReadingPanels()
        {
            var reading = Find("ReadingScreen", "ContentGroup");
            if (reading == null) return;
            var so = new SerializedObject(reading.GetComponentInParent<global::FairyTales.UI.Core.BaseScreen>(true));
            var settings = (so.FindProperty("settingsPanel")?.objectReferenceValue as GameObject)?.transform;
            var size = (so.FindProperty("textSizePanel")?.objectReferenceValue as GameObject)?.transform;
            var slider = so.FindProperty("textSizeSlider")?.objectReferenceValue as Slider;

            if (settings != null)
            {
                // The menu hangs right under the «≡» button and grows out of its corner.
                var srt = (RectTransform)settings;
                srt.pivot = new Vector2(1, 1);
                srt.anchoredPosition = new Vector2(0, -250);
                PanelCard(settings);
                BareCross(settings.Find("close-btn"), 46);
                MenuRow(settings.Find("TOC-btn"), Icon("list"), null, 34);
                MenuRow(settings.Find("size-btn ") ?? settings.Find("size-btn"), null, "Aa", -78);
            }
            if (size != null)
            {
                PanelCard(size);
                BareCross(size.Find("close"), 50);
                var row = size.Find("GameObject");
                if (row != null)
                {
                    StepButton(row.Find("field1"), slider, -0.15f, 30);
                    StepButton(row.Find("field2"), slider, 0.15f, 54);
                }
                if (slider != null) CrayonSlider(slider);
            }
        }

        /// <summary>
        /// The library's home / settings / mail go down the left edge in a column instead of
        /// a row along the top (the first one stays where it was). Rerun-safe.
        /// </summary>
        private static void LeftColumn(Transform t)
        {
            if (t == null) return;
            var rt = (RectTransform)t;
            var row = t.GetComponent<HorizontalLayoutGroup>();
            if (row != null) Object.DestroyImmediate(row);
            var col = t.GetComponent<VerticalLayoutGroup>();
            if (col == null) col = t.gameObject.AddComponent<VerticalLayoutGroup>();
            col.spacing = 4;
            col.padding = new RectOffset(0, 0, 0, 0);
            col.childAlignment = TextAnchor.UpperLeft;
            col.childControlWidth = col.childControlHeight = false;
            col.childForceExpandWidth = col.childForceExpandHeight = false;
            // Top-left pivot; the first button's centre stays 112 below the top as before.
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(66, -112 + 70);
            rt.sizeDelta = new Vector2(140, 3 * 140 + 2 * 4);
            Log.Add("left column");
        }

        /// <summary>Moves a RectTransform's pivot without moving it on screen (rerun-safe).</summary>
        private static void PivotKeep(RectTransform rt, Vector2 pivot)
        {
            var delta = pivot - rt.pivot;
            rt.pivot = pivot;
            rt.anchoredPosition += new Vector2(delta.x * rt.rect.width, delta.y * rt.rect.height);
        }

        /// <summary>A plain crayon-ink cross with a generous invisible tap area (no circle around it).</summary>
        private static void BareCross(Transform t, float size)
        {
            if (t == null) return;
            var box = Prepare(t);
            var holder = Node(box, StickerName, box.W / 2, box.H / 2, box.W, box.H);
            var hit = Node(holder, "Hit", box.W / 2, box.H / 2, 100, 100);
            AddImage(hit, null, new Color(1, 1, 1, 0)).raycastTarget = true;
            var cross = Img(holder, "Cross", Shapes.Cross, box.W / 2, box.H / 2, size, size, A.C, Pal.Sub);
            Behind(holder);
            Target(t, cross);
            Log.Add("cross " + t.name);
        }

        /// <summary>A panel's flat picture gives way to a white sticker card of the same size.</summary>
        private static void PanelCard(Transform p)
        {
            var back = p.Find("back");
            if (back != null && back.GetComponent<Image>() is { } bi) bi.color = new Color(1, 1, 1, 0);
            var box = Prepare(p);
            var holder = Node(box, StickerName, box.W / 2, box.H / 2, box.W, box.H);
            Sticker(holder, "Body", box.W / 2, box.H / 2 - 4, box.W, box.H - 8, 44, Color.white, 8, A.C, 0.04f);
            Behind(holder);
            Log.Add("panel " + p.name);
        }

        /// <summary>A menu row: soft lavender sticker, a round coloured icon on the left, the label after it.</summary>
        private static void MenuRow(Transform row, Sprite icon, string glyph, float y)
        {
            if (row == null) return;
            var rrt = (RectTransform)row;
            rrt.anchoredPosition = new Vector2(0, y);
            rrt.sizeDelta = new Vector2(372, 100);
            var sep = row.Find("separator");
            if (sep != null) sep.gameObject.SetActive(false);
            var box = Prepare(row);
            var holder = Node(box, StickerName, box.W / 2, box.H / 2, box.W, box.H);
            var face = Sticker(holder, "Body", box.W / 2, box.H / 2 - 3, box.W, box.H - 10, 32, Pal.LavSoft, 6, A.C, 0.06f);
            var dot = Circle(holder, "Dot", Pal.LavDeep, 54, box.H / 2 - 3, 64);
            // The icon sits in the dot itself, so it is centred exactly.
            if (glyph != null)
            {
                var g = Txt(dot, glyph, FontXB, 28, Color.white, 32, 31, 64, 64);
                g.gameObject.name = "Glyph";
            }
            else if (icon != null) Img(dot, "Icon", icon, 32, 32, 34, 34, A.C, Color.white);
            Behind(holder);
            var old = row.Find("icon");
            if (old != null) old.gameObject.SetActive(false);
            foreach (var text in row.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.name == "Glyph") continue;
                var trt = text.rectTransform;
                trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 0.5f);
                trt.anchoredPosition = new Vector2(46, -3);
                trt.sizeDelta = new Vector2(250, 60);
                text.alignment = TextAlignmentOptions.MidlineLeft;
                text.enableAutoSizing = true;
                text.fontSizeMin = 22;
                text.fontSizeMax = 34;
            }
            Target(row, face);
            Log.Add("row " + row.name.Trim());
        }

        /// <summary>The «A» at an end of the size slider becomes a round button that steps it.</summary>
        private static void StepButton(Transform t, Slider slider, float step, float letter)
        {
            if (t == null) return;
            var rt = (RectTransform)t;
            rt.sizeDelta = new Vector2(96, 96);
            if (t.GetComponent<Button>() == null) t.gameObject.AddComponent<Button>();
            RoundAt(t, null, Pal.LavSoft, Pal.LavDeep, 0.5f, 88);
            var s = t.GetComponent<SliderStep>();
            if (s == null) s = t.gameObject.AddComponent<SliderStep>();
            s.slider = slider;
            s.step = step;
            foreach (var text in t.GetComponentsInChildren<TMP_Text>(true))
            {
                text.text = "A";
                text.enableAutoSizing = false;
                text.fontSize = letter;
                text.alignment = TextAlignmentOptions.Center;
                var trt = text.rectTransform;
                trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 0.5f);
                trt.anchoredPosition = new Vector2(0, 2);
                trt.sizeDelta = new Vector2(88, 80);
            }
        }

        /// <summary>Thick rounded track and fill, a big white knob with a crayon ring.</summary>
        private static void CrayonSlider(Slider slider)
        {
            var rt = (RectTransform)slider.transform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, 48);
            float bar = 48 * 0.5f;
            foreach (var (path, color) in new[] { ("Background", Pal.Lav), ("Fill Area/Fill", Pal.LavDeep) })
            {
                var t = slider.transform.Find(path);
                if (t == null) continue;
                var img = t.GetComponent<Image>();
                img.sprite = Shapes.Rounded;
                img.type = Image.Type.Sliced;
                img.color = color;
                img.pixelsPerUnitMultiplier = Shapes.RoundedRadius / (bar / 2);
            }
            var handle = slider.handleRect;
            if (handle == null) return;
            var old = handle.Find("Knob");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            handle.GetComponent<Image>().color = new Color(1, 1, 1, 0);
            var hb = new Box { Rt = handle, W = handle.rect.width, H = handle.rect.height };
            var knob = Node(hb, "Knob", hb.W / 2, hb.H / 2, 64, 64);
            Shadow(knob, 32, 36, 54, 54, 0.18f, 6);
            var face = Circle(knob, "Face", Color.white, 32, 32, 64);
            OutlineRound(face);
            Log.Add("slider");
        }

        /// <summary>The reading screen's panels pop in instead of snapping on (PopIn).</summary>
        private static void PopPanels()
        {
            var reading = Find("ReadingScreen", "ContentGroup");
            if (reading == null) return;
            var screen = reading.GetComponentInParent<global::FairyTales.UI.Core.BaseScreen>(true);
            var so = new SerializedObject(screen);
            foreach (var field in new[] { "settingsPanel", "textSizePanel", "volumePanel" })
            {
                var go = so.FindProperty(field)?.objectReferenceValue as GameObject;
                if (go == null) { Log.Add("no " + field); continue; }
                if (go.GetComponent<PopIn>() == null) go.AddComponent<PopIn>();
                Log.Add("pop " + go.name);
            }
            // The dim behind the menu fades in rather than snapping (no growing: it fills the screen).
            if (so.FindProperty("settingsOverlay")?.objectReferenceValue is Component overlay)
            {
                var pop = overlay.GetComponent<PopIn>();
                if (pop == null) pop = overlay.gameObject.AddComponent<PopIn>();
                pop.from = 1f;
                pop.duration = 0.22f;
                Log.Add("fade " + overlay.name);
            }
            // The contents: its pages grow in a little under the popup's own fade.
            var toc = Find("ReadingScreen", "TableOfContents/Panel");
            if (toc != null)
            {
                var pop = toc.GetComponent<PopIn>();
                if (pop == null) pop = toc.gameObject.AddComponent<PopIn>();
                pop.from = 0.92f;
                pop.duration = 0.34f;
                Log.Add("pop contents");
            }
        }

        // ─────────────────────────── fonts ───────────────────────────

        private static void Fonts()
        {
            // Over pictures: a thick dark outline and a soft drop under it, readable on any page.
            _titleMat = TextMat("TitleOutline", Pal.Outline, 0.55f, 0.3f, true);
            FaceMats.Clear();
            int n = 0;
            foreach (var t in Resources.FindObjectsOfTypeAll<TMP_Text>())
            {
                if (!t.gameObject.scene.IsValid() || !OnTaleScreen(t.transform) || t.name == "Glyph") continue;
                Restyle(t);
                n++;
            }
            // The tale cards (Prefabs/UI/TaleCard) keep their book covers with the old title
            // font and badges: the user likes them as they are (2026-11-30).
            Log.Add("fonts " + n);
        }

        private static bool OnTaleScreen(Transform t)
        {
            for (var s = t; s != null; s = s.parent)
                if (System.Array.IndexOf(TaleScreens, s.name) >= 0
                    && s.GetComponent<global::FairyTales.UI.Core.BaseScreen>() != null) return true;
            return false;
        }

        /// <summary>
        /// TT Rounds by role, like the lessons: ExtraBold on buttons (white on a coloured
        /// face, ink on a white one), ExtraBold white with the dark title outline over
        /// pictures and dark panels, Bold ink for the rest. Input fields keep their colours.
        /// </summary>
        private static void Restyle(TMP_Text t)
        {
            t.fontStyle &= ~FontStyles.Bold;
            t.enableVertexGradient = false;
            var face = StickerFace(t.transform);
            if (face != null && t.GetComponentInParent<Button>(true) == null)
            {
                // Text on a card that isn't a button: the page text of a tale.
                Set(t, FontB, null);
                t.color = Pal.Ink;
            }
            else if (face != null)
            {
                // White on a coloured face gets an outline of a darker shade of that colour.
                bool light = Light(face.color);
                Set(t, FontXB, light ? null : FaceMat(face.color));
                t.color = light ? Pal.Ink : Color.white;
            }
            else if (t.GetComponentInParent<TMP_InputField>(true) != null) Set(t, FontB, null);
            else if (Light(t.color)) Set(t, FontXB, _titleMat);
            else
            {
                Set(t, FontB, null);
                t.color = Pal.Ink;
            }
        }

        private static void Set(TMP_Text t, TMP_FontAsset font, Material mat)
        {
            t.font = font;
            t.fontSharedMaterial = mat != null ? mat : font.material;
        }

        private static readonly Dictionary<Color, Material> FaceMats = new();

        private static Material FaceMat(Color face)
        {
            if (!FaceMats.TryGetValue(face, out var m))
                FaceMats[face] = m = TextMat("TextOn_" + ColorUtility.ToHtmlStringRGB(face), Pal.Darker(face, 0.6f), 0.4f, 0.16f, false);
            return m;
        }

        /// <summary>A TT Rounds ExtraBold material with an outline (and a drop under it), saved in Shapes; rerun-safe.</summary>
        private static Material TextMat(string name, Color outline, float width, float dilate, bool underlay)
        {
            var path = $"{Shapes.Dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(FontXB.material);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = FontXB.material.shader;
            m.CopyPropertiesFromMaterial(FontXB.material);
            m.shaderKeywords = new string[0];
            m.EnableKeyword("OUTLINE_ON");
            m.SetColor("_OutlineColor", outline);
            m.SetFloat("_OutlineWidth", width);
            m.SetFloat("_OutlineSoftness", 0f);
            m.SetFloat("_FaceDilate", dilate);
            if (underlay)
            {
                m.EnableKeyword("UNDERLAY_ON");
                m.SetColor("_UnderlayColor", new Color(outline.r, outline.g, outline.b, 0.7f));
                m.SetFloat("_UnderlayOffsetX", 0.3f);
                m.SetFloat("_UnderlayOffsetY", -1.4f);
                m.SetFloat("_UnderlayDilate", 0.8f);
                m.SetFloat("_UnderlaySoftness", 0.2f);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static bool Light(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f > 0.72f;

        /// <summary>The face of the sticker drawn on the button this text belongs to, if any.</summary>
        private static Image StickerFace(Transform t)
        {
            for (var s = t.parent; s != null; s = s.parent)
            {
                var sticker = s.Find(StickerName);
                if (sticker == null) continue;
                var face = sticker.Find("Face") ?? sticker.Find("Body/Face");
                return face != null ? face.GetComponent<Image>() : null;
            }
            return null;
        }

        /// <summary>White pill with a crayon outline (the page counter).</summary>
        private static void Pill(string screen, string path, Color text)
        {
            var t = Find(screen, path);
            if (t == null) return;
            var box = Prepare(t);
            float w = Mathf.Max(box.W, 150), h = box.H * 0.92f;
            var holder = Node(box, StickerName, box.W / 2, box.H / 2, box.W, box.H);
            Sticker(holder, "Body", box.W / 2, box.H / 2, w, h, h / 2, Color.white, 6, A.C, 0.04f);
            Behind(holder);
            Recolor(t, text);
            Log.Add("pill " + t.name);
        }
    }
}
