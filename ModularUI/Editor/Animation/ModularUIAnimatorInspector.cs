using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ModularUIEffects;

namespace ModularUISprites
{
    [CustomEditor(typeof(ModularUIAnimator)), CanEditMultipleObjects]
    public sealed class ModularUIAnimatorInspector : Editor
    {
        SerializedProperty P(string name) => serializedObject.FindProperty(name);
        void Field(string name) => DesignerDropdown.EnumProperty(P(name));

        public override void OnInspectorGUI()
        {
            using(var theme=new ModularUIEffects.DesignerTheme.Scope(true,EditorGUIUtility.isProSkin))DrawThemedInspector();
        }
        void DrawThemedInspector()
        {
            serializedObject.Update();
            Field("preset");
            Field("trigger");
            Field("duration");
            Field("delay");
            Field("unscaledTime");
            Field("loop");
            if (P("loop").boolValue || P("loop").hasMultipleDifferentValues) Field("loopInterval");

            var mode = (UIAnimationPreset)P("preset").enumValueIndex;
            bool mixed = P("preset").hasMultipleDifferentValues;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Animation Settings", EditorStyles.boldLabel);
            if (mixed || (mode != UIAnimationPreset.Pop && mode != UIAnimationPreset.Bounce &&
                          mode != UIAnimationPreset.Pulse && mode != UIAnimationPreset.Shake)) Field("easing");
            if (mixed || mode == UIAnimationPreset.Scale || mode == UIAnimationPreset.Pop || mode == UIAnimationPreset.Bounce) Field("startScale");
            if (mixed || mode == UIAnimationPreset.Slide) Field("slideOffset");
            if (mixed || mode == UIAnimationPreset.Pulse) Field("pulseAmount");
            if (mixed || mode == UIAnimationPreset.Shake) { Field("shakeAmount"); Field("shakeCycles"); }
            if (mixed || mode == UIAnimationPreset.Rotate) Field("rotationAngle");
            if (mixed || (mode != UIAnimationPreset.Fade && mode != UIAnimationPreset.Pulse && mode != UIAnimationPreset.Shake)) Field("fadeWithMotion");
            EditorGUILayout.Space();
            Field("onCompleted");
            serializedObject.ApplyModifiedProperties();

            if (targets.Length == 1)
            {
                var animator = (ModularUIAnimator)target;
                if (animator.Trigger == UIAnimationTrigger.OnButtonClick && animator.GetComponent<Button>() == null)
                    EditorGUILayout.HelpBox("Button trigger requires a Button on this object. For other UI elements, call Play using a UnityEvent or script.", MessageType.Warning);
                if (mode == UIAnimationPreset.Slide || mode == UIAnimationPreset.Shake)
                    EditorGUILayout.HelpBox("If a Layout Group drives this object's position, animate a child RectTransform instead.", MessageType.Info);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Play Mode Preview", EditorStyles.boldLabel);
            if (!Application.isPlaying)
                EditorGUILayout.HelpBox("Enter Play Mode to preview. Saved scene and prefab poses are not modified by preview.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Play In")) Each(a => a.PlayIn());
                    if (GUILayout.Button("Play Out")) Each(a => a.PlayOut());
                    if (GUILayout.Button("Stop / Reset")) Each(a => a.Stop());
                }
                if (GUILayout.Button("Play Out & Hide")) Each(a => a.PlayOutAndHide());
            }
            if (targets.Length == 1 && ((ModularUIAnimator)target).IsPlaying)
                EditorGUILayout.LabelField("Playing", EditorStyles.miniLabel);
        }

        void Each(System.Action<ModularUIAnimator> action)
        {
            foreach (var item in targets)
            {
                var animator = (ModularUIAnimator)item;
                if (animator != null) action(animator);
            }
        }

        static GameObject[] MenuTargets(MenuCommand command)
        {
            var selected=Selection.gameObjects;
            var context=command?.context as GameObject;
            // A Hierarchy context click can provide a target before selection changes.
            if(context!=null && System.Array.IndexOf(selected,context)<0)
                return new[]{context};
            return selected;
        }

        static bool IsUIObject(GameObject go)
            => go!=null && !EditorUtility.IsPersistent(go) && go.scene.IsValid() &&
               go.GetComponent<RectTransform>()!=null;

        // Use the creation-menu group so the Hierarchy context menu includes this item.
        [MenuItem("GameObject/Modular UI/Add Component/Animate", false, 10)]
        static void AddAnimator(MenuCommand command)
        {
            foreach(var go in MenuTargets(command))
                if(IsUIObject(go) && go.GetComponent<ModularUIAnimator>()==null)
                    Undo.AddComponent<ModularUIAnimator>(go);
        }

        [MenuItem("GameObject/Modular UI/Add Component/Animate", true, 10)]
        static bool CanAddAnimator(MenuCommand command)
        {
            foreach(var go in MenuTargets(command))
                if(IsUIObject(go))return true;
            return false;
        }
    }
}
