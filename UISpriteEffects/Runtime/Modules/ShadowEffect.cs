using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    [Serializable, Preserve]
    public sealed class ShadowEffect : SpriteEffectModule
    {
        public override string Id => "shadow";
        public Color color = new Color(0,0,0,.65f);
        public Vector2 offset = new Vector2(0,-4);
        [Range(0,16)] public float softness = 3;
        public override float Padding => Mathf.Max(Mathf.Abs(Mathf.Clamp(offset.x,-32,32)),Mathf.Abs(Mathf.Clamp(offset.y,-32,32))) + Mathf.Clamp(softness,0,16);
        public override void Apply(Material m,float time,bool active)
        {
            m.SetColor("_ShadowColorFx",color);
            m.SetVector("_ShadowParams",new Vector4(Mathf.Clamp(offset.x,-32,32),Mathf.Clamp(offset.y,-32,32),Mathf.Clamp(softness,0,16),active ? 1 : 0));
        }
    }
}
