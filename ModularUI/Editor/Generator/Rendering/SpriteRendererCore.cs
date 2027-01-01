using UnityEngine;
namespace ModularUISprites
{
    public class ShadowLayer : ISpriteLayer
    {
        public int Order=>0;
        public Color Apply(Color below,PixelContext p,SpriteRecipe r)
        { if(!r.shadowEnabled)return below; float d=p.Shape.Distance(p.Position-r.shadowOffset,p.Half,r); return SpriteMath.Over(below,r.shadowColor,1-Mathf.SmoothStep(0,1,Mathf.Clamp01(d/Mathf.Max(.01f,r.shadowRadius)))); }
    }
    public class GlowLayer : ISpriteLayer
    {
        public int Order=>10;
        public Color Apply(Color below,PixelContext p,SpriteRecipe r)
        { if(!r.glowEnabled)return below; float f=Mathf.Clamp01(1-Mathf.Abs(p.Distance)/Mathf.Max(.01f,r.glowRadius)); return SpriteMath.Over(below,r.glowColor,f*f); }
    }
    public class BodyLayer : ISpriteLayer
    {
        public int Order=>20;
        public Color Apply(Color below,PixelContext p,SpriteRecipe r)
        {
            float outer=SpriteMath.Coverage(p.Distance,r.feather), inner=SpriteMath.Coverage(p.Distance+Mathf.Max(0,r.borderWidth),r.feather);
            if(r.fillEnabled) below=SpriteMath.Over(below,p.Fill.Sample(p.UV,r,false),inner);
            if(r.borderWidth>0) below=SpriteMath.Over(below,p.BorderFill.Sample(p.UV,r,true),Mathf.Max(0,outer-inner));
            return below;
        }
    }
    public static class SpriteRendererCore
    {
        public static Texture2D Generate(SpriteRecipe r,int limit=2048)
        {
            int pad=SpriteExport.CanvasPadding(r);
            if(pad==0)
            {
                if(SpriteExport.GeneratedFrame(r)&&!r.paddingAsShapeInset&&r.padding!=0)
                    return GenerateCore(SpriteExport.InnerRecipe(r,0),limit);
                return GenerateCore(r,limit);
            }
            int w=Mathf.Clamp(r.width,8,2048),h=Mathf.Clamp(r.height,8,2048);
            float scale=Mathf.Min(1f,Mathf.Max(8,limit)/(float)Mathf.Max(w,h));
            int tw=Mathf.Max(1,Mathf.RoundToInt(w*scale)),th=Mathf.Max(1,Mathf.RoundToInt(h*scale));
            int px=Mathf.Min((tw-1)/2,Mathf.RoundToInt(pad*scale)),py=Mathf.Min((th-1)/2,Mathf.RoundToInt(pad*scale));
            int iw=tw-2*px,ih=th-2*py;
            var inner=GenerateCore(SpriteExport.InnerRecipe(r,pad),Mathf.Max(iw,ih));
            Texture2D result=null;
            try
            {
                var pixels=new Color32[tw*th];
                if(inner.width==iw&&inner.height==ih)
                {
                    var src=inner.GetPixels32();
                    for(int y=0;y<ih;y++)System.Array.Copy(src,y*iw,pixels,(y+py)*tw+px,iw);
                }
                else for(int y=0;y<ih;y++)for(int x=0;x<iw;x++)
                    pixels[(y+py)*tw+x+px]=inner.GetPixelBilinear((x+.5f)/iw,(y+.5f)/ih);
                result=new Texture2D(tw,th,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                result.SetPixels32(pixels);result.Apply();return result;
            }
            catch{if(result!=null)Object.DestroyImmediate(result);throw;}
            finally{Object.DestroyImmediate(inner);}
        }
        // Keep renderer choice local: explicit legacy recipes have different export semantics.
        internal static bool UseCompatibilityBake(SpriteRecipe r,bool runtimePreviewSupported)
            => r.useLegacyBake||(!runtimePreviewSupported&&string.IsNullOrEmpty(r.sourceSpriteGuid));
        static Texture2D GenerateCore(SpriteRecipe r,int limit)
        {
            var modules=GeneratorRuntimeEffects.Read(r);
            bool styled=modules.Exists(m=>m.enabled&&GeneratorRuntimeEffects.IsShaderEffect(m));
            bool captured=!string.IsNullOrEmpty(r.sourceSpriteGuid);
            if(!styled&&!captured)return GenerateBase(r,limit);
            if(r.useLegacyBake && captured)throw new System.InvalidOperationException("Captured source requires the runtime renderer. Clear captured source to use legacy bake.");
            bool runtimeSupported=RuntimeSpritePreview.IsSupported;
            if(captured&&!runtimeSupported)throw new System.InvalidOperationException("Captured sprite preview requires Built-in Render Pipeline. Clear the captured source to bake a generated shape in SRP.");
            bool compatibility=UseCompatibilityBake(r,runtimeSupported);
            var source=GenerateBase(r,compatibility?limit:2048);
            int w=Mathf.Clamp(r.width,8,2048),h=Mathf.Clamp(r.height,8,2048);
            float scale=Mathf.Min(1f,Mathf.Max(8,limit)/(float)Mathf.Max(w,h));
            try{return compatibility?GeneratorRuntimeEffects.Render(source,r,modules,!r.useLegacyBake):RuntimeSpritePreview.Render(source,r,Mathf.Max(1,Mathf.RoundToInt(w*scale)),Mathf.Max(1,Mathf.RoundToInt(h*scale)));}
            finally{Object.DestroyImmediate(source);}
        }
        public static Texture2D GenerateBase(SpriteRecipe r,int limit=2048)
        {
            if(r.neutralEffectBase)
            {
                r=JsonUtility.FromJson<SpriteRecipe>(JsonUtility.ToJson(r));
                r.fill="Solid";r.color=Color.white;r.borderFill="Solid";r.borderColor=Color.white;
                if(r.fillEnabled)r.borderWidth=0;
                r.glowEnabled=false;r.shadowEnabled=false;r.Set("bevel.enabled",0);
            }
            int w=Mathf.Clamp(r.width,8,2048),h=Mathf.Clamp(r.height,8,2048);
            float scale=Mathf.Min(1f,Mathf.Max(8,limit)/(float)Mathf.Max(w,h));
            int tw=Mathf.Max(1,Mathf.RoundToInt(w*scale)),th=Mathf.Max(1,Mathf.RoundToInt(h*scale));
            var half=new Vector2(Mathf.Max(.5f,w*.5f-r.padding),Mathf.Max(.5f,h*.5f-r.padding));
            var shape=SpriteModules.Shape(r.shape); var fill=SpriteModules.Fill(r.fill); var border=SpriteModules.Fill(r.borderFill);
            var pixels=new Color32[tw*th];
            for(int y=0;y<th;y++)for(int x=0;x<tw;x++)
            {
                int ss=r.shape=="Ellipse"?Mathf.Clamp(r.supersampling,1,4):1;
                Color sum=Color.clear;
                for(int j=0;j<ss;j++)for(int i=0;i<ss;i++)
                {
                    Vector2 uv=new Vector2((x+(i+.5f)/ss)/tw,(y+(j+.5f)/ss)/th),pos=new Vector2((uv.x-.5f)*w,(uv.y-.5f)*h);
                    var p=new PixelContext{Position=pos,UV=uv,Half=half,Shape=shape,Distance=shape.Distance(pos,half,r),Fill=fill,BorderFill=border};
                    Color c=Color.clear;
                    foreach(var layer in SpriteModules.Layers)c=layer.Apply(c,p,r);
                    sum+=new Color(c.r*c.a,c.g*c.a,c.b*c.a,c.a);
                }
                float alpha=sum.a/(ss*ss);
                pixels[y*tw+x]=sum.a>0.00001f?new Color(sum.r/sum.a,sum.g/sum.a,sum.b/sum.a,alpha):Color.clear;
            }
            var tex=new Texture2D(tw,th,TextureFormat.RGBA32,false);tex.SetPixels32(pixels);tex.Apply();tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;tex.hideFlags=HideFlags.HideAndDontSave;return tex;
        }
    }
}
