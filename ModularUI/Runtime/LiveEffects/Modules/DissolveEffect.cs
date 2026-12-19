using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    [Serializable, Preserve]
    public sealed class DissolveEffect : SpriteEffectModule
    {
        public override string Id => "dissolve";
        [Range(0,1)] public float amount;
        [Range(.005f,.3f)] public float edgeWidth = .04f;
        [Range(2,128)] public float cellCount = 32;
        public Color edgeColor = new Color(1,.5f,.05f,1);
        public override void Apply(Material m,float time,bool active)
        {
            m.SetColor("_DissolveColor",edgeColor);
            m.SetVector("_DissolveParams",new Vector4(active ? Mathf.Clamp01(amount) : 0,Mathf.Clamp(edgeWidth,.005f,.3f),Mathf.Clamp(cellCount,2,128),0));
        }
    }
}
