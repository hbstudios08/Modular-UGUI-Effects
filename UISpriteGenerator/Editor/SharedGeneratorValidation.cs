using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ModularUIEffects;

namespace ModularUISprites
{
    internal static class SharedGeneratorValidation
    {
        [MenuItem("Tools/Modular UI/Validate Shared Generator Presets")]
        static void Validate()
        {
            var baseRecipe=new SpriteRecipe{width=64,height=64,fill="Solid",color=Color.white,borderWidth=0,padding=12,cornerRadius=8};
            int loaded=0,failed=0,rendered=0;
            var settings=ScriptableObject.CreateInstance<GeneratorEffectSettings>();
            try
            {
                settings.hideFlags=HideFlags.HideInHierarchy | HideFlags.DontSave;
                settings.modules.Add(new OutlineEffect());
                var so=new SerializedObject(settings);var width=so.FindProperty("modules").GetArrayElementAtIndex(0).FindPropertyRelative("width");
                if(width==null||!width.editable)throw new InvalidOperationException("Shared effect width is not editable.");
                width.floatValue=7;so.ApplyModifiedProperties();
                if(!Mathf.Approximately(((OutlineEffect)settings.modules[0]).width,7))throw new InvalidOperationException("Shared effect property did not update.");
            }
            catch(Exception e){failed++;Debug.LogError(e.Message);}
            finally{UnityEngine.Object.DestroyImmediate(settings);}
            foreach(var entry in SharedSpritePresets.Discover())
            {
                try
                {
                    var r=SharedSpritePresets.Load(entry,baseRecipe);
                    var modules=GeneratorRuntimeEffects.Read(r);
                    if(!string.IsNullOrWhiteSpace(r.effectJson))EffectPresetData.Read(EffectPresetData.Write(modules));
                    loaded++;
                }
                catch(Exception e){failed++;Debug.LogError(entry.label+": "+e.Message);}
            }
            var catalog=SharedSpritePresets.Discover();
            var shapes=SharedSpritePresets.Shapes(catalog);var effects=SharedSpritePresets.Effects(catalog);
            if(!shapes.Any(e=>e.builtin==14)||!shapes.Any(e=>e.builtin==15)||shapes.Any(e=>e.builtin==12||e.builtin==13))
            {failed++;Debug.LogError("Basic shape catalog must contain Circle and Pill and exclude legacy Border and Spark masks.");}
            foreach(var name in new[]{"Generic_Gray_Gradient","Generic_Gray_BeveledButton","Generic_Gray_SoftPanel","Generic_Gray_Metallic","Generic_Gray_DoubleBezel","Generic_Gray_Extruded","Generic_White_Outline","Generic_White_Glow","Generic_Gray_Embossed"})
                if(!effects.Any(e=>e.path!=null&&System.IO.Path.GetFileNameWithoutExtension(e.path)==name))
                {failed++;Debug.LogError("Missing neutral effect preset: "+name);}
            foreach(var entry in effects)
            {
                try
                {
                    var r=SharedSpritePresets.LoadEffect(entry,baseRecipe);
                    r.effectJson=baseRecipe.effectJson;
                    if(JsonUtility.ToJson(r)!=JsonUtility.ToJson(baseRecipe))throw new InvalidOperationException("Effect preset changed non-effect settings.");
                }
                catch(Exception e){failed++;Debug.LogError(entry.label+": "+e.Message);}
            }
            foreach(var entry in shapes)
            {
                try
                {
                    var r=JsonUtility.FromJson<SpriteRecipe>(JsonUtility.ToJson(baseRecipe));
                    r.effectJson=EffectPresetData.Write(new SpriteEffectModule[]{new OutlineEffect()});
                    var next=SharedSpritePresets.LoadShape(entry,r);
                    if(next.effectJson!=r.effectJson||!next.neutralEffectBase)throw new InvalidOperationException("Shape preset changed effects or was not neutral.");
                }
                catch(Exception e){failed++;Debug.LogError(entry.label+": "+e.Message);}
            }
            Debug.Log("Separated preset catalogs: "+shapes.Length+" shapes; "+effects.Length+" runtime/particle presets.");
            foreach(var type in TypeCache.GetTypesDerivedFrom<SpriteEffectModule>().Where(t=>!t.IsAbstract&&!t.ContainsGenericParameters&&t.IsSerializable&&t.GetConstructor(Type.EmptyTypes)!=null))
            {
                Texture2D image=null;
                try
                {
                    var module=(SpriteEffectModule)Activator.CreateInstance(type);
                    if(!GeneratorRuntimeEffects.IsShaderEffect(module))continue;
                    var r=JsonUtility.FromJson<SpriteRecipe>(JsonUtility.ToJson(baseRecipe));
                    module.enabled=true;
                    r.effectJson=EffectPresetData.Write(new[]{module});
                    image=SpriteRendererCore.Generate(r,64);
                    if(image==null||image.width!=64||image.height!=64)throw new InvalidOperationException("Incorrect texture dimensions.");
                    if(!image.GetPixels32().Any(c=>c.a>0))throw new InvalidOperationException("Preview is fully transparent; verify effect settings and camera rendering.");rendered++;
                }
                catch(Exception e){failed++;Debug.LogError(type.Name+": "+e.Message);}
                finally{if(image!=null)UnityEngine.Object.DestroyImmediate(image);}
            }
            Debug.Log("Shared presets: "+loaded+" loaded; "+rendered+" shader modules rendered; "+failed+" failures. Check actual previews and imported sprites for visual quality.");
        }
    }
}
