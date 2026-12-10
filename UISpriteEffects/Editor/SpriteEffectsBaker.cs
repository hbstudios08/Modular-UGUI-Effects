using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Sprites;

namespace ModularUIEffects
{
    public static class SpriteEffectsBaker
    {
        public static void Save(UISpriteEffects effects)
        {
            var sprite=effects.ActiveSprite;
            if(sprite==null || !effects.SpatialSupported){Debug.LogWarning("Bake requires an unrotated, non-tight sprite.",effects);return;}
            string p=EditorUtility.SaveFilePanelInProject("Bake sprite effects",sprite.name+"_Styled","png","Save a new sprite; the original stays unchanged.");
            if(string.IsNullOrEmpty(p))return;
            string sourcePath=AssetDatabase.GetAssetPath(sprite);
            if(string.Equals(sourcePath,p,StringComparison.OrdinalIgnoreCase)){Debug.LogWarning("Choose a different filename to preserve the original sprite.",effects);return;}
            try
            {
                Bake(effects,p,effects.AnimationTime);
                EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Sprite>(p));
            }
            catch(Exception e){Debug.LogException(e,effects);}
        }

        public static void Bake(UISpriteEffects effects,string path,float time=0, bool layout=false)
        {
            if(effects==null || effects.ActiveSprite==null || !effects.SpatialSupported)throw new ArgumentException("Use a Full Rect, unrotated sprite.");
            if(!path.StartsWith("Assets/",StringComparison.Ordinal) || !path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Choose an Assets/*.png path.");
            if(string.Equals(AssetDatabase.GetAssetPath(effects.ActiveSprite),path,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Cannot overwrite the source sprite.");
            var source=effects.ActiveSprite.texture;
            Vector4 bounds=DataUtility.GetOuterUV(effects.ActiveSprite);
            float padding=effects.RequiredPadding();
            int pad=!layout && padding>0?Mathf.CeilToInt(padding)+1:0;
            int w=Mathf.Max(1,Mathf.RoundToInt((bounds.z-bounds.x)*source.width))+2*pad;
            int h=Mathf.Max(1,Mathf.RoundToInt((bounds.w-bounds.y)*source.height))+2*pad;
            if(layout){w=Mathf.Max(1,Mathf.CeilToInt(effects.TargetRect.rect.width));h=Mathf.Max(1,Mathf.CeilToInt(effects.TargetRect.rect.height));}
            int cap=Mathf.Min(4096,SystemInfo.maxTextureSize);
            if(w>cap||h>cap)throw new ArgumentException("Baked image exceeds the texture size limit. Reduce source dimensions or effects.");
            var shader=Shader.Find("Hidden/ModularUI/SpriteEffectsBake");
            if(shader==null)
            {
                foreach(string guid in AssetDatabase.FindAssets("UISpriteEffectsBake t:Shader"))
                {
                    shader=AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid));
                    if(shader!=null && shader.name=="Hidden/ModularUI/SpriteEffectsBake")break;
                    shader=null;
                }
            }
            if(shader==null || !shader.isSupported)throw new InvalidOperationException("Bake shader not found or unsupported.");
            var snapshot=effects.CreateSnapshotMaterial(time,layout);
            if(snapshot==null)throw new InvalidOperationException("Effects shader not found.");
            Material material=null;RenderTexture rt=null;Texture2D png=null;var previous=RenderTexture.active;bool previousSRGB=GL.sRGBWrite;
            try
            {
                material=new Material(shader);material.CopyPropertiesFromMaterial(snapshot);
                if(!layout) material.SetFloat("_FxLayoutMapping",0);
                else if(snapshot.GetFloat("_FxLayoutMapping")<.5f) throw new InvalidOperationException("Layout mapping unavailable. Use a visible filled Sliced or Simple Image in UI Layout Units mode.");
                material.SetVector("_BakeUV",layout ? new Vector4(0,0,1,1) : new Vector4(bounds.x-pad/(float)source.width,bounds.y-pad/(float)source.height,bounds.z+pad/(float)source.width,bounds.w+pad/(float)source.height));
                material.SetColor("_BakeTint",effects.Target.color);
                rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default);
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(source,rt,material,0);
                RenderTexture.active=rt;
                png=new Texture2D(w,h,TextureFormat.RGBA32,false,false);
                png.ReadPixels(new Rect(0,0,w,h),0,0);png.Apply(false,false);
                File.WriteAllBytes(path,png.EncodeToPNG());
            }
            finally
            {
                GL.sRGBWrite=previousSRGB;RenderTexture.active=previous;
                if(rt!=null)RenderTexture.ReleaseTemporary(rt);
                if(png!=null)UnityEngine.Object.DestroyImmediate(png);
                if(material!=null)UnityEngine.Object.DestroyImmediate(material);
                UnityEngine.Object.DestroyImmediate(snapshot);
            }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)throw new InvalidOperationException("Could not import baked PNG.");
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;
            importer.maxTextureSize=Mathf.Max(32,Mathf.NextPowerOfTwo(Mathf.Max(w,h)));importer.spritePixelsPerUnit=effects.ActiveSprite.pixelsPerUnit;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.spriteBorder=Vector4.zero;importer.SaveAndReimport();
        }
    }
}
