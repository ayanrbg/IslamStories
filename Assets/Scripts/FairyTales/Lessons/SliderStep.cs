using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons
{
    /// <summary>
    /// A button at the end of a slider that moves it one step: the small «A» and the big «A»
    /// of the reading screen's text size panel, so a child can tap instead of dragging.
    /// Added in the scene by TaleButtonsRestyle; Islam Stories only.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class SliderStep : MonoBehaviour
    {
        public Slider slider;
        public float step = 0.15f;

        private void Awake() => GetComponent<Button>().onClick.AddListener(Step);

        private void Step()
        {
            if (slider == null) return;
            slider.value = Mathf.Clamp(slider.value + step, slider.minValue, slider.maxValue);
        }
    }
}
