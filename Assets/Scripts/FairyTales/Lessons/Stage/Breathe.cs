using DG.Tweening;
using UnityEngine;

namespace FairyTales.Lessons.Stage
{
    /// <summary>Gentle idle breathing for a still stage layer (an animal, a prop). Pivot at the feet.</summary>
    public class Breathe : MonoBehaviour
    {
        public float period = 3.6f;
        [Range(0f, 0.04f)] public float amount = 0.01f;

        private void OnEnable()
        {
            transform.localScale = Vector3.one;
            transform.DOKill();
            transform.DOScale(new Vector3(1f + amount * 0.4f, 1f + amount, 1f), period * 0.5f)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetDelay(Random.Range(0f, 1f));
        }

        private void OnDisable()
        {
            transform.DOKill();
            transform.localScale = Vector3.one;
        }
    }
}
