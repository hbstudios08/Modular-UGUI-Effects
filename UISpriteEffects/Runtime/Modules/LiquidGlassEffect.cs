using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    [Serializable, Preserve] public sealed class LiquidGlassEffect : SpriteEffectModule
    {
        public override string Id => "liquid_glass";
        [Range(0,1)] public float strength = 1;
        [Range(0,1)] public float transparency = .72f;
        [Range(0,40)] public float refraction = 12;
        [Range(0,24)] public float frost = 5;
        [Range(.01f,.45f)] public float edgeWidth = .12f;
        [Range(0,.49f)] public float cornerRadius = .18f;
        [Range(0,2)] public float highlight = .85f;
        [Range(0,1)] public float tintStrength = .2f;
        public Color tint = new Color(.75f,.88f,1,1);
        [Range(0,5)] public float ripple = .4f;
        public float speed = .6f;
        public bool screenSpace = true;
        public bool flipBackdropY;
        public override bool Animated => ripple > 0 && speed != 0;
        public override void Apply(Material m,float time,bool active)
        {
            if(!m.HasProperty("_GlassParams")) return;
            m.SetVector("_GlassParams",new Vector4(active?Mathf.Clamp01(strength):0,Mathf.Clamp01(transparency),Mathf.Clamp(refraction,0,40),Mathf.Clamp(frost,0,24)));
            m.SetVector("_GlassEdge",new Vector4(Mathf.Clamp(edgeWidth,.01f,.45f),Mathf.Clamp(cornerRadius,0,.49f),Mathf.Clamp(highlight,0,2),Mathf.Clamp01(tintStrength)));
            m.SetVector("_GlassMotion",new Vector4(Mathf.Clamp(ripple,0,5),time*speed,screenSpace?1:0,flipBackdropY?1:0));
            m.SetColor("_GlassTint",tint);
        }
    }
}
