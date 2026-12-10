using System;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public static class SpriteEffectsValidation
    {
        [MenuItem("Tools/Modular UI/Validate Effects Installation")]
        static void Validate()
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
                    var modules=EffectPresetData.Read(EffectPresetData.Write(SpriteEffectRegistry.Defaults()));
                    if(modules.Count!=9)throw new InvalidOperationException("Default preset round-trip failed.");
                    foreach(var module in modules)module.Apply(material,0,module.enabled);
                    foreach(string name in new[]{"LegacyMetallicGold","RoyalGold","RoyalSilver","RoyalPurple","PlayerTurn","Offline","WinnerGold","SoftBlur","GoldenRays","ElectricAura","RoyalGoldBezel","DoubleGoldBezel","SilverBevel","EmbossedText","ExtrudedGold","ClearLiquidGlass","FrostedLiquidGlass","PurpleLiquidGlass"})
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
                    foreach(string name in new[]{"LegacyMetallicGold","RoyalGold","RoyalSilver","RoyalPurple","PlayerTurn","Offline","WinnerGold","SoftBlur","GoldenRays","ElectricAura","RoyalGoldBezel","DoubleGoldBezel","SilverBevel","EmbossedText","ExtrudedGold","ClearLiquidGlass","FrostedLiquidGlass","PurpleLiquidGlass"})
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
