using System;
using UnityEngine;
using UnityEngine.Scripting;
namespace ModularUIEffects
{
    public enum BevelStyle { Inner, Outer, Emboss, Pillow, Chisel, Engrave }
    public enum BevelProfile { Classic, Soft, Rounded, Glossy, Chiseled, Pillow, Engraved }
    [Serializable, Preserve] public sealed class BevelEffect : SpriteEffectModule
    {
        public override string Id => "bevel";
        public BevelStyle style = BevelStyle.Inner;
        [Range(0,32)] public float thickness = 6;
        [Range(0,1)] public float depth = .75f;
        [Range(0,1)] public float softness = .3f;
        [Range(0,360)] public float lightAngle = 135;
        public Color highlightColor = new Color(1,.96f,.72f);
        public Color shadowColor = new Color(.32f,.16f,.02f);
        public BevelProfile profile = BevelProfile.Classic;
        public bool automaticThicknessLimit = true;
        [Range(.05f,.45f)] public float maximumRelativeThickness = .12f;
        [Range(0,1)] public float normalSmoothing = .5f;
        [Range(0,1)] public float surfaceCurvature = .5f;
        [Range(0,1)] public float specularStrength = 0;
        public bool advancedLighting = false;
        [Range(0,1)] public float ambientLighting = .15f;
        [Range(0,1)] public float highlightIntensity = .75f;
        [Range(0,1)] public float shadowIntensity = .65f;
        [Range(10,80)] public float lightElevation = 40;
        [Range(2,64)] public float specularPower = 18;
        public bool perceptualBlend = false;
        public override float Padding => style == BevelStyle.Outer || style == BevelStyle.Emboss ? Mathf.Clamp(thickness,0,32) : 0;
        public override void Apply(Material m,float time,bool active)
        {
            m.SetVector("_BevelParams",new Vector4(active?Mathf.Clamp(thickness,0,32):0,Mathf.Clamp01(depth),Mathf.Clamp01(softness),(int)style));
            if(m.HasProperty("_BevelProfileParams")) m.SetVector("_BevelProfileParams",new Vector4((int)profile,automaticThicknessLimit?Mathf.Clamp(maximumRelativeThickness,.05f,.45f):0,Mathf.Clamp01(normalSmoothing),Mathf.Clamp01(surfaceCurvature)));
            if(m.HasProperty("_BevelSpecular")) m.SetFloat("_BevelSpecular",Mathf.Clamp01(specularStrength));
            if(m.HasProperty("_BevelLighting")) m.SetVector("_BevelLighting",new Vector4(advancedLighting?1:0,Mathf.Clamp01(ambientLighting),Mathf.Clamp01(highlightIntensity),Mathf.Clamp01(shadowIntensity)));
            if(m.HasProperty("_BevelLightingShape")) m.SetVector("_BevelLightingShape",new Vector4(Mathf.Clamp(lightElevation,10,80)*Mathf.Deg2Rad,Mathf.Clamp(specularPower,2,64),perceptualBlend?1:0,0));
            m.SetFloat("_BevelAngle",lightAngle*Mathf.Deg2Rad);
            m.SetColor("_BevelHighlight",highlightColor); m.SetColor("_BevelShadow",shadowColor);
        }
    }
}
