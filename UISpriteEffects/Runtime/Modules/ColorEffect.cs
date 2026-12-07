using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    [Serializable, Preserve]
    public sealed class ColorEffect : SpriteEffectModule
    {
        public override string Id => "color";
        public Color tint = Color.white;
        [Range(0,1)] public float replaceColor;
        [Range(0,2)] public float saturation = 1;
        [Range(0,3)] public float brightness = 1;
        [Range(0,3)] public float contrast = 1;
        [Range(0,1)] public float opacity = 1;
        public override void Apply(Material m, float time, bool active)
        {
            m.SetColor("_FxTint", active ? tint : Color.white);
            m.SetVector("_FxColorParams", active ? new Vector4(Mathf.Clamp01(replaceColor), Mathf.Clamp(saturation,0,2), Mathf.Clamp(brightness,0,3), Mathf.Clamp(contrast,0,3)) : new Vector4(0,1,1,1));
            m.SetFloat("_FxOpacity", active ? Mathf.Clamp01(opacity) : 1);
        }
    }
}
