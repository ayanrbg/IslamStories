using UnityEngine;

namespace FairyTales.Lessons
{
    /// <summary>
    /// A part of a shared step screen shown only in lessons or only in word games. Games speak
    /// to children who can't read (plan §2.14): their screens hide the lesson's captions and
    /// show icons instead. Hidden through a CanvasGroup, so a step that switches the object on
    /// and off itself (a hint, a praise) never brings it back by mistake.
    /// </summary>
    public class ShowInMode : MonoBehaviour
    {
        /// <summary>True — only in games; false — only in lessons.</summary>
        public bool games;

        public void Apply(bool gameMode)
        {
            if (!TryGetComponent<CanvasGroup>(out var group)) group = gameObject.AddComponent<CanvasGroup>();
            bool on = games == gameMode;
            group.alpha = on ? 1f : 0f;
            group.blocksRaycasts = on;
            group.interactable = on;
        }
    }
}
