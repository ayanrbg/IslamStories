using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons.Stage
{
    /// <summary>
    /// The cast board (Nooria/Dev/Cast Scene): the whole family stands in one row, hops in, then
    /// each hero in turn waves and talks; a tap on a hero makes them jump. The row shrinks to fit
    /// narrow screens (iPad 4:3) so nobody is cut by the screen edge.
    /// </summary>
    public class CastDemo : MonoBehaviour
    {
        public RectTransform row;
        public List<CharacterRig> heroes = new();
        [Tooltip("Width of the row in stage units at scale 1.")]
        public float rowWidth = 2300f;

        private void Start()
        {
            Fit();
            for (int i = 0; i < heroes.Count; i++)
            {
                var h = heroes[i];
                var b = h.Body.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { h.Say(0.9f); h.Jump(); });
                h.Enter(new Vector2(0f, -40f), 2, 0.5f).SetDelay(i * 0.12f);
            }
            StartCoroutine(Greet());
        }

        private IEnumerator Greet()
        {
            yield return new WaitForSeconds(1.2f);
            while (true)
            {
                foreach (var h in heroes)
                {
                    h.Say(1.3f);
                    if (h.HasArms) h.Wave(2); else h.Jump(0.08f, 0.5f);
                    yield return new WaitForSeconds(1.5f);
                }
                foreach (var h in heroes) h.Jump(0.12f);
                yield return new WaitForSeconds(2f);
            }
        }

        private void OnRectTransformDimensionsChange() => Fit();

        private void Fit()
        {
            if (row == null) return;
            var parent = (RectTransform)row.parent;
            float k = Mathf.Min(1f, (parent.rect.width - 80f) / rowWidth);
            row.localScale = new Vector3(k, k, 1f);
        }
    }
}
