using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class UIBakedSpriteInspector
    {
        void ApplyBorder(BakedBorderPreset preset)
        {
            Undo.RecordObjects(targets, "Apply Border Preset");
            foreach (var obj in targets)
            {
                var sprite = (UIBakedSprite)obj;
                sprite.ApplyBorderPreset(preset);
                EditorUtility.SetDirty(sprite);
                PrefabUtility.RecordPrefabInstancePropertyModifications(sprite);
            }
            serializedObject.Update();
            Repaint();
        }

        void DrawBorder()
        {
            EditorGUILayout.Space();
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                Heading("Border Core");
                foreach(var obj in targets)if(((UIBakedSprite)obj).OutlineOnly)
                {
                    EditorGUILayout.HelpBox("Outline uses the mask's baked border. Standard geometry masks support it; run Safe Migration if they are missing. A custom mask must contain green-channel border data. Thickness comes from the mask.",MessageType.Info);
                    break;
                }
                var first = ((UIBakedSprite)target).CurrentBorderPreset;
                bool mixed = false;
                foreach (var obj in targets)
                    if (((UIBakedSprite)obj).CurrentBorderPreset != first) { mixed = true; break; }
                if (GUILayout.Button("Border Preset: " + (mixed ? "Mixed" : first.ToString()), EditorStyles.popup))
                {
                    var menu = new GenericMenu();
                    foreach (BakedBorderPreset option in System.Enum.GetValues(typeof(BakedBorderPreset)))
                    {
                        if (option == BakedBorderPreset.Custom) continue;
                        var choice = option;
                        menu.AddItem(new GUIContent(choice.ToString()), !mixed && first == choice, () => ApplyBorder(choice));
                    }
                    menu.ShowAsContext();
                }
                EditorGUI.indentLevel++;
                try
                {
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("borderStrength"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("borderBrightness"));
                    Heading("Color & Gradient");
                    Fields("borderColor");
                    DrawGradient("borderGradient");
                }
                finally { EditorGUI.indentLevel--; }
            }
        }
    }
}
