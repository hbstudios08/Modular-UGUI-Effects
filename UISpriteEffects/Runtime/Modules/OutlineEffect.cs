using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    [Serializable, Preserve]
    public sealed class OutlineEffect : SpriteEffectModule
    {
        public override string Id => "outline";
        public Color color = new Color(1,.8f,.2f,1);
        [Range(0,16)] public float width = 2;
        [Range(0,1)] public float softness = .25f;
        public override float Padding => Mathf.Clamp(width,0,16);
        public override void Apply(Material m,float time,bool active)
        {
            m.SetColor("_OutlineColorFx",color);
            m.SetVector("_OutlineParams",new Vector4(active ? Mathf.Clamp(width,0,16) : 0, Mathf.Clamp01(softness),0,0));
        }
    }
}
