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
                    EditorGUILayout.HelpBox("Outline uses the mask's baked border. Default circles offer pre-generated thickness choices below; custom masks keep their own baked width and must contain green-channel border data.",MessageType.Info);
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
                if(atlasPicker.SupportsCircleOutlineThickness(targets))
                {
                    if(!atlasPicker.CircleOutlineThicknessSpritesReady)
                    {
                        EditorGUILayout.HelpBox("Pre-baked circle outline masks are not created yet.",MessageType.Info);
                        if(GUILayout.Button("Create Circle Outline Sprites"))atlasPicker.CreateCircleOutlineThicknessSprites();
                    }
                    else
                    {
                        bool mixedThickness;
                        int currentThickness=atlasPicker.CurrentCircleOutlineThickness(targets,out mixedThickness);
                        bool previousMixed=EditorGUI.showMixedValue;
                        EditorGUI.showMixedValue=mixedThickness;
                        EditorGUI.BeginChangeCheck();
                        int nextThickness=ModularUIEffects.DesignerDropdown.IntPopup("Circle Outline Thickness",currentThickness,
                            new[]{"2 px","4 px","6 px (Default)","8 px","12 px"},new[]{2,4,6,8,12});
                        if(EditorGUI.EndChangeCheck())atlasPicker.ApplyCircleOutlineThickness(targets,nextThickness);
                        EditorGUI.showMixedValue=previousMixed;
                        EditorGUILayout.HelpBox("Selects a pre-generated 256 × 256 mask. Thickness is baked in the Editor; no runtime thickness calculation or extra shader pass.",MessageType.None);
                    }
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
