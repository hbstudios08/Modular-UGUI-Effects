using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    [Serializable, Preserve] public sealed class BezelEffect : SpriteEffectModule
    {
        public override string Id => "bezel";
        [Range(0,32)] public float thickness = 10;
        public bool doubleBezel;
        public Color color = new Color(.85f,.58f,.12f);
        public Color highlightColor = new Color(1,.97f,.75f);
        public Color shadowColor = new Color(.36f,.17f,.01f);
        public override void Apply(Material m,float time,bool active)
        {
            m.SetVector("_BezelParams",new Vector4(active?Mathf.Clamp(thickness,0,32):0,doubleBezel?1:0,0,0));
            m.SetColor("_BezelColor",color); m.SetColor("_BezelHighlight",highlightColor); m.SetColor("_BezelShadow",shadowColor);
        }
    }
}
