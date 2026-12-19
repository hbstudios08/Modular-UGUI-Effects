using System.IO;
using UnityEditor;
using UnityEngine;
using ModularUIEffects;
namespace ModularUISprites
{
    public static class SpriteExport
    {
        internal static float EffectivePPU(SpriteRecipe r)
        {
            if(!r.nineSlice||!r.autoSlice)return Mathf.Max(1,r.pixelsPerUnit);
            float w=Mathf.Clamp(r.width,8,2048),h=Mathf.Clamp(r.height,8,2048);
            float lw=r.effectLayoutSize.x>0?r.effectLayoutSize.x:w,lh=r.effectLayoutSize.y>0?r.effectLayoutSize.y:h;
            return Mathf.Max(1,Mathf.Max(w/lw,h/lh)*Mathf.Max(1,r.previewReferencePPU));
        }
        internal static Vector4 SliceBorders(SpriteRecipe r,bool baseOnly=false)
        {
            float w=Mathf.Clamp(r.width,8,2048),h=Mathf.Clamp(r.height,8,2048);
            var requested=r.autoSlice?EstimateBorders(r,w,h,baseOnly):r.slice;
            var s=new Vector4(Mathf.Clamp(requested.x,0,w-1),Mathf.Clamp(requested.y,0,h-1),Mathf.Clamp(requested.z,0,w-1),Mathf.Clamp(requested.w,0,h-1));
            if(s.x+s.z>w-1){float f=(w-1)/(s.x+s.z);s.x*=f;s.z*=f;}
            if(s.y+s.w>h-1){float f=(h-1)/(s.y+s.w);s.y*=f;s.w*=f;}
            return s;
        }
        internal static bool GeneratedFrame(SpriteRecipe r) => !r.useLegacyBake&&string.IsNullOrEmpty(r.sourceSpriteGuid);
        internal static bool PreserveOuter(SpriteRecipe r) => r.autoEffectPadding&&r.previewExpand&&r.preserveOuterEffectsAtZeroPadding;
        internal static int CanvasPadding(SpriteRecipe r)
        {
            if(!GeneratedFrame(r)||r.paddingAsShapeInset)return 0;
            int w=Mathf.Clamp(r.width,8,2048),h=Mathf.Clamp(r.height,8,2048);
            return Mathf.Clamp(Mathf.RoundToInt(r.padding),0,(Mathf.Min(w,h)-8)/2);
        }
        internal static SpriteRecipe InnerRecipe(SpriteRecipe r,int pad)
        {
            var inner=JsonUtility.FromJson<SpriteRecipe>(JsonUtility.ToJson(r));
            int w=Mathf.Clamp(r.width,8,2048),h=Mathf.Clamp(r.height,8,2048);
            inner.width=w-2*pad;inner.height=h-2*pad;
            inner.effectLayoutSize=new Vector2((r.effectLayoutSize.x>0?r.effectLayoutSize.x:w)*inner.width/w,(r.effectLayoutSize.y>0?r.effectLayoutSize.y:h)*inner.height/h);
            inner.padding=0;inner.paddingAsShapeInset=true;
            return inner;
        }
        static bool ActiveEffect(SpriteRecipe r,SpriteEffectModule m)
        {
            return m!=null&&m.enabled&&GeneratorRuntimeEffects.IsShaderEffect(m)&&
                (r.previewHighQuality||UIEffectsQuality.Current!=UIEffectsQualityLevel.Low||!(m is BlurEffect||m is LiquidGlassEffect));
        }
        internal static float EffectPadding(SpriteRecipe r)
        {
            float padding=0;
            foreach(var m in GeneratorRuntimeEffects.Read(r))if(ActiveEffect(r,m))padding=Mathf.Max(padding,m.Padding);
            return Mathf.Clamp(padding,0,64);
        }
        static float EffectUnits(SpriteRecipe r,float lw,float lh,float sw,float sh)
        {
            if(r.previewScalingMode==(int)EffectScalingMode.Relative)return Mathf.Min(lw,lh)*.01f;
            if(r.previewScalingMode==(int)EffectScalingMode.ScreenPixels)return 1/Mathf.Max(.001f,Mathf.Min(r.previewScreenScale.x,r.previewScreenScale.y));
            if(r.previewScalingMode==(int)EffectScalingMode.TexturePixels)return Mathf.Max(lw/sw,lh/sh);
            return 1;
        }
        internal static Vector2 FrameSize(SpriteRecipe r,float lw,float lh,float outputAspect,float sw,float sh,bool baked=false)
        {
            if(!baked&&GeneratedFrame(r))
            {
                if(!PreserveOuter(r))return new Vector2(lw,lh);
                float required=EffectPadding(r);
                if(required<=0)return new Vector2(lw,lh);
                float reserve=(required+1)*EffectUnits(r,lw,lh,sw,sh);
                float insetX=Mathf.Max(0,r.padding)*lw/sw,insetY=Mathf.Max(0,r.padding)*lh/sh;
                return new Vector2(lw+2*Mathf.Max(0,reserve-insetX),lh+2*Mathf.Max(0,reserve-insetY));
            }
            float padding=0;
            if(!baked&&!r.useLegacyBake&&r.autoEffectPadding&&r.previewExpand)
            {
                float required=EffectPadding(r);
                if(required>0)padding=(required+1)*EffectUnits(r,lw,lh,sw,sh);
            }
            float frameH=Mathf.Max(lh+2*padding,(lw+2*padding)/outputAspect);
            return new Vector2(frameH*outputAspect,frameH);
        }
        static Vector4 EstimateBorders(SpriteRecipe r,float w,float h,bool baseOnly)
        {
            int pad=baseOnly?0:CanvasPadding(r);
            if(!baseOnly&&GeneratedFrame(r)&&!r.paddingAsShapeInset&&r.padding!=0)
                return EstimateBorders(InnerRecipe(r,pad),w-2*pad,h-2*pad,false)+Vector4.one*pad;
            float lw=r.effectLayoutSize.x>0?r.effectLayoutSize.x:w,lh=r.effectLayoutSize.y>0?r.effectLayoutSize.y:h;
            float outside=0,inside=0;
            var source=baseOnly?null:RuntimeSpritePreview.Source(r);
            bool styled=false, runtimeRender=false;
            if(!baseOnly)foreach(var m in GeneratorRuntimeEffects.Read(r))
            {
                if(m==null||!m.enabled||!GeneratorRuntimeEffects.IsShaderEffect(m))continue;
                runtimeRender=true;
                if(!ActiveEffect(r,m))continue;
                styled=true;outside=Mathf.Max(outside,m.Padding);
                if(m is BevelEffect b)inside=Mathf.Max(inside,b.thickness);
                if(m is BezelEffect z)inside=Mathf.Max(inside,z.TotalThickness);
            }
            float sw=source!=null?source.rect.width:w,sh=source!=null?source.rect.height:h;
            float units=EffectUnits(r,lw,lh,sw,sh);
            var frame=baseOnly||r.useLegacyBake||(!runtimeRender&&source==null)?new Vector2(lw,lh):FrameSize(r,lw,lh,w/h,sw,sh);
            float sx=w/frame.x,sy=h/frame.y;
            float px=Mathf.Max(0,(w-lw*sx)*.5f),py=Mathf.Max(0,(h-lh*sy)*.5f);
            var scale=new Vector4(sx,sy,sx,sy);
            Vector4 edge;
            if(source!=null && r.sourceImageType==(int)UnityEngine.UI.Image.Type.Sliced)edge=Vector4.Scale(source.border*Mathf.Max(1,r.previewReferencePPU)/(source.pixelsPerUnit*Mathf.Max(.01f,r.sourcePixelsMultiplier)),scale);
            else if(source!=null)edge=source.border.sqrMagnitude>0?Vector4.Scale(source.border,new Vector4(lw/sw,lh/sh,lw/sw,lh/sh)):Vector4.zero;
            else {float corner=r.shape=="Rounded Rectangle"?Mathf.Clamp(r.cornerRadius,0,Mathf.Max(.5f,Mathf.Min(w,h)*.5f-r.padding)):0;float b=(r.padding+corner+(r.fillEnabled?0:r.borderWidth)+r.feather);edge=new Vector4(b*lw/w,b*lh/h,b*lw/w,b*lh/h);}
            if(source==null||r.sourceImageType!=(int)UnityEngine.UI.Image.Type.Sliced)edge=Vector4.Scale(edge,scale);
            float extra=styled?(inside+outside+1)*units:0;
            return new Vector4(Mathf.Ceil(px+edge.x+extra*sx),Mathf.Ceil(py+edge.y+extra*sy),Mathf.Ceil(px+edge.z+extra*sx),Mathf.Ceil(py+edge.w+extra*sy));
        }
        public static void Save(SpriteRecipe r,string path,bool baseOnly=false)
        {
            if(string.IsNullOrEmpty(path))return;
            if(!path.StartsWith("Assets/",System.StringComparison.Ordinal) || !path.EndsWith(".png",System.StringComparison.OrdinalIgnoreCase))throw new System.ArgumentException("Choose a PNG inside Assets.");
            if(!baseOnly)GeneratorRuntimeEffects.CheckExport(r);
            var tex=baseOnly?SpriteRendererCore.GenerateBase(r):SpriteRendererCore.Generate(r);
            try{File.WriteAllBytes(path,tex.EncodeToPNG());}finally{Object.DestroyImmediate(tex);}
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=AssetImporter.GetAtPath(path) as TextureImporter;
            if(imp==null)throw new System.InvalidOperationException("PNG import failed.");
            imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.sRGBTexture=true;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Bilinear;imp.npotScale=TextureImporterNPOTScale.None;imp.maxTextureSize=2048;imp.spritePixelsPerUnit=EffectivePPU(r);
            var settings=new TextureImporterSettings();imp.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;imp.SetTextureSettings(settings);
            var s=SliceBorders(r,baseOnly);
            imp.spriteBorder=r.nineSlice?s:Vector4.zero;imp.SaveAndReimport();
            GeneratedUIAtlas.OnExport(path,false);
            Selection.activeObject=AssetDatabase.LoadAssetAtPath<Sprite>(path);EditorGUIUtility.PingObject(Selection.activeObject);
        }
    }
}
