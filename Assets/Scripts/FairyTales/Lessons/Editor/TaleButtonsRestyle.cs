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

            // Library: home / settings / mail in the corner, «Открыть все истории».
            Round("LibraryScreen", "TopBar/GameObject (1)/LeftButtons/BtnHome", Shapes.Home, Color.white, Pal.MintDark, 0.5f);
            Round("LibraryScreen", "TopBar/GameObject (1)/LeftButtons/BtnSettings", Shapes.Gear, Color.white, Pal.LavDeep, 0.5f);
            Round("LibraryScreen", "TopBar/GameObject (1)/LeftButtons/BtnMail", mail, Color.white, Pal.Rose, 0.5f);
            Raised("LibraryScreen", "TopBar/GameObject (1)/BtnUnlockAll", Pal.LavDeep, 0.74f, 0.46f, Color.white);

            // Tale card: back, «Читать» / «Слушать», the voice cards, «Начать» (parent voice).
            Round("TaleDetailScreen", "MainPanel/UpperTab/BtnBack", Shapes.Home, Color.white, Pal.MintDark, 0.5f);
            Round("TaleDetailScreen", "TopBar/BtnBack", Shapes.Arrow, Color.white, Pal.Sub, 0.42f);
            Card("TaleDetailScreen", "MainPanel/container/btns/BtnRead", Pal.Rose, 0.86f, 0.8f, Color.white);
            Card("TaleDetailScreen", "MainPanel/container/btns/BtnListen", Color.white, 0.92f, 0.88f, Pal.Ink, "btn img");
            foreach (var v in new[] { "BtnVoiceMale", "BtnVoiceFemale", "BtnVoiceParent" })
                Card("TaleDetailScreen", "VoicePanel/VoiceCards/" + v, Color.white, 0.92f, 0.88f, Pal.Ink);
            Raised("TaleDetailScreen", "ParentPanel/Content/NewRecordCard/BtnStart", Pal.Rose, 0.94f, 0.66f, Color.white);

            // Reading: home, page count, contents, the page arrows, the contents' close.
            Round("ReadingScreen", "ContentGroup/TopBar/GameObject/BtnBack", Shapes.Home, Color.white, Pal.MintDark, 0.5f);
            Pill("ReadingScreen", "ContentGroup/TopBar/GameObject/page count", Pal.Ink);
            Round("ReadingScreen", "ContentGroup/TopBar/cont/BtnTOC", list, Color.white, Pal.Sub, 0.44f, 112);
            Round("ReadingScreen", "ContentGroup/GameObject/BtnPrev", Shapes.Arrow, Color.white, Pal.Sub, 0.42f, 112);
            Round("ReadingScreen", "ContentGroup/GameObject/BtnNext", Shapes.Arrow, Pal.Rose, Color.white, 0.42f, 112, flip: true);
            Round("ReadingScreen", "TableOfContents/BtnClose", Shapes.Cross, Color.white, Pal.Sub, 0.4f);

            // Narration setup and progress.
            Round("NarrationSetupScreen", "safe area/BtnBack", Shapes.Arrow, Color.white, Pal.Sub, 0.42f);
            Raised("NarrationSetupScreen", "GameObject/Cont/tab/BtnRecordNew", Pal.Rose, 0.86f, 0.56f, Color.white);
            Round("NarrationProgressScreen", "SafeArea/BtnBack", Shapes.Cross, Color.white, Pal.Sub, 0.4f);
            Raised("NarrationProgressScreen", "BtnDone", Pal.Rose, 0.86f, 0.5f, Color.white);

            // The menu-music buttons have nothing to mute any more. The screens switch them
            // back on by code, so they are faded out and taken out of the layout instead.
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                if (t.gameObject.scene.IsValid() && t.name.StartsWith("BtnMusic") && t.GetComponent<Button>() != null)
                    Mute(t);

            TextCard();
            Fonts();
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
        private static void Round(string screen, string path, Sprite icon, Color bg, Color fg, float iconScale,
            float d = 0, bool flip = false)
        {
            var t = Find(screen, path);
            if (t == null) return;
            var box = Prepare(t);
            if (d <= 0) d = Mathf.Min(box.W, box.H) * 0.86f;
            var holder = Node(box, StickerName, box.W / 2, box.H / 2, box.W, box.H);
            Shadow(holder, box.W / 2, box.H / 2, d * 0.8f, d * 0.8f, 0.14f, 8);
            var face = Circle(holder, "Face", bg, box.W / 2, box.H / 2, d);
            var iconBox = Img(face, "Icon", icon, d / 2, d / 2, d * iconScale, d * iconScale, A.C, fg);
            if (flip) iconBox.Rt.localRotation = Quaternion.Euler(0, 0, 180);
            OutlineRound(face);
            if (d > Mathf.Min(box.W, box.H))
            {
                var pad = Node(holder, "Hit", box.W / 2, box.H / 2, d + 30, d + 30);
                AddImage(pad, null, new Color(1, 1, 1, 0)).raycastTarget = true;
            }
            // A button turned upside down (the old «back» arrow was the «next» one rotated)
            // keeps its drawing upright.
            if (Mathf.Abs(Mathf.DeltaAngle(t.localEulerAngles.z, 180f)) < 1f) holder.Rt.localRotation = Quaternion.Euler(0, 0, 180);
            Behind(holder);
            // The old drawing's own icon child, if it had one, gives way to ours.
            var oldIcon = t.Find("Icon");
            if (oldIcon != null) oldIcon.gameObject.SetActive(false);
            Target(t, face);
            Log.Add("round " + t.name);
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

        private static void Mute(Transform t)
        {
            var group = t.GetComponent<CanvasGroup>();
            if (group == null) group = t.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.interactable = false;
            group.blocksRaycasts = false;
            var le = t.GetComponent<LayoutElement>();
            if (le == null) le = t.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            Log.Add("muted " + t.name);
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
            Behind(holder);
            Log.Add("text card");
        }

        // ─────────────────────────── panels ───────────────────────────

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
        }

        // ─────────────────────────── fonts ───────────────────────────

        private static void Fonts()
        {
            _titleMat = AssetDatabase.LoadAssetAtPath<Material>($"{Shapes.Dir}/TitleOutline.mat");
            int n = 0;
            foreach (var t in Resources.FindObjectsOfTypeAll<TMP_Text>())
            {
                if (!t.gameObject.scene.IsValid() || !OnTaleScreen(t.transform)) continue;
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
                Set(t, FontXB, null);
                t.color = Light(face.color) ? Pal.Ink : Color.white;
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
