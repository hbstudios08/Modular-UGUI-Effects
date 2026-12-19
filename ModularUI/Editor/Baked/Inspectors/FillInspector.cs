using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class UIBakedSpriteInspector
    {
        void DrawFillSection()
        {
            if(EffectHeader(ref fillOpen,"Fill & Gradient"))
            {
                using(new EditorGUI.IndentLevelScope())
                {
                    Heading("Base Fill");
                    DrawFillColor();
                    DrawFillAlpha();
                    Fields("fillBrightness","fillSaturation");
                    Heading("Gradient");
                    DrawGradient("fillGradient");
                }
            }
        }

        void DrawFillColor()
        {
            var first=(UIBakedSprite)target;
            var color=first.FillColor;
            bool mixed=false;
            foreach(var obj in targets)if(((UIBakedSprite)obj).FillColor!=color){mixed=true;break;}
            EditorGUI.showMixedValue=mixed;
            EditorGUI.BeginChangeCheck();
            var next=EditorGUILayout.ColorField("Fill Color",color);
            bool changed=EditorGUI.EndChangeCheck();EditorGUI.showMixedValue=false;
            if(!changed)return;
            foreach(var obj in targets)
            {
                var t=(UIBakedSprite)obj;var image=t.GetComponent<UnityEngine.UI.Image>();
                if(!image)continue;
                Undo.RecordObjects(new Object[]{t,image},"Change Fill Color");
                t.FillColor=next;Persist(t,image);
            }
        }
        void DrawFillAlpha()
        {
            float alpha=((UIBakedSprite)target).FillAlpha;
            bool mixed=false;
            foreach(var obj in targets)if(!Mathf.Approximately(((UIBakedSprite)obj).FillAlpha,alpha)){mixed=true;break;}
            bool previousMixed=EditorGUI.showMixedValue;
            EditorGUI.showMixedValue=mixed;
            EditorGUI.BeginChangeCheck();
            float next=EditorGUILayout.Slider(new GUIContent("Fill Alpha","Overall opacity of the graphic, including border and lighting."),alpha,0f,1f);
            bool changed=EditorGUI.EndChangeCheck();EditorGUI.showMixedValue=previousMixed;
            if(!changed)return;
            foreach(var obj in targets)
            {
                var t=(UIBakedSprite)obj;var image=t.GetComponent<UnityEngine.UI.Image>();
                if(!image)continue;
                Undo.RecordObjects(new Object[]{t,image},"Change Fill Alpha");
                t.FillAlpha=next;Persist(t,image);
            }
        }

        void DrawGradientAlpha()
        {
            var bottom=serializedObject.FindProperty("fillGradient.bottom");
            if(bottom==null)return;
            float alpha=bottom.colorValue.a;
            bool mixed=false;
            foreach(var obj in targets)if(!Mathf.Approximately(((UIBakedSprite)obj).GradientAlpha,alpha)){mixed=true;break;}
            bool previousMixed=EditorGUI.showMixedValue;
            EditorGUI.showMixedValue=mixed;
            EditorGUI.BeginChangeCheck();
            float next=EditorGUILayout.Slider(new GUIContent("Gradient Alpha","Bottom/left endpoint opacity relative to Fill Alpha. 1 = same opacity as the fill; 0 = transparent at that endpoint."),alpha,0f,1f);
            bool changed=EditorGUI.EndChangeCheck();EditorGUI.showMixedValue=previousMixed;
            if(!changed)return;
            // Flush other serialized edits first, then preserve each selected object's RGB.
            serializedObject.ApplyModifiedProperties();
            Undo.RecordObjects(targets,"Change Gradient Alpha");
            foreach(var obj in targets)
            {
                var t=(UIBakedSprite)obj;
                t.GradientAlpha=next;
                EditorUtility.SetDirty(t);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            serializedObject.Update();
        }
        void DrawGradient(string path)
        {
            var mode=serializedObject.FindProperty(path+".mode");
            if(mode==null)return;
            EditorGUILayout.PropertyField(mode);
            bool nonSolid=mode.hasMultipleDifferentValues || mode.enumValueIndex!=(int)BakedGradientMode.Solid;
            bool angled=mode.hasMultipleDifferentValues || mode.enumValueIndex==(int)BakedGradientMode.Angled || mode.enumValueIndex==(int)BakedGradientMode.Metallic;
            bool metallic=mode.hasMultipleDifferentValues || mode.enumValueIndex==(int)BakedGradientMode.Metallic;
            if(nonSolid)
            {
                Fields(path+".bottom");
                if(path=="fillGradient")DrawGradientAlpha();
            }
            if(angled)Fields(path+".angle");
            if(metallic)Fields(path+".metallicStrength");
        }
    }
}
