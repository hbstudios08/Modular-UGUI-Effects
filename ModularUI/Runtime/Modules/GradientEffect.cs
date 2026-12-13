using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    public enum GradientStyle { Vertical, Horizontal, Radial, Metallic, Angled }
    public enum GradientMapping { Automatic, EntireGraphic, PerCharacter, PerWord, PerLine }
    [Serializable, Preserve]
    public sealed class GradientEffect : SpriteEffectModule
    {
        public override string Id => "gradient";
        public GradientStyle style = GradientStyle.Metallic;
        [Tooltip("Automatic uses per-character metallic mapping on TMP and entire-graphic mapping otherwise. Image gradients always use entire-graphic mapping.")]
        public GradientMapping mapping = GradientMapping.Automatic;
        public GradientMapping ResolvedTextMapping => mapping == GradientMapping.Automatic ? (style == GradientStyle.Metallic ? GradientMapping.PerCharacter : GradientMapping.EntireGraphic) : mapping;
        public Color top = new Color32(255,246,189,255);
        public Color bottom = new Color32(184,121,0,255);
        public Color darkBand = new Color32(224,160,0,255);
        public Color reflection = new Color32(255,241,160,255);
        [Range(0,1)] public float strength = 1;
        public bool replaceTextureColor = true;
        [Tooltip("Image only. Preserve source RGB near alpha edges within this radius in the selected scaling units. Zero disables it.")]
        [Range(0,32)] public float preserveSourceEdge;
        [Range(.05f,.9f)] public float reflectionPosition = .5f;
        [Range(.01f,.3f)] public float reflectionWidth = .06f;
        [Range(-180,180)] public float angle;
        public override void Apply(Material m, float time, bool active)
        {
            m.SetColor("_GradTop",top); m.SetColor("_GradBottom",bottom); m.SetColor("_GradDark",darkBand); m.SetColor("_GradReflection",reflection);
            m.SetVector("_GradParams", new Vector4(active ? Mathf.Clamp01(strength) : 0, (int)style, replaceTextureColor ? 1 : 0, angle*Mathf.Deg2Rad));
            if (m.HasProperty("_FxPreserveEdge")) m.SetFloat("_FxPreserveEdge",active ? Mathf.Clamp(preserveSourceEdge,0,32) : 0);
            m.SetVector("_GradBand",new Vector4(Mathf.Clamp(reflectionPosition,.05f,.9f), Mathf.Clamp(reflectionWidth,.01f,.3f),(int)ResolvedTextMapping,0));
        }
    }
}
