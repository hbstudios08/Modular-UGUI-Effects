using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ModularUIEffects;
using Object=UnityEngine.Object;

namespace ModularUISprites
{
    internal static class BakedMaskExport
    {
        static SpriteRecipe Clone(SpriteRecipe r)=>JsonUtility.FromJson<SpriteRecipe>(JsonUtility.ToJson(r));
        static Color Mark(Color c,Color target)=>new Color(target.r,target.g,target.b,c.a);
        static float Linear(float v)=>QualitySettings.activeColorSpace==ColorSpace.Linear?Mathf.GammaToLinearSpace(v):v;
        public static Texture2D Generate(SpriteRecipe recipe)
        {
            if(!string.IsNullOrEmpty(recipe.sourceSpriteGuid)||recipe.useLegacyBake||!recipe.neutralEffectBase)throw new InvalidOperationException("Tint masks require a generated neutral shape, not a captured sprite or legacy styling.");
            var modules=GeneratorRuntimeEffects.Read(recipe);
            if(modules.Any(m=>m.enabled&&!(m is ColorEffect||m is GradientEffect||m is BevelEffect||m is BezelEffect||m is OutlineEffect||m is ExtrusionEffect||m is ShadowEffect||m is GlowEffect)))throw new InvalidOperationException("Tint masks support color, gradient, bevel, bezel, outline, extrusion, shadow and glow. Disable other effects before exporting.");
            var reference=Clone(recipe);reference.previewHighQuality=true;if(modules.Any(m=>m.enabled&&m is ExtrusionEffect))reference.previewEdgeMode=(int)EdgeRenderingMode.LegacyQuality;reference.previewVertexGradient=false;
            if(!modules.Any(m=>m.enabled)){modules.RemoveAll(m=>m is ColorEffect);modules.Add(new ColorEffect{enabled=true});reference.effectJson=EffectPresetData.Write(modules);}
            var marker=Clone(reference);
            var active=GeneratorRuntimeEffects.Read(marker);
            var gradient=active.OfType<GradientEffect>().FirstOrDefault();
            if(gradient==null){gradient=new GradientEffect();active.Add(gradient);}
            gradient.enabled=true;gradient.top=gradient.bottom=gradient.darkBand=gradient.reflection=Color.red;gradient.strength=1;gradient.replaceTextureColor=true;gradient.preserveSourceEdge=0;
            foreach(var m in active.Where(m=>m.enabled))
            {
                if(m is ColorEffect c){c.tint=Mark(c.tint,Color.white);c.replaceColor=0;c.saturation=1;c.brightness=1;c.contrast=1;}
                if(m is OutlineEffect o)o.color=Mark(o.color,Color.green);
                if(m is BezelEffect z){z.color=Mark(z.color,Color.green);z.highlightColor=Mark(z.highlightColor,Color.blue);z.shadowColor=Mark(z.shadowColor,Color.green);}
                if(m is BevelEffect b){b.highlightColor=Mark(b.highlightColor,Color.blue);b.shadowColor=Mark(b.shadowColor,b.style==BevelStyle.Outer?Color.green:Color.red);}
                if(m is ExtrusionEffect e)e.color=Mark(e.color,Color.green);
                if(m is ShadowEffect s)s.color=Mark(s.color,Color.black);
                if(m is GlowEffect g)g.color=Mark(g.color,Color.green);
            }
            marker.effectJson=EffectPresetData.Write(active);
            Texture2D neutral=null,labels=null,output=null;
            try
            {
                neutral=SpriteRendererCore.Generate(reference);labels=SpriteRendererCore.Generate(marker);
                var a=neutral.GetPixels();var b=labels.GetPixels();var pixels=new Color32[a.Length];
                for(int i=0;i<a.Length;i++)
                {
                    float lum=Mathf.Clamp01(.2126f*Linear(a[i].r)+.7152f*Linear(a[i].g)+.0722f*Linear(a[i].b));
                    float red=Linear(b[i].r),green=Linear(b[i].g),blue=Linear(b[i].b),sum=red+green+blue;
                    if(sum<.0001f){pixels[i]=new Color(lum,0,0,a[i].a);continue;}
                    pixels[i]=new Color(lum*red/sum,lum*green/sum,lum*blue/sum,a[i].a);
                }
                output=new Texture2D(neutral.width,neutral.height,TextureFormat.RGBA32,false,true){hideFlags=HideFlags.HideAndDontSave};output.SetPixels32(pixels);output.Apply();return output;
            }
            catch{if(output!=null)Object.DestroyImmediate(output);throw;}
            finally{if(neutral!=null)Object.DestroyImmediate(neutral);if(labels!=null)Object.DestroyImmediate(labels);}
        }
        public static Texture2D Preview(SpriteRecipe r,Color fill,Color border,float highlight,Color highlightColor,float shadow,float contrast,float brightness,float saturation,float borderBrightness,bool adaptive,BakedGradient fillGradient=null,BakedGradient borderGradient=null,bool borderEnabled=true,float borderStrength=1,bool bevelLighting=true,BakedShine shine=null,float shineTime=0,bool outlineOnly=false)
        {
            var mask=Generate(r);
            try
            {
                bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;
                if(linear){fill=fill.linear;border=border.linear;highlightColor=highlightColor.linear;}
                var pixels=mask.GetPixels();
                for(int i=0;i<pixels.Length;i++)
                {
                    Vector2 pos=new Vector2((i%mask.width+.5f)/mask.width,(i/mask.width+.5f)/mask.height);
                    var f=fillGradient==null?fill:fillGradient.EvaluateFill(fill,pos,linear);
                    var e=borderGradient==null?border:borderGradient.Evaluate(border,pos,linear);
                    float gray=.2126f*f.r+.7152f*f.g+.0722f*f.b;
                    float alpha=f.a;
                    f=Color.LerpUnclamped(new Color(gray,gray,gray,alpha),f,saturation)*brightness;
                    f=new Color(Mathf.Clamp01(f.r),Mathf.Clamp01(f.g),Mathf.Clamp01(f.b),alpha);
                    e*=Mathf.Round(Mathf.Clamp(borderBrightness,0,2)*511.5f)/511.5f;e=new Color(Mathf.Clamp01(e.r),Mathf.Clamp01(e.g),Mathf.Clamp01(e.b),1);
                    float bw=borderEnabled?Mathf.Round(Mathf.Clamp01(borderStrength)*255)/255:0; var edge=e;e=Color.Lerp(f,e,bw);
                    float strength=highlight;
                    if(adaptive)strength*=Mathf.Lerp(.35f,1,Mathf.Clamp01(.2126f*f.r+.7152f*f.g+.0722f*f.b));
                    var p=pixels[i];var h=Color.Lerp(f,highlightColor,Mathf.Clamp01(strength));
                    var c=f*p.r+e*p.g+h*p.b;
                    float total=p.r+p.g+p.b;
                    if(!bevelLighting&&total>.0001f)c=(f*p.r+e*p.g+f*p.b)/total;
                    if(bevelLighting&&total>.0001f&&(Mathf.Abs(contrast-1)>.0001f||shadow<.9999f))c*=Mathf.Lerp(1,Mathf.Pow(Mathf.Clamp01(total),Mathf.Max(.25f,contrast)),Mathf.Clamp01(shadow))/total;
                    if(outlineOnly){alpha*=Mathf.Clamp01(p.g/Mathf.Max(.0001f,total))*bw;c=edge;}
                    if(shine!=null)c=Color.Lerp(c,highlightColor,shine.Amount(pos,p,shineTime,bw));
                    c.r=Mathf.Clamp01(c.r);c.g=Mathf.Clamp01(c.g);c.b=Mathf.Clamp01(c.b);c.a=p.a*alpha;
                    if(linear){c.r=Mathf.LinearToGammaSpace(c.r);c.g=Mathf.LinearToGammaSpace(c.g);c.b=Mathf.LinearToGammaSpace(c.b);}pixels[i]=c;
                }
                var result=new Texture2D(mask.width,mask.height,TextureFormat.RGBA32,false,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear};result.SetPixels(pixels);result.Apply();return result;
            }
            finally{Object.DestroyImmediate(mask);}
        }
        public static void Save(SpriteRecipe r,string path)
        {
            if(!path.StartsWith("Assets/",StringComparison.Ordinal)||!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Choose a PNG inside Assets.");
            var tex=Generate(r);
            try{File.WriteAllBytes(path,tex.EncodeToPNG());}finally{Object.DestroyImmediate(tex);}
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=AssetImporter.GetAtPath(path) as TextureImporter;
            if(imp==null)throw new InvalidOperationException("Mask import failed.");
            imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.sRGBTexture=false;imp.alphaIsTransparency=false;imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Bilinear;imp.npotScale=TextureImporterNPOTScale.None;imp.maxTextureSize=2048;imp.spritePixelsPerUnit=SpriteExport.EffectivePPU(r);
            var settings=new TextureImporterSettings();imp.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;imp.SetTextureSettings(settings);
            imp.spriteBorder=r.nineSlice?SpriteExport.SliceBorders(r):Vector4.zero;imp.SaveAndReimport();
            GeneratedUIAtlas.OnExport(path,true);
            Selection.activeObject=AssetDatabase.LoadAssetAtPath<Sprite>(path);EditorGUIUtility.PingObject(Selection.activeObject);
        }
    }
}
