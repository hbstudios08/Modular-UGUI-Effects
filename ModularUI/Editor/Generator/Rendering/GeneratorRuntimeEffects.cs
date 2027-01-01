using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ModularUIEffects;

namespace ModularUISprites
{
    internal static class GeneratorRuntimeEffects
    {
        public static List<SpriteEffectModule> Read(SpriteRecipe r) => string.IsNullOrWhiteSpace(r.effectJson)?new List<SpriteEffectModule>():EffectPresetData.Read(r.effectJson);
        public static bool IsShaderEffect(SpriteEffectModule m) => m is ColorEffect || m is GradientEffect || m is GlowEffect || m is BlurEffect || m is OutlineEffect || m is ShadowEffect || m is ShineEffect || m is DissolveEffect || m is PulseEffect || m is BevelEffect || m is BezelEffect || m is ExtrusionEffect || m is LiquidGlassEffect;
        public static string[] LiveOnly(SpriteRecipe r) => Read(r).Where(m=>m.enabled&&!IsShaderEffect(m)).Select(m=>m.Id).ToArray();
        public static void CheckExport(SpriteRecipe r)
        {
            var missing=LiveOnly(r);
            if(missing.Length>0&&!r.allowOmitLiveEffects)throw new InvalidOperationException("PNG cannot bake live effects: "+string.Join(", ",missing)+". Enable 'Export without live-only effects' or apply them live to an Image.");
        }
        public static Texture2D Backdrop(SpriteRecipe r) => string.IsNullOrEmpty(r.glassBackdropGuid)?null:AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(r.glassBackdropGuid));
        public static Texture2D Render(Texture2D source,SpriteRecipe recipe,List<SpriteEffectModule> modules,bool fitGeneratedFrame=false)
        {
            var shader=Shader.Find("Hidden/ModularUI/SpriteEffectsBake");
            if(shader==null)foreach(string guid in AssetDatabase.FindAssets("UISpriteEffectsBake t:Shader"))
            {
                var candidate=AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid));
                if(candidate!=null&&candidate.name=="Hidden/ModularUI/SpriteEffectsBake"){shader=candidate;break;}
            }
            if(shader==null||!shader.isSupported)throw new InvalidOperationException("Runtime effect bake shader missing or unsupported. Install UISpriteEffects V10.");
            Material mat=null;RenderTexture rt=null;Texture2D output=null;
            var previous=RenderTexture.active;bool previousSRGB=GL.sRGBWrite;
            try
            {
                mat=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
                var uv=new Vector4(0,0,1,1);
                mat.SetVector("_SpriteBounds",uv);mat.SetVector("_BakeUV",uv);mat.SetColor("_BakeTint",Color.white);
                mat.SetFloat("_SpatialAllowed",1);mat.SetFloat("_FxLayoutMapping",1);mat.SetFloat("_FxScalingMode",0);
                float layoutW=recipe.effectLayoutSize.x>0?recipe.effectLayoutSize.x:Mathf.Clamp(recipe.width,8,2048);
                float layoutH=recipe.effectLayoutSize.y>0?recipe.effectLayoutSize.y:Mathf.Clamp(recipe.height,8,2048);
                mat.SetVector("_FxLayoutSize",new Vector4(layoutW,layoutH,0,0));
                mat.SetVector("_FxInnerLayout",uv);mat.SetVector("_FxInnerUV",uv);mat.SetVector("_FxOuterUV",uv);
                // Reserve effect space inside the generated image instead of sampling
                // a camera. The final PNG and its separate canvas margin stay unchanged.
                if(fitGeneratedFrame)
                {
                    float w=Mathf.Clamp(recipe.width,8,2048),h=Mathf.Clamp(recipe.height,8,2048);
                    var frame=SpriteExport.FrameSize(recipe,layoutW,layoutH,w/h,w,h);
                    float scale=Mathf.Max(1,Mathf.Max(frame.x/layoutW,frame.y/layoutH));
                    if(scale>1)
                    {
                        float inset=(1-1/scale)*.5f,outer=(scale-1)*.5f;
                        mat.SetVector("_FxInnerLayout",new Vector4(inset,inset,1-inset,1-inset));
                        mat.SetVector("_FxOuterUV",new Vector4(-outer,-outer,1+outer,1+outer));
                        mat.SetVector("_FxLayoutSize",new Vector4(layoutW*scale,layoutH*scale,0,0));
                    }
                }
                var backdrop=Backdrop(recipe);
                mat.SetTexture("_GlassBackdrop",backdrop!=null?backdrop:Texture2D.whiteTexture);mat.SetFloat("_GlassHasBackdrop",backdrop!=null?1:0);
                foreach(var m in modules)if(IsShaderEffect(m))m.Apply(mat,recipe.effectTime,m.enabled);
                rt=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default);
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(source,rt,mat,0);RenderTexture.active=rt;
                output=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                output.ReadPixels(new Rect(0,0,source.width,source.height),0,0);output.Apply(false,false);return output;
            }
            catch{if(output!=null)UnityEngine.Object.DestroyImmediate(output);throw;}
            finally{GL.sRGBWrite=previousSRGB;RenderTexture.active=previous;if(rt!=null)RenderTexture.ReleaseTemporary(rt);if(mat!=null)UnityEngine.Object.DestroyImmediate(mat);}
        }
    }
    internal sealed class GeneratorEffectSettings : ScriptableObject
    {
        [SerializeReference] public List<SpriteEffectModule> modules=new List<SpriteEffectModule>();
    }
}
