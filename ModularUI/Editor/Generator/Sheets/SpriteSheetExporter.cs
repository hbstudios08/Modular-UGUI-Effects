using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ModularUISprites
{
    public static class SpriteSheetExporter
    {
        public static bool Save(SpriteRecipe recipe,SpriteSheetSettings settings,string path)
        {
            if(!path.StartsWith("Assets/",StringComparison.Ordinal)||!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Choose an Assets/*.png path.");
            var layout=SpriteSheetLayout.Create(recipe,settings);
            Texture2D tex=null;
            try
            {
                tex=SpriteSheetRenderer.Generate(recipe,settings,(i,n)=>{
                    if(EditorUtility.DisplayCancelableProgressBar("Sprite sheet","Rendering frame "+(i+1)+" / "+n,i/(float)n))throw new OperationCanceledException("Sprite sheet generation canceled.");
                });
                File.WriteAllBytes(path,tex.EncodeToPNG());
            }
            finally{EditorUtility.ClearProgressBar();if(tex!=null)UnityEngine.Object.DestroyImmediate(tex);}
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)throw new InvalidOperationException("PNG import failed.");
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;
            importer.maxTextureSize=Mathf.Max(32,Mathf.NextPowerOfTwo(Mathf.Max(layout.Width,layout.Height)));importer.spritePixelsPerUnit=Mathf.Max(1,recipe.pixelsPerUnit);
            var importSettings=new TextureImporterSettings();importer.ReadTextureSettings(importSettings);importSettings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(importSettings);importer.SaveAndReimport();
            string name=Path.GetFileNameWithoutExtension(path);
            bool sliced=settings.autoSlice&&OptionalSpriteSlicer.TrySlice(path,layout,name);
            if(sliced&&settings.createAnimationClip)CreateClip(path,settings,layout,name);
            Selection.activeObject=AssetDatabase.LoadAssetAtPath<Texture2D>(path);EditorGUIUtility.PingObject(Selection.activeObject);
            return sliced;
        }
        internal static string FrameName(string name,int i)=>name+"_"+i.ToString("D3");
        static void CreateClip(string path,SpriteSheetSettings settings,SpriteSheetLayout layout,string name)
        {
            var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s=>s.name,StringComparer.Ordinal);
            float fps=Mathf.Clamp(settings.fps,1,60);
            var keys=new ObjectReferenceKeyframe[layout.Frames+1];
            for(int i=0;i<layout.Frames;i++)
            {
                if(!sprites.TryGetValue(FrameName(name,i),out var sprite)){Debug.LogWarning("Automatic clip skipped: not all frames were imported.");return;}
                keys[i]=new ObjectReferenceKeyframe{time=i/fps,value=sprite};
            }
            keys[layout.Frames]=new ObjectReferenceKeyframe{time=layout.Frames/fps,value=keys[settings.loop?0:layout.Frames-1].value};
            var clip=new AnimationClip{name=name,frameRate=fps,wrapMode=settings.loop?WrapMode.Loop:WrapMode.Once};
            Type type=settings.clipForUI?typeof(UnityEngine.UI.Image):typeof(SpriteRenderer);
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",type,"m_Sprite"),keys);
            var cs=AnimationUtility.GetAnimationClipSettings(clip);cs.loopTime=settings.loop;AnimationUtility.SetAnimationClipSettings(clip,cs);
            string clipPath=AssetDatabase.GenerateUniqueAssetPath(Path.ChangeExtension(path,".anim").Replace('\\','/'));
            AssetDatabase.CreateAsset(clip,clipPath);AssetDatabase.SaveAssets();
        }
    }

    static class OptionalSpriteSlicer
    {
        const string Ns="UnityEditor.U2D.Sprites.";
        static Type Find(string name)
        {
            foreach(var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t=a.GetType(Ns+name,false);if(t!=null)return t;
            }
            return null;
        }
        static object Read(object o,string name)
        {
            var t=o.GetType();var p=t.GetProperty(name);return p!=null?p.GetValue(o,null):t.GetField(name).GetValue(o);
        }
        static void Write(object o,string name,object value)
        {
            var t=o.GetType();var p=t.GetProperty(name);if(p!=null)p.SetValue(o,value,null);else t.GetField(name).SetValue(o,value);
        }
        public static bool TrySlice(string path,SpriteSheetLayout layout,string prefix)
        {
            try
            {
                var factoryType=Find("SpriteDataProviderFactories");var providerType=Find("ISpriteEditorDataProvider");var rectType=Find("SpriteRect");
                var pairProviderType=Find("ISpriteNameFileIdDataProvider");var pairType=Find("SpriteNameFileIdPair");
                if(factoryType==null||providerType==null||rectType==null||pairProviderType==null||pairType==null)throw new InvalidOperationException("Install the Unity 2D Sprite package to enable automatic slicing.");
                var importer=AssetImporter.GetAtPath(path);
                var factory=Activator.CreateInstance(factoryType);factoryType.GetMethod("Init",Type.EmptyTypes).Invoke(factory,null);
                var get=factoryType.GetMethods().First(m=>m.Name=="GetSpriteEditorDataProviderFromObject"&&m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType.IsInstanceOfType(importer));
                var provider=get.Invoke(factory,new object[]{importer});if(provider==null)throw new InvalidOperationException("No sprite data provider for this texture.");
                providerType.GetMethod("InitSpriteEditorDataProvider").Invoke(provider,null);
                var existing=(Array)providerType.GetMethod("GetSpriteRects").Invoke(provider,null);
                var oldIds=new Dictionary<string,GUID>();
                if(existing!=null)foreach(var old in existing)if(old!=null)oldIds[(string)Read(old,"name")]=(GUID)Read(old,"spriteID");
                var rects=Array.CreateInstance(rectType,layout.Frames);var pairs=Array.CreateInstance(pairType,layout.Frames);
                for(int i=0;i<layout.Frames;i++)
                {
                    string name=SpriteSheetExporter.FrameName(prefix,i);var cell=layout.FrameRect(i);var id=oldIds.TryGetValue(name,out var prev)?prev:GUID.Generate();
                    var rect=Activator.CreateInstance(rectType);Write(rect,"name",name);Write(rect,"spriteID",id);Write(rect,"rect",new Rect(cell.x,cell.y,cell.width,cell.height));Write(rect,"pivot",new Vector2(.5f,.5f));Write(rect,"alignment",SpriteAlignment.Center);
                    rects.SetValue(rect,i);pairs.SetValue(Activator.CreateInstance(pairType,new object[]{name,id}),i);
                }
                providerType.GetMethod("SetSpriteRects").Invoke(provider,new object[]{rects});
                var generic=providerType.GetMethods().First(m=>m.Name=="GetDataProvider"&&m.IsGenericMethodDefinition&&m.GetParameters().Length==0);
                var pairProvider=generic.MakeGenericMethod(pairProviderType).Invoke(provider,null);
                if(pairProvider==null)throw new InvalidOperationException("Sprite name/file ID provider unavailable.");
                pairProviderType.GetMethod("SetNameFileIdPairs").Invoke(pairProvider,new object[]{pairs});
                providerType.GetMethod("Apply").Invoke(provider,null);importer.SaveAndReimport();
                return true;
            }
            catch(Exception e)
            {
                Debug.LogWarning("Sprite sheet saved, but automatic slicing failed. Slice manually in Sprite Editor. "+(e.InnerException??e).Message);
                return false;
            }
        }
    }
}
