using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    [Serializable, Preserve]
    public sealed class GlowEffect : SpriteEffectModule
    {
        public override string Id => "glow";
        [ColorUsage(true,true)] public Color color = new Color(1,.72f,.12f,1);
        [Range(0,24)] public float radius = 8;
        [Range(0,4)] public float intensity = 1.2f;
        [Range(0,2)] public float innerIntensity;
        public override float Padding => Mathf.Clamp(radius,0,24);
        public override void Apply(Material m,float time,bool active)
        {
            m.SetColor("_GlowColor",color);
            m.SetVector("_GlowParams",new Vector4(active ? Mathf.Clamp(radius,0,24) : 0, Mathf.Clamp(intensity,0,4), Mathf.Clamp(innerIntensity,0,2),0));
        }
    }
}
