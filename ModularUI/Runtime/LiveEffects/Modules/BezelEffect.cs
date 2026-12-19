using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    [Serializable, Preserve] public sealed class BezelEffect : SpriteEffectModule
    {
        public override string Id => "bezel";
        [Range(0,32)] public float thickness = 10;
        public bool doubleBezel;
        public bool independentRings;
        [Range(.1f,32)] public float outerBorderThickness = 3;
        [Range(0,32)] public float borderSpacing = 7;
        [Range(.1f,32)] public float innerBorderThickness = 1.5f;
        [Range(0,1)] public float innerBorderOpacity = 1;
        public bool UsesIndependentRings => doubleBezel && independentRings;
        public float OuterWidth => Mathf.Clamp(outerBorderThickness,.1f,32);
        public float GapWidth => Mathf.Clamp(borderSpacing,0,32);
        public float InnerWidth => Mathf.Clamp(innerBorderThickness,.1f,32);
        public float TotalThickness => UsesIndependentRings ? OuterWidth+GapWidth+InnerWidth : Mathf.Clamp(thickness,0,32);
        public Color color = new Color(.85f,.58f,.12f);
        public Color highlightColor = new Color(1,.97f,.75f);
        public Color shadowColor = new Color(.36f,.17f,.01f);
        public override void Apply(Material m,float time,bool active)
        {
            float total=TotalThickness;
            bool custom=UsesIndependentRings;
            m.SetVector("_BezelParams",new Vector4(active?total:0,custom?2+Mathf.Clamp01(innerBorderOpacity):doubleBezel?1:0,custom?OuterWidth/total:0,custom?(OuterWidth+GapWidth)/total:0));
            m.SetColor("_BezelColor",color); m.SetColor("_BezelHighlight",highlightColor); m.SetColor("_BezelShadow",shadowColor);
        }
    }
}
