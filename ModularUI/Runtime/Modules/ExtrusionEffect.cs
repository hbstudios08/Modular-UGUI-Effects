using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    [Serializable, Preserve] public sealed class ExtrusionEffect : SpriteEffectModule
    {
        public override string Id => "extrusion";
        [Range(0,24)] public float thickness = 5;
        [Range(0,360)] public float angle = 315;
        public Color color = new Color(.35f,.16f,.02f);
        public override float Padding => Mathf.Clamp(thickness,0,24);
        public override void Apply(Material m,float time,bool active)
        {
            m.SetVector("_ExtrudeParams",new Vector4(active?Mathf.Clamp(thickness,0,24):0,angle*Mathf.Deg2Rad,0,0));
            m.SetColor("_ExtrudeColor",color);
        }
    }
}
