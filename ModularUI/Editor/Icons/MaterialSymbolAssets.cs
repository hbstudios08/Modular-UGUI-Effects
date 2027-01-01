using System;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using Object=UnityEngine.Object;

namespace ModularUIEffects
{
    internal static class MaterialSymbolAssets
    {
        internal const string Root="Assets/ModularUIIcons";
        internal const string Folder=Root+"/Generated";
        const string AtlasPath=Root+"/MaterialSymbols.spriteatlasv2";
        static void EnsureFolder(string folder)
        {
            if(AssetDatabase.IsValidFolder(folder))return;
            var parent=folder.Substring(0,folder.LastIndexOf('/'));
            EnsureFolder(parent);AssetDatabase.CreateFolder(parent,folder.Substring(folder.LastIndexOf('/')+1));
        }
        internal static Sprite GetOrCreate(string name,MaterialSymbolStyle style,bool fill,int size,bool atlas=true,BakedPalette preset=BakedPalette.Custom)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)throw new InvalidOperationException("Generate icons outside Play Mode.");
            if(size!=64 && size!=128 && size!=256)throw new ArgumentOutOfRangeException(nameof(size));
            var catalog=MaterialSymbolCatalog.Load(style,fill);
            if(!catalog.Has(name))throw new ArgumentException("Unknown Material Symbol: "+name);
            string path=Folder+"/"+style+"_"+(fill?"Filled":"Unfilled")+"_"+name+(preset==BakedPalette.Custom?"":"_MUITheme"+preset)+"_"+size+".png";
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(!sprite)
            {
                EnsureFolder(Folder);
                if(!File.Exists(path))
                {
                    var texture=MaterialSymbolRasterizer.Render(catalog.Get(name),size);
                    try{if(preset!=BakedPalette.Custom)Colorize(texture,preset);File.WriteAllBytes(path,texture.EncodeToPNG());}finally{Object.DestroyImmediate(texture);}
                }
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(!importer)throw new InvalidOperationException("Could not import "+path);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=100;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
                importer.sRGBTexture=true;importer.npotScale=TextureImporterNPOTScale.None;
                importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.isReadable=false;
                importer.SaveAndReimport();sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if(!sprite)throw new InvalidOperationException("Sprite import failed: "+path);
            }
            if(atlas)EnsureAtlas();
            return sprite;
        }
        // Bake the preset into the glyph's RGB, keeping its original coverage and native Image rendering.
        internal static void Colorize(Texture2D texture,BakedPalette preset)
        {
            if(preset==BakedPalette.Custom)return;
            var gradient=new BakedGradient();
            BakedGradient.ApplyPalette(preset,gradient,new BakedGradient(),out var top,out _);
            if(preset==BakedPalette.Gold||preset==BakedPalette.Yellow||preset==BakedPalette.Silver||preset==BakedPalette.Bronze)gradient.mode=BakedGradientMode.Metallic;
            var pixels=texture.GetPixels32();
            for(int y=0;y<texture.height;y++)
            {
                var row=gradient.EvaluateFill(top,new Vector2(.5f,y/(float)Mathf.Max(1,texture.height-1)));
                for(int x=0;x<texture.width;x++)
                {
                    int index=y*texture.width+x;
                    var color=row;color.a*=pixels[index].a/255f;pixels[index]=color;
                }
            }
            texture.SetPixels32(pixels);texture.Apply(false,false);
        }
        internal static void EnsureAtlas()
        {
            // One dedicated atlas containing only icons actually saved, never the catalog.
            if(AssetImporter.GetAtPath(AtlasPath)!=null)return;
            try
            {
                EnsureFolder(Folder);
                var atlas=new SpriteAtlasAsset();atlas.Add(new Object[]{AssetDatabase.LoadAssetAtPath<DefaultAsset>(Folder)});
                SpriteAtlasAsset.Save(atlas,AtlasPath);
                AssetDatabase.ImportAsset(AtlasPath,ImportAssetOptions.ForceSynchronousImport);
                var imp=AssetImporter.GetAtPath(AtlasPath) as SpriteAtlasImporter;
                if(!imp)throw new InvalidOperationException("Sprite Atlas V2 importer unavailable.");
                var pack=imp.packingSettings;pack.enableRotation=false;pack.enableTightPacking=false;pack.padding=4;pack.enableAlphaDilation=true;imp.packingSettings=pack;
                var tex=imp.textureSettings;tex.sRGB=true;tex.generateMipMaps=false;tex.readable=false;tex.filterMode=FilterMode.Bilinear;imp.textureSettings=tex;
                imp.includeInBuild=true;imp.SaveAndReimport();
            }
            catch(Exception e){Debug.LogWarning("Material Symbols: sprite is available, atlas setup failed: "+e.Message);}
        }
    }
}
