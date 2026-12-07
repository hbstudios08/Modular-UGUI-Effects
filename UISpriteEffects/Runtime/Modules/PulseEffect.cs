using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    [Serializable, Preserve]
    public sealed class PulseEffect : SpriteEffectModule
    {
        public override string Id => "pulse";
        [Range(0,1)] public float minimumOpacity = .65f;
        [Range(0,3)] public float minimumBrightness = .9f;
        [Range(0,3)] public float maximumBrightness = 1.25f;
        public float cyclesPerSecond = 1;
        public override bool Animated => !Mathf.Approximately(cyclesPerSecond,0);
        public override void Apply(Material m,float time,bool active)
        {
            float v = .5f+.5f*Mathf.Sin(time*cyclesPerSecond*2*Mathf.PI);
            m.SetVector("_PulseParams", active ? new Vector4(Mathf.Lerp(Mathf.Clamp01(minimumOpacity),1,v),Mathf.Lerp(Mathf.Clamp(minimumBrightness,0,3),Mathf.Clamp(maximumBrightness,0,3),v),0,0) : new Vector4(1,1,0,0));
        }
    }
}
