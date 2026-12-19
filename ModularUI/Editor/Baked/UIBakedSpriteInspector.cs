using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    [CustomEditor(typeof(UIBakedSprite)), CanEditMultipleObjects]
    public sealed partial class UIBakedSpriteInspector : Editor
    {
        readonly BakedAtlasPicker atlasPicker = new BakedAtlasPicker();

        bool fillOpen, lightingOpen, borderOpen, shineOpen;

        void OnEnable() { EditorApplication.projectChanged += OnProjectChanged; }
        void OnDisable() { EditorApplication.projectChanged -= OnProjectChanged; }
        void OnProjectChanged() { atlasPicker.Invalidate(); Repaint(); }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.Space(3);
            EditorGUILayout.LabelField("Sprite & Style", EditorStyles.boldLabel);
            DrawAtlas();
            DrawStyleAndEffects();
        }

        internal void DrawAtlas() { atlasPicker.Draw(targets); }

        internal void DrawStyleAndEffects(System.Action afterStyle=null)
        {
            DrawPalette();
            afterStyle?.Invoke();
            serializedObject.Update();
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Baked Effects",EditorStyles.boldLabel);
            DrawFillSection();
            if(EffectHeader(ref borderOpen,"Border","borderEnabled"))
            {
                using(new EditorGUI.IndentLevelScope()) DrawBorder();
            }
            DrawBevelSection();
            DrawShineSection();
            serializedObject.ApplyModifiedProperties();
        }

        bool EffectHeader(ref bool open,string title,string toggle=null)
        {
            var enabled=toggle==null?null:toggle=="shine.enabled"?serializedObject.FindProperty("shine")?.FindPropertyRelative("enabled"):serializedObject.FindProperty(toggle);
            using(new EditorGUILayout.HorizontalScope())
            {
                open=EditorGUILayout.Foldout(open,title,true);
                if(enabled!=null)
                {
                    bool mixed=EditorGUI.showMixedValue;
                    EditorGUI.showMixedValue=enabled.hasMultipleDifferentValues;
                    EditorGUI.BeginChangeCheck();
                    bool value=EditorGUILayout.Toggle(enabled.boolValue,GUILayout.Width(20));
                    if(EditorGUI.EndChangeCheck()) { enabled.boolValue=value; if(value)open=true; }
                    EditorGUI.showMixedValue=mixed;
                }
            }
            return open && (title!="Border" || enabled==null || enabled.boolValue || enabled.hasMultipleDifferentValues);
        }
        static void Heading(string label) { EditorGUILayout.LabelField(label,EditorStyles.miniBoldLabel); }
        void Fields(params string[] names)
        {
            foreach(var name in names) { var p=serializedObject.FindProperty(name); if(p!=null) EditorGUILayout.PropertyField(p,false); }
        }
        static void RelativeFields(SerializedProperty parent,params string[] names)
        {
            foreach(var name in names)
            {
                var p=parent?.FindPropertyRelative(name);
                if(p!=null)EditorGUILayout.PropertyField(p,true);
                else EditorGUILayout.HelpBox("Missing setting: "+name,MessageType.Warning);
            }
        }
    }
}
