using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ModularUIEffects;

namespace ModularUISprites
{
    internal static class SharedGeneratorValidation
    {
        internal static void Validate()
        {
            var baseRecipe=new SpriteRecipe{neutralEffectBase=true,width=64,height=64,fill="Solid",color=Color.white,borderWidth=0,padding=12,cornerRadius=8};
            int loaded=0,failed=0,rendered=0;
            var sliceTest=new SpriteRecipe{width=512,height=192,effectLayoutSize=new Vector2(200,75),previewReferencePPU=100,nineSlice=true,autoSlice=true};
            if(!Mathf.Approximately(SpriteExport.EffectivePPU(sliceTest),256)){failed++;Debug.LogError("Automatic export PPU mismatch.");}
            sliceTest.autoSlice=false;sliceTest.pixelsPerUnit=100;
            if(!Mathf.Approximately(SpriteExport.EffectivePPU(sliceTest),100)){failed++;Debug.LogError("Manual export PPU mismatch.");}
            try
            {
                var probe=SpriteRecipe.CreateNeutral();
                if(SpriteRendererCore.UseCompatibilityBake(probe,true)||!SpriteRendererCore.UseCompatibilityBake(probe,false)||probe.useLegacyBake)
                    throw new InvalidOperationException("Automatic SRP bake routing changed the generated recipe or Built-in path.");
                probe.sourceSpriteGuid="captured";
                if(SpriteRendererCore.UseCompatibilityBake(probe,false))
                    throw new InvalidOperationException("Captured source incorrectly routed to generated compatibility bake.");
                probe.sourceSpriteGuid="";probe.useLegacyBake=true;
                if(!SpriteRendererCore.UseCompatibilityBake(probe,true)||!SpriteRendererCore.UseCompatibilityBake(probe,false))
                    throw new InvalidOperationException("Explicit legacy routing changed.");
            }
            catch(Exception e){failed++;Debug.LogError("Renderer selection: "+e.Message);}
            try{ValidateZeroPadding();Debug.Log("Zero-padding framing, slicing and mask coverage checks passed.");}
            catch(Exception e){failed++;Debug.LogError("Zero-padding export: "+e.Message);}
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
            if(!shapes.Any(e=>e.builtin==14)||!shapes.Any(e=>e.builtin==15)||shapes.Any(e=>e.builtin==11||e.builtin==12||e.builtin==13))
            {failed++;Debug.LogError("Basic shape catalog must contain Circle and Pill and exclude legacy Border and Spark masks.");}
            foreach(var name in new[]{"Generic_Gray_Gradient","Generic_Gray_BeveledButton","Generic_Gray_SoftPanel","Generic_Gray_Metallic","Generic_Gray_DoubleBezel","Generic_Gray_Extruded","Generic_White_Outline","Generic_White_Glow","Generic_Gray_Embossed"})
                if(!effects.Any(e=>e.path!=null&&System.IO.Path.GetFileNameWithoutExtension(e.path)==name))
                {failed++;Debug.LogError("Missing neutral effect preset: "+name);}
            foreach(var name in new[]{"White_RoundedRect","White_Triangle","White_Hexagon","White_Star","White_Diamond","White_Heart","White_Spark"})
                if(!shapes.Any(e=>e.path!=null&&System.IO.Path.GetFileNameWithoutExtension(e.path)==name)){failed++;Debug.LogError("Missing shape: "+name);}
            if(effects.Where(e=>e.label.Contains("Generic_Gray_")||e.label.Contains("Generic_White_")).Any(e=>!SharedSpritePresets.IsGrayscale(e)))
            {failed++;Debug.LogError("A neutral preset contains active colored shader parameters.");}
            foreach(var entry in effects)
            {
                try
                {
                    var input=JsonUtility.FromJson<SpriteRecipe>(JsonUtility.ToJson(baseRecipe));
                    input.effectLayoutSize=new Vector2(200,75);
                    var r=SharedSpritePresets.LoadEffect(entry,input);
                    if(r.effectLayoutSize!=new Vector2(input.width,input.height))throw new InvalidOperationException("Effect preset did not reset layout size.");
                    if(GeneratorRuntimeEffects.Read(r).Any(m=>!GeneratorRuntimeEffects.IsShaderEffect(m)))throw new InvalidOperationException("Non-shader module in generator preset.");
                    r.effectJson=baseRecipe.effectJson;r.effectLayoutSize=baseRecipe.effectLayoutSize;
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
                    r.effectLayoutSize=new Vector2(200,75);
                    var next=SharedSpritePresets.LoadShape(entry,r);
                    if(next.effectLayoutSize!=new Vector2(Mathf.Clamp(next.width,8,2048),Mathf.Clamp(next.height,8,2048)))throw new InvalidOperationException("Shape preset did not reset effect layout size.");
                    if(next.nineSlice!=(next.shape=="Rounded Rectangle")||next.autoSlice!=next.nineSlice)throw new InvalidOperationException("Shape automatic slicing policy mismatch.");
                    if(next.effectJson!=r.effectJson||!next.neutralEffectBase)throw new InvalidOperationException("Shape preset changed effects or was not neutral.");
                }
                catch(Exception e){failed++;Debug.LogError(entry.label+": "+e.Message);}
            }
            Debug.Log("Separated preset catalogs: "+shapes.Length+" shapes; "+effects.Length+" bakeable effect presets.");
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
            Texture2D mask=null,depth=null,plain=null;
            try
            {
                var r=new SpriteRecipe{width=128,height=64,shape="Rounded Rectangle",padding=8,cornerRadius=8,effectLayoutSize=new Vector2(128,64),previewEdgeMode=(int)EdgeRenderingMode.Automatic,previewHighQuality=true,autoEffectPadding=false};
                r.effectJson=EffectPresetData.Write(new SpriteEffectModule[]{new GradientEffect{top=Color.white,bottom=Color.gray,style=GradientStyle.Vertical},new OutlineEffect{width=3,color=Color.white},new BevelEffect{thickness=5,depth=.8f,highlightColor=Color.white,shadowColor=Color.gray},new ExtrusionEffect{thickness=4,color=Color.gray}});
                string recipeBefore=JsonUtility.ToJson(r);
                mask=BakedMaskExport.Generate(r);
                if(JsonUtility.ToJson(r)!=recipeBefore||mask.width!=128||mask.height!=64)
                    throw new InvalidOperationException("Mask export changed the recipe or dimensions.");
                var data=mask.GetPixels32();
                if(!data.Any(c=>c.a>0&&c.r>8)||!data.Any(c=>c.a>0&&c.g>8)||!data.Any(c=>c.a>0&&c.b>8))throw new InvalidOperationException("Mask must contain fill, border and highlight weights.");
                if(data.Any(c=>c.r+c.g+c.b>257))throw new InvalidOperationException("Mask weights exceed normalized luminance.");
                r.previewEdgeMode=(int)EdgeRenderingMode.OptimizedQuality;
                if(!RuntimeSpritePreview.IsSupported)r.paddingAsShapeInset=true;
                r.effectJson=EffectPresetData.Write(new SpriteEffectModule[]{new ExtrusionEffect{thickness=6,color=Color.white}});
                depth=SpriteRendererCore.Generate(r);r.effectJson=EffectPresetData.Write(new SpriteEffectModule[]{new ColorEffect()});plain=SpriteRendererCore.Generate(r);
                var d=depth.GetPixels32();var a=plain.GetPixels32();
                if(!d.Where((c,i)=>c.a>a[i].a+10).Any())throw new InvalidOperationException("Extrusion produced no extra alpha coverage in optimized preview.");
                Debug.Log("Tint mask channels and extrusion coverage checks passed.");
            }
            catch(Exception e){failed++;Debug.LogError("Baked sprite: "+e.Message);}
            finally{if(mask!=null)UnityEngine.Object.DestroyImmediate(mask);if(depth!=null)UnityEngine.Object.DestroyImmediate(depth);if(plain!=null)UnityEngine.Object.DestroyImmediate(plain);}
            Debug.Log("Shared presets: "+loaded+" loaded; "+rendered+" shader modules rendered; "+failed+" failures. Check actual previews and imported sprites for visual quality.");
        }
        static void ValidateZeroPadding()
        {
            var r=new SpriteRecipe{width=128,height=64,padding=0,cornerRadius=8,feather=1,effectLayoutSize=new Vector2(100,40),autoSlice=true,nineSlice=true,autoEffectPadding=true,previewExpand=true,previewHighQuality=true};
            r.effectJson=EffectPresetData.Write(new SpriteEffectModule[]{new BevelEffect{style=BevelStyle.Inner,thickness=3},new OutlineEffect{width=1.5f},new ShadowEffect{offset=new Vector2(0,-3),softness=3}});
            var frame=SpriteExport.FrameSize(r,100,40,2,128,64);
            if(frame!=new Vector2(100,40))throw new InvalidOperationException("Zero padding must use the exact layout frame.");
            var tightBorders=SpriteExport.SliceBorders(r);
            if(tightBorders.x+tightBorders.z>=128||tightBorders.y+tightBorders.w>=64)throw new InvalidOperationException("Tight slice center collapsed.");
            r.preserveOuterEffectsAtZeroPadding=true;
            var expanded=SpriteExport.FrameSize(r,100,40,2,128,64);
            if(expanded.x<=100||expanded.y<=40)throw new InvalidOperationException("Outer-effect opt-in did not expand the frame.");
            r.previewExpand=false;
            if(SpriteExport.FrameSize(r,100,40,2,128,64)!=frame)throw new InvalidOperationException("Disabled mesh expansion must use tight framing.");
            r.previewExpand=true;r.preserveOuterEffectsAtZeroPadding=false;
            Texture2D normal=null,mask=null;
            try
            {
                normal=SpriteRendererCore.Generate(r);mask=BakedMaskExport.Generate(r);
                foreach(var t in new[]{normal,mask})
                {
                    if(t.width!=128||t.height!=64)throw new InvalidOperationException("Tight export changed PNG dimensions.");
                    var a=t.GetPixels32();int w=t.width,h=t.height;
                    if(a[w/2].a<64||a[(h-1)*w+w/2].a<64||a[(h/2)*w].a<64||a[(h/2)*w+w-1].a<64)
                        throw new InvalidOperationException("Tight export has unexpected transparent margins on straight edges.");
                }
            }
            finally{if(normal!=null)UnityEngine.Object.DestroyImmediate(normal);if(mask!=null)UnityEngine.Object.DestroyImmediate(mask);}
            r.effectJson=EffectPresetData.Write(new SpriteEffectModule[]{new BevelEffect{style=BevelStyle.Inner}});
            r.preserveOuterEffectsAtZeroPadding=true;
            if(SpriteExport.FrameSize(r,100,40,2,128,64)!=frame)throw new InvalidOperationException("Inner-only effects must not add framing margins.");
            r.padding=5;r.preserveOuterEffectsAtZeroPadding=false;
            if(SpriteExport.FrameSize(r,100,40,2,128,64)!=frame)throw new InvalidOperationException("Positive padding unexpectedly changes fixed camera framing.");
            r.effectJson=EffectPresetData.Write(new SpriteEffectModule[]{new BevelEffect{style=BevelStyle.Inner,thickness=3},new OutlineEffect{width=4},new ShadowEffect{offset=new Vector2(0,-3),softness=3}});
            foreach(int pad in new[]{5,12})foreach(bool preserve in new[]{false,true})
            {
                r.padding=pad;r.preserveOuterEffectsAtZeroPadding=preserve;
                var inner=SpriteExport.InnerRecipe(r,pad);
                if(inner.width!=128-2*pad||inner.height!=64-2*pad||inner.padding!=0)throw new InvalidOperationException("Incorrect inner canvas dimensions.");
                var actual=SpriteExport.SliceBorders(r);
                if(actual.x<pad||actual.y<pad||actual.z<pad||actual.w<pad||actual.x+actual.z>=128||actual.y+actual.w>=64)
                    throw new InvalidOperationException("Padded slice guides must reserve the margin and leave a center.");
                Texture2D png=null,rgb=null;
                try
                {
                    png=SpriteRendererCore.Generate(r);rgb=BakedMaskExport.Generate(r);
                    foreach(var t in new[]{png,rgb})
                    {
                        if(t.width!=128||t.height!=64)throw new InvalidOperationException("Canvas padding changed PNG dimensions.");
                        var a=t.GetPixels32();
                        for(int y=0;y<t.height;y++)for(int x=0;x<t.width;x++)
                            if((x<pad||x>=t.width-pad||y<pad||y>=t.height-pad)&&a[y*t.width+x].a!=0)
                                throw new InvalidOperationException("An effect filled the reserved transparent canvas margin.");
                        if(a[(t.height/2)*t.width+t.width/2].a<64)throw new InvalidOperationException("Padded render lost its body.");
                    }
                }
                finally{if(png!=null)UnityEngine.Object.DestroyImmediate(png);if(rgb!=null)UnityEngine.Object.DestroyImmediate(rgb);}
            }
            r.paddingAsShapeInset=true;
            if(SpriteExport.CanvasPadding(r)!=0)throw new InvalidOperationException("Shape inset mode must not add a final margin.");
        }
    }
}
