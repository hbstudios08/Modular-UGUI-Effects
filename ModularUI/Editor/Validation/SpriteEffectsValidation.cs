using System;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public static class SpriteEffectsValidation
    {
        internal static void Validate()
        {
            try
            {
                var vertexShader=Resources.Load<Shader>("ModularUI/VertexGradient");
                if(vertexShader==null || !vertexShader.isSupported)throw new InvalidOperationException("Vertex gradient shader missing or unsupported.");
                var shader=Resources.Load<Shader>("ModularUI/UISpriteEffects");
                if(shader==null||!shader.isSupported)throw new InvalidOperationException("Effects shader missing or unsupported by the current graphics device.");
                var material=new Material(shader);
                try
                {
                    foreach(string property in new[]{"_SpriteBounds","_LocalRect","_FxTint","_GradParams","_GlowParams","_BlurParams","_OutlineParams","_ShadowParams","_ShineParams","_DissolveParams","_PulseParams","_Stencil","_BevelParams","_BezelParams","_ExtrudeParams","_GlassParams","_GlassBackdrop","_FxShineClock","_FxEdgeField","_FxEdgeFieldUV","_FxEdgeFieldRange"})
                        if(!material.HasProperty(property))throw new InvalidOperationException("Missing shader property: "+property);
                    var legacy=EffectPresetData.Read(Resources.Load<TextAsset>("ModularUI/Presets/SilverBevel").text).Find(x=>x is BevelEffect) as BevelEffect;
                    if(legacy==null || legacy.profile!=BevelProfile.Classic || !legacy.automaticThicknessLimit || Mathf.Abs(legacy.maximumRelativeThickness-.12f)>.001f)throw new InvalidOperationException("Legacy bevel defaults changed.");
                    foreach(string name in new[]{"Soft","Rounded","Glossy","Chiseled","Pillow","Engraved"})
                    {
                        var preset=Resources.Load<TextAsset>("ModularUI/Presets/Generic_Gray_Bevel_"+name);
                        if(preset==null)throw new InvalidOperationException("Missing bevel profile: "+name);
                        var bevel=EffectPresetData.Read(preset.text).Find(x=>x is BevelEffect) as BevelEffect;
                        if(bevel==null || bevel.profile==BevelProfile.Classic)throw new InvalidOperationException("Invalid bevel profile: "+name);
                        bevel.Apply(material,0,true);
                        if(!material.HasProperty("_BevelProfileParams") || Mathf.Abs(material.GetVector("_BevelProfileParams").x-(int)bevel.profile)>.001f)throw new InvalidOperationException("Bevel profile material binding failed.");
                    }
                    var advanced=new BevelEffect { advancedLighting=true, lightElevation=40, specularPower=18, perceptualBlend=true };
                    advanced.Apply(material,0,true);
                    if(!material.HasProperty("_BevelLighting") || !material.HasProperty("_BevelLightingShape") || material.GetVector("_BevelLighting").x!=1 || Mathf.Abs(material.GetVector("_BevelLightingShape").x-40*Mathf.Deg2Rad)>.001f || material.GetVector("_BevelLightingShape").z!=1)throw new InvalidOperationException("Advanced bevel lighting binding failed.");
                    var restored=EffectPresetData.Read(EffectPresetData.Write(new System.Collections.Generic.List<SpriteEffectModule>{advanced}))[0] as BevelEffect;
                    if(restored==null || !restored.advancedLighting || !restored.perceptualBlend)throw new InvalidOperationException("Advanced lighting preset round-trip failed.");
                    var modules=EffectPresetData.Read(EffectPresetData.Write(SpriteEffectRegistry.Defaults()));
                    if(modules.Count!=9)throw new InvalidOperationException("Default preset round-trip failed.");
                    foreach(var module in modules)module.Apply(material,0,module.enabled);
                    foreach(string name in new[]{"GoldMetallicClassic","GoldMetallic","SilverMetallic","PurpleMetallic","GoldPulsingOutline","GrayDimmed","GoldRadiantOutline","SoftBlur","GoldenRays","ElectricAura","GoldBezel","DoubleGoldBezel","SilverBevel","EmbossedText","ExtrudedGold","ClearLiquidGlass","FrostedLiquidGlass","PurpleLiquidGlass"})
                    {
                        var text=Resources.Load<TextAsset>("ModularUI/Presets/"+name);
                        if(text==null)throw new InvalidOperationException("Missing preset: "+name);
                        foreach(var module in EffectPresetData.Read(text.text))module.Apply(material,0,module.enabled);
                    }
                }
                finally{UnityEngine.Object.DestroyImmediate(material);}
                var tmpShader=Resources.Load<Shader>("ModularUI/TMPUIEffects");
                if(tmpShader==null || !tmpShader.isSupported)throw new InvalidOperationException("TMP effects shader missing or unsupported.");
                var tmpMaterial=new Material(tmpShader);
                try
                {
                    foreach(string property in new[]{"_MainTex","_GradientScale","_FaceColor","_LocalRect","_FxTint","_GradParams","_GlowParams","_BlurParams","_OutlineParams","_ShadowParams","_ShineParams","_DissolveParams","_PulseParams","_Stencil","_BevelParams","_BezelParams","_ExtrudeParams","_GlassParams","_GlassBackdrop","_FxShineClock"})
                        if(!tmpMaterial.HasProperty(property))throw new InvalidOperationException("Missing TMP shader property: "+property);
                    foreach(var module in SpriteEffectRegistry.Defaults())module.Apply(tmpMaterial,0,module.enabled);
                    foreach(string name in new[]{"GoldMetallicClassic","GoldMetallic","SilverMetallic","PurpleMetallic","GoldPulsingOutline","GrayDimmed","GoldRadiantOutline","SoftBlur","GoldenRays","ElectricAura","GoldBezel","DoubleGoldBezel","SilverBevel","EmbossedText","ExtrudedGold","ClearLiquidGlass","FrostedLiquidGlass","PurpleLiquidGlass"})
                        foreach(var module in EffectPresetData.Read(Resources.Load<TextAsset>("ModularUI/Presets/"+name).text))module.Apply(tmpMaterial,0,module.enabled);
                }
                finally{UnityEngine.Object.DestroyImmediate(tmpMaterial);}
                foreach(string name in new[]{"purple_smoke","white_smoke","golden_mist","energy_aura"})
                {
                    var preset=ParticleSettings.Load(name);
                    if(preset==null || preset.id!=name)throw new InvalidOperationException("Missing or invalid particle preset: "+name);
                }
                var smoke=SmokeTextureGenerator.Create();
                UnityEngine.Object.DestroyImmediate(smoke);
                Debug.Log("Modular UI Effects: shader properties, effect presets and new particle presets validated. Visual testing in a Canvas is still required.");
            }
            catch(Exception e){Debug.LogException(e);}
        }
    }
}
