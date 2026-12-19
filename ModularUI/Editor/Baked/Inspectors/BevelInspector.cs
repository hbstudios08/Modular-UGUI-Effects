using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class UIBakedSpriteInspector
    {
        void DrawBevelSection()
        {
            if(EffectHeader(ref lightingOpen,"Bevel","bevelLightingEnabled"))
            {
                using(new EditorGUI.IndentLevelScope())
                {
                    Heading("Light Response");
                    Fields("highlightStrength","highlightColor","shadowStrength","lightingContrast");
                    Heading("Lighting Options");
                    Fields("adaptiveHighlights");
                }
            }
        }
    }
}
