using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class UIBakedSpriteInspector
    {
        void DrawShineSection()
        {
            if(EffectHeader(ref shineOpen,"Shine","shine.enabled"))
            {
                using(new EditorGUI.IndentLevelScope())
                {
                    var shine=serializedObject.FindProperty("shine");
                    Heading("Appearance");
                    RelativeFields(shine,"preset","region","intensity","width","angle");
                    Heading("Timing");
                    RelativeFields(shine,"duration","interval");
                    if(shine?.FindPropertyRelative("enabled") is SerializedProperty shineEnabled && !shineEnabled.boolValue)EditorGUILayout.LabelField("Disabled — settings retained",EditorStyles.miniLabel);
                }
            }
        }
    }
}
