using System.Collections;
using FairyTales.Diagnostics;
using FairyTales.UI.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons.Play
{
    /// <summary>
    /// A simple game inside the app (plan stage 4): the home's card opens it, it plays the game's next level on
    /// a <see cref="PlayStage"/> and goes back home after the sticker flies into the album. Built by
    /// PlayScreenBuilder; the stage itself is made at run time, a new one for every level.
    ///
    /// The stage was tuned in the lab on a 1920×1080 canvas matched by height; the app's canvas is
    /// 1080×1920 matched half-way. So the stage sits in a host that is always 1080 units tall and scaled
    /// to the screen — every level, bubble and sticker looks the same as in the lab videos.
    /// </summary>
    public class PlayScreen : BaseScreen
    {
        public const float StageHeight = 1080f;

        public RectTransform host;
        public Button back;
        public TMP_FontAsset arabicFont;
        public Sprite micSprite;

        private PlayGame _game;
        private string _level;
        private PlayStage _stage;
        private float _started;
        private bool _bound;

        public PlayStage Stage => _stage;

        /// <summary>Opens the game's next level. False when the game or its level is missing.</summary>
        public static bool Open(string gameId)
        {
            var sm = FindAnyObjectByType<ScreenManager>();
            var screen = sm != null ? sm.Get<PlayScreen>() : null;
            var game = PlayGames.Find(gameId);
            if (screen == null || game == null || PlayGames.NextLevel(game) == null) return false;
            screen._game = game;
            screen._level = PlayGames.NextLevel(game);
            Analytics.Log("play_open", ("game", game.id), ("level", screen._level));
            sm.Show<PlayScreen>();
            return true;
        }

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
            back.onClick.AddListener(Leave);
        }

        protected override void OnShown()
        {
            Bind();
            // The stage starts once the screen is in place: its first frame is the level's opening shot.
            if (_stage == null && _game != null) StartLevel();
        }

        protected override void OnHidden() => Clear();

        private void StartLevel()
        {
            Clear();
            var go = new GameObject("Stage", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(host, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            // Set before the stage's Start (next frame) reads them.
            _stage = go.AddComponent<PlayStage>();
            _stage.level = PlayGame.LevelPath(_level);
            _stage.handSprite = null; // the touch point until the hand is drawn again (stage 2)
            _stage.arabicFont = arabicFont;
            _stage.micSprite = micSprite;
            _stage.Completed += OnCompleted;
            _started = Time.unscaledTime;
            back.transform.SetAsLastSibling();
        }

        private void OnCompleted()
        {
            PlayGames.MarkDone(_game);
            Analytics.Log("play_done", ("game", _game.id), ("level", _level),
                ("seconds", Mathf.RoundToInt(Time.unscaledTime - _started)));
            StartCoroutine(HomeSoon());
        }

        private IEnumerator HomeSoon()
        {
            yield return new WaitForSeconds(1.2f);
            GoHome();
        }

        private void Leave()
        {
            if (_stage != null && !_stage.Finished)
                Analytics.Log("play_leave", ("game", _game?.id), ("level", _level),
                    ("seconds", Mathf.RoundToInt(Time.unscaledTime - _started)));
            GoHome();
        }

        private void GoHome()
        {
            var sm = FindAnyObjectByType<ScreenManager>();
            if (sm != null) sm.ShowHome();
        }

        private void Clear()
        {
            StopAllCoroutines();
            if (_stage == null) return;
            _stage.Completed -= OnCompleted;
            Destroy(_stage.gameObject);
            _stage = null;
        }

        private void LateUpdate()
        {
            if (host == null) return;
            var area = ((RectTransform)host.parent).rect;
            if (area.height <= 0f) return;
            float k = area.height / StageHeight;
            var size = new Vector2(area.width / k, StageHeight);
            if (host.sizeDelta != size) host.sizeDelta = size;
            if (!Mathf.Approximately(host.localScale.x, k)) host.localScale = new Vector3(k, k, 1f);
        }
    }
}
