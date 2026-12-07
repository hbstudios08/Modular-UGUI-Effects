using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    public enum BevelStyle { Inner, Outer, Emboss, Pillow, Chisel, Engrave }
    [Serializable, Preserve] public sealed class BevelEffect : SpriteEffectModule
    {
        public override string Id => "bevel";
        public BevelStyle style = BevelStyle.Inner;
        [Range(0,32)] public float thickness = 6;
        [Range(0,1)] public float depth = .75f;
        [Range(0,1)] public float softness = .3f;
        [Range(0,360)] public float lightAngle = 135;
        public Color highlightColor = new Color(1,.96f,.72f);
        public Color shadowColor = new Color(.32f,.16f,.02f);
        public override float Padding => style == BevelStyle.Outer || style == BevelStyle.Emboss ? Mathf.Clamp(thickness,0,32) : 0;
        public override void Apply(Material m,float time,bool active)
        {
            m.SetVector("_BevelParams",new Vector4(active?Mathf.Clamp(thickness,0,32):0,Mathf.Clamp01(depth),Mathf.Clamp01(softness),(int)style));
            m.SetFloat("_BevelAngle",lightAngle*Mathf.Deg2Rad);
            m.SetColor("_BevelHighlight",highlightColor); m.SetColor("_BevelShadow",shadowColor);
        }
    }
}
