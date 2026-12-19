using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    [Serializable, Preserve]
    public sealed class BlurEffect : SpriteEffectModule
    {
        public override string Id => "blur";
        [Range(0,16)] public float radius = 2;
        public bool directional;
        [Range(-180,180)] public float angle;
        public override float Padding => Mathf.Clamp(radius,0,16);
        public override void Apply(Material m,float time,bool active)
        {
            m.SetVector("_BlurParams",new Vector4(active ? Mathf.Clamp(radius,0,16) : 0, directional ? 1 : 0, angle*Mathf.Deg2Rad,0));
        }
    }
}
