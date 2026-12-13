using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace ModularUISprites
{
    internal static class GeneratedUIAtlas
    {
        const string Folder="Assets/ModularUIAtlases";
        const string Pref="ModularUI.AutoAtlas";
        public static bool Auto {get=>EditorPrefs.GetBool(Pref,true);set=>EditorPrefs.SetBool(Pref,value);}
        static string PathFor(bool mask)
        {
            string path=Folder+(mask?"/BakedMasks.spriteatlasv2":"/NormalSprites.spriteatlasv2");
            string legacy=Folder+"/TintableMasks.spriteatlasv2";
            return mask && AssetImporter.GetAtPath(path)==null && AssetImporter.GetAtPath(legacy)!=null ? legacy : path;
        }
        static IEnumerable<string> AtlasPaths()=>AssetDatabase.FindAssets("t:SpriteAtlas").Concat(AssetDatabase.FindAssets("t:SpriteAtlasAsset")).Select(AssetDatabase.GUIDToAssetPath).Distinct();
        static bool Contains(string atlasPath,string path)
        {
            var atlas=AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            return atlas!=null&&atlas.GetPackables().Any(o=>{if(o==null)return false;var p=AssetDatabase.GetAssetPath(o);return p==path||(AssetDatabase.IsValidFolder(p)&&path.StartsWith(p+"/",StringComparison.Ordinal));});
        }
        static void Ensure(bool mask,IEnumerable<string> paths)
        {
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets","ModularUIAtlases");
            string target=PathFor(mask);bool exists=AssetImporter.GetAtPath(target)!=null;
            var candidates=new List<Object>();var atlases=AtlasPaths().ToArray();
            foreach(var p in paths.Distinct())
            {
                var imp=AssetImporter.GetAtPath(p) as TextureImporter;
                if(!p.StartsWith("Assets/")||imp==null||imp.textureType!=TextureImporterType.Sprite||imp.sRGBTexture==mask)continue;
                if(atlases.Any(a=>a!=target&&Contains(a,p))){Debug.LogWarning("Modular UI: already assigned to another atlas; skipped "+p);continue;}
                if(exists&&Contains(target,p))continue;
                var asset=AssetDatabase.LoadAssetAtPath<Texture2D>(p);if(asset!=null)candidates.Add(asset);
            }
            if(!exists||candidates.Count>0)
            {
                var asset=exists?SpriteAtlasAsset.Load(target):new SpriteAtlasAsset();
                if(asset==null)throw new InvalidOperationException("Cannot load "+target);
                if(candidates.Count>0)asset.Add(candidates.ToArray());
                SpriteAtlasAsset.Save(asset,target);AssetDatabase.ImportAsset(target,ImportAssetOptions.ForceSynchronousImport);
            }
            var importer=AssetImporter.GetAtPath(target) as SpriteAtlasImporter;
            if(importer==null)throw new InvalidOperationException("Sprite Atlas V2 importer missing. Check Editor Sprite Packer settings.");
            var pack=importer.packingSettings;pack.enableRotation=false;pack.enableTightPacking=false;pack.padding=8;pack.enableAlphaDilation=true;importer.packingSettings=pack;
            var tex=importer.textureSettings;tex.sRGB=!mask;tex.generateMipMaps=false;tex.readable=false;tex.filterMode=FilterMode.Bilinear;importer.textureSettings=tex;
            foreach(string platform in new[]{"DefaultTexturePlatform","Android","iPhone","Standalone"})
            {
                var settings=importer.GetPlatformSettings(platform);settings.maxTextureSize=2048;settings.textureCompression=TextureImporterCompression.Uncompressed;settings.format=TextureImporterFormat.RGBA32;settings.overridden=platform!="DefaultTexturePlatform";importer.SetPlatformSettings(settings);
            }
            importer.includeInBuild=true;importer.SaveAndReimport();
        }
        internal static void AddBatch(bool mask,IEnumerable<string> paths) => Ensure(mask,paths);
        public static void OnExport(string path,bool mask)
        {
            if(!Auto)return;
            try{Ensure(mask,new[]{path});}catch(Exception e){Debug.LogWarning("Sprite saved, atlas assignment failed: "+e.Message);}
        }
        internal static void Create(){Ensure(false,Array.Empty<string>());Ensure(true,Array.Empty<string>());Selection.activeObject=AssetDatabase.LoadAssetAtPath<SpriteAtlas>(PathFor(false));}
        internal static void AddSelected()
        {
            var paths=Selection.objects.SelectMany(o=>{var p=AssetDatabase.GetAssetPath(o);return AssetDatabase.IsValidFolder(p)?AssetDatabase.FindAssets("t:Texture2D",new[]{p}).Select(AssetDatabase.GUIDToAssetPath):new[]{p};}).Distinct().ToArray();
            Ensure(false,paths.Where(p=>AssetImporter.GetAtPath(p) is TextureImporter t&&t.sRGBTexture));
            Ensure(true,paths.Where(p=>AssetImporter.GetAtPath(p) is TextureImporter t&&!t.sRGBTexture&&p.EndsWith("_TintMask.png",StringComparison.OrdinalIgnoreCase)));
        }
        internal static void Scan()
        {
            var paths=AtlasPaths().ToArray();var images=Object.FindObjectsByType<Image>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);int missing=0,conflicts=0;
            foreach(var image in images)
            {
                var s=image.overrideSprite!=null?image.overrideSprite:image.sprite;if(s==null)continue;
                string p=AssetDatabase.GetAssetPath(s);var matches=paths.Where(a=>Contains(a,p)).ToArray();
                if(matches.Length==0){missing++;Debug.Log("Unassigned sprite: "+p,image);}
                if(matches.Length>1){conflicts++;Debug.LogWarning("Multiple atlas memberships: "+p,image);}
                bool mask=image.GetComponent<ModularUIEffects.UIBakedSprite>() is ModularUIEffects.UIBakedSprite fx&&fx.enabled;
                if(mask&&AssetImporter.GetAtPath(p) is TextureImporter t&&(t.sRGBTexture||t.alphaIsTransparency||t.textureCompression!=TextureImporterCompression.Uncompressed)){conflicts++;Debug.LogWarning("Tint mask import settings need linear, uncompressed data: "+p,image);}
                foreach(var a in matches)if(mask&&AssetImporter.GetAtPath(a) is SpriteAtlasImporter ai&&ai.textureSettings.sRGB){conflicts++;Debug.LogWarning("Tint mask in sRGB atlas: "+a,image);}
            }
            Debug.Log($"Modular UI atlas scan: {images.Length} active Images, {missing} without atlas membership, {conflicts} warnings. Canvas/material/texture groups are candidates, not draw calls.");
            foreach(var g in images.GroupBy(i=>new {i.canvas, i.material, i.mainTexture}))Debug.Log($"Candidate group: {g.Count()} Images, Canvas={g.Key.canvas}, material={g.Key.material}, texture={g.Key.mainTexture}");
            foreach(var a in paths){var atlas=AssetDatabase.LoadAssetAtPath<SpriteAtlas>(a);if(atlas!=null)Debug.Log($"Atlas {a}: {atlas.spriteCount} packed sprites (preview may be stale).");}
        }
    }
}
