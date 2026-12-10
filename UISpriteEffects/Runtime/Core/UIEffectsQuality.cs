using UnityEngine;

namespace ModularUIEffects
{
    public enum UIEffectsQualityLevel { Low, Medium, High }

    [ExecuteAlways, DisallowMultipleComponent]
    [AddComponentMenu("UI/Effects/Modular UI Quality")]
    public sealed class UIEffectsQuality : MonoBehaviour
    {
        public UIEffectsQualityLevel quality = UIEffectsQualityLevel.Low;
        static UIEffectsQuality active;
        public static UIEffectsQualityLevel Current => active != null && active.isActiveAndEnabled ? active.quality : UIEffectsQualityLevel.High;
        public static int ParticleLimit => Current == UIEffectsQualityLevel.Low ? 15 : Current == UIEffectsQualityLevel.Medium ? 40 : 16000;
        public static float Interval => Current == UIEffectsQualityLevel.Low ? 1f/15 : Current == UIEffectsQualityLevel.Medium ? 1f/30 : 0;
        void OnEnable() { active = this; }
        void OnDisable() { if (active == this) active = null; }
        public void SetQuality(UIEffectsQualityLevel level) { quality = level; }
    }
}
