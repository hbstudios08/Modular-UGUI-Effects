using System.Linq;
using UnityEditor;
using UnityEditor.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [CustomEditor(typeof(Slider)), CanEditMultipleObjects]
    public sealed class ModularUINativeSliderInspector : SelectableEditor
    {
        Editor linearEditor;

        protected override void OnDisable()
        {
            if (linearEditor) DestroyImmediate(linearEditor);
            base.OnDisable();
        }

        public override void OnInspectorGUI()
        {
            var sliders = targets.OfType<Slider>().ToArray();
            if (sliders.Length == 0) return;
            int radialCount = sliders.Count(IsRadial);
            if (radialCount == 0)
            {
                CreateCachedEditor(targets, typeof(SliderEditor), ref linearEditor);
                linearEditor.OnInspectorGUI();
                return;
            }
            if (linearEditor) { DestroyImmediate(linearEditor); linearEditor = null; }
            base.OnInspectorGUI();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Layout", radialCount == sliders.Length ? "Radial" : "Mixed");
            if (radialCount != sliders.Length)
                EditorGUILayout.HelpBox("Select linear sliders separately to edit their direction and RectTransform references.", MessageType.Info);

            DrawFloat("Min Value", sliders, s => s.minValue, (s, v) => s.minValue = v,
                (s, v) => (s.wholeNumbers ? Mathf.Round(v) : v) < s.maxValue);
            DrawFloat("Max Value", sliders, s => s.maxValue, (s, v) => s.maxValue = v,
                (s, v) => (s.wholeNumbers ? Mathf.Round(v) : v) > s.minValue);

            bool whole = sliders[0].wholeNumbers;
            bool mixed = sliders.Any(s => s.wholeNumbers != whole);
            bool previousMixed = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = mixed;
            EditorGUI.BeginChangeCheck();
            bool nextWhole = EditorGUILayout.Toggle("Whole Numbers", whole);
            bool wholeChanged = EditorGUI.EndChangeCheck();
            EditorGUI.showMixedValue = previousMixed;
            if (wholeChanged)
                Apply(sliders, "Change Slider Whole Numbers", s => s.wholeNumbers = nextWhole);

            float min = sliders[0].minValue, max = sliders[0].maxValue;
            float value = sliders[0].value;
            bool commonRange = max > min && sliders.All(s => s.minValue == min && s.maxValue == max);
            EditorGUI.showMixedValue = sliders.Any(s => s.value != value);
            EditorGUI.BeginChangeCheck();
            float nextValue = commonRange ? EditorGUILayout.Slider("Value", value, min, max) : EditorGUILayout.FloatField("Value", value);
            bool valueChanged = EditorGUI.EndChangeCheck();
            EditorGUI.showMixedValue = previousMixed;
            if (valueChanged && IsFinite(nextValue))
                Apply(sliders, "Change Slider Value", s => s.value = nextValue);

            EditorGUILayout.Space();
            serializedObject.Update();
            var evt = serializedObject.FindProperty("m_OnValueChanged");
            if (evt != null) EditorGUILayout.PropertyField(evt, true);
            else EditorGUILayout.HelpBox("The native Slider event property was not found in this Unity version.", MessageType.Warning);
            serializedObject.ApplyModifiedProperties();
        }

        static bool IsRadial(Slider slider)
        {
            var range = slider.GetComponent<ModularUIRangeControl>();
            return range && range.IsRadial;
        }

        static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        static void DrawFloat(string label, Slider[] sliders, System.Func<Slider, float> read,
            System.Action<Slider, float> write, System.Func<Slider, float, bool> valid)
        {
            float current = read(sliders[0]);
            bool previousMixed = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = sliders.Any(s => read(s) != current);
            EditorGUI.BeginChangeCheck();
            float next = EditorGUILayout.DelayedFloatField(label, current);
            bool changed = EditorGUI.EndChangeCheck();
            EditorGUI.showMixedValue = previousMixed;
            if (changed && IsFinite(next) && sliders.All(s => valid(s, next)))
                Apply(sliders, "Change Slider " + label, s => write(s, next));
        }

        static void Apply(Slider[] sliders, string label, System.Action<Slider> change)
        {
            Undo.RecordObjects(sliders, label);
            foreach (var slider in sliders)
            {
                change(slider);
                EditorUtility.SetDirty(slider);
                PrefabUtility.RecordPrefabInstancePropertyModifications(slider);
            }
        }
    }
}
