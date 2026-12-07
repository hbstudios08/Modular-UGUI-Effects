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
                var shader=Resources.Load<Shader>("ModularUI/UISpriteEffects");
                if(shader==null||!shader.isSupported)throw new InvalidOperationException("Effects shader missing or unsupported by the current graphics device.");
                var material=new Material(shader);
                try
                {
                    foreach(string property in new[]{"_SpriteBounds","_LocalRect","_FxTint","_GradParams","_GlowParams","_BlurParams","_OutlineParams","_ShadowParams","_ShineParams","_DissolveParams","_PulseParams","_Stencil"})
                        if(!material.HasProperty(property))throw new InvalidOperationException("Missing shader property: "+property);
                    var modules=EffectPresetData.Read(EffectPresetData.Write(SpriteEffectRegistry.Defaults()));
                    if(modules.Count!=9)throw new InvalidOperationException("Default preset round-trip failed.");
                    foreach(var module in modules)module.Apply(material,0,module.enabled);
                    foreach(string name in new[]{"RoyalGold","RoyalSilver","RoyalPurple","PlayerTurn","Offline","WinnerGold","SoftBlur"})
                    {
                        var text=Resources.Load<TextAsset>("ModularUI/Presets/"+name);
                        if(text==null)throw new InvalidOperationException("Missing preset: "+name);
                        foreach(var module in EffectPresetData.Read(text.text))module.Apply(material,0,module.enabled);
                    }
                }
                finally{UnityEngine.Object.DestroyImmediate(material);}
                Debug.Log("Modular UI Effects: shader properties and seven preset files validated. Visual testing in a Canvas is still required.");
            }
            catch(Exception e){Debug.LogException(e);}
        }
    }
}
