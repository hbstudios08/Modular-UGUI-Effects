using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    [Serializable, Preserve]
    public sealed class ShineEffect : SpriteEffectModule
    {
        public override string Id => "shine";
        [ColorUsage(true,true)] public Color color = new Color(1,.96f,.75f,1);
        [Range(0,3)] public float intensity = .9f;
        [Range(.01f,.5f)] public float width = .12f;
        [Range(-180,180)] public float angle = 20;
        public bool animate = true;
        public float cyclesPerSecond = .4f;
        [Range(0,1)] public float phase = .5f;
        public override bool Animated => animate && !Mathf.Approximately(cyclesPerSecond,0);
        public override void Apply(Material m,float time,bool active)
        {
            float p = animate ? Mathf.Repeat(phase + time*cyclesPerSecond,1) : Mathf.Clamp01(phase);
            m.SetColor("_ShineColor",color);
            m.SetVector("_ShineParams",new Vector4(active ? Mathf.Clamp(intensity,0,3) : 0,Mathf.Clamp(width,.01f,.5f),angle*Mathf.Deg2Rad,Mathf.Lerp(-.8f,.8f,p)));
        }
    }
}
