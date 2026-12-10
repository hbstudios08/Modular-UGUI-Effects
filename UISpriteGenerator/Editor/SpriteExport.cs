using System.IO;
using UnityEditor;
using UnityEngine;
namespace ModularUISprites
{
    public static class SpriteExport
    {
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
            imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Bilinear;imp.npotScale=TextureImporterNPOTScale.None;imp.maxTextureSize=2048;imp.spritePixelsPerUnit=Mathf.Max(1,r.pixelsPerUnit);
            var settings=new TextureImporterSettings();imp.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;imp.SetTextureSettings(settings);
            float w=Mathf.Clamp(r.width,8,2048),h=Mathf.Clamp(r.height,8,2048);
            var s=new Vector4(Mathf.Clamp(r.slice.x,0,w-1),Mathf.Clamp(r.slice.y,0,h-1),Mathf.Clamp(r.slice.z,0,w-1),Mathf.Clamp(r.slice.w,0,h-1));
            if(s.x+s.z>w-1){float f=(w-1)/(s.x+s.z);s.x*=f;s.z*=f;}
            if(s.y+s.w>h-1){float f=(h-1)/(s.y+s.w);s.y*=f;s.w*=f;}
            imp.spriteBorder=r.nineSlice?s:Vector4.zero;imp.SaveAndReimport();
            Selection.activeObject=AssetDatabase.LoadAssetAtPath<Sprite>(path);EditorGUIUtility.PingObject(Selection.activeObject);
        }
    }
}
