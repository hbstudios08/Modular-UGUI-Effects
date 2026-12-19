using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ModularUISprites
{
    // One small reusable RGB mask per solid geometry. Existing artwork is never rewritten.
    internal static class CanonicalShapeMasks
    {
        internal const string Folder="Assets/ModularUIAtlases/DefaultSprites/Masks";
        internal const string Rectangle="ShapeRectangle";
        internal const string RoundedRectangle="ShapeRoundedRectangle";
        internal const string Pill="ShapePill";
        internal static readonly string[] Names={Rectangle,RoundedRectangle,Pill};

        static string PathFor(string name)=>Folder+"/"+name+"_TintMask.png";
        internal static string Ensure(string name,out bool created)
        {
            int width,height;float radius;Vector4 slice;
            switch(name)
            {
                case Rectangle: width=height=64;radius=0;slice=new Vector4(12,12,12,12);break;
                case RoundedRectangle: width=height=128;radius=20;slice=new Vector4(24,24,24,24);break;
                case Pill: width=192;height=96;radius=46;slice=new Vector4(50,47,50,47);break;
                default: throw new ArgumentException("Unknown default shape: "+name);
            }
            string path=PathFor(name);created=!File.Exists(path);
            if(created)
            {
                Directory.CreateDirectory(Folder);
                var texture=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
                try
                {
                    texture.SetPixels32(Pixels(width,height,radius));texture.Apply();
                    File.WriteAllBytes(path,texture.EncodeToPNG());
                }
                finally{UnityEngine.Object.DestroyImmediate(texture);}
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var imp=AssetImporter.GetAtPath(path) as TextureImporter;
                if(!imp)throw new InvalidOperationException("Could not import "+path);
                imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;
                imp.sRGBTexture=false;imp.alphaIsTransparency=false;imp.alphaSource=TextureImporterAlphaSource.FromInput;
                imp.mipmapEnabled=false;imp.isReadable=false;imp.textureCompression=TextureImporterCompression.Uncompressed;
                imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Bilinear;imp.npotScale=TextureImporterNPOTScale.None;
                imp.maxTextureSize=256;imp.spritePixelsPerUnit=200;
                var settings=new TextureImporterSettings();imp.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;imp.SetTextureSettings(settings);
                imp.spriteBorder=slice;imp.SaveAndReimport();
            }
            var existing=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!existing||existing.textureType!=TextureImporterType.Sprite||existing.sRGBTexture||existing.alphaIsTransparency||
               existing.textureCompression!=TextureImporterCompression.Uncompressed)
                throw new InvalidOperationException("Incompatible existing mask; retained without changes: "+path);
            return path;
        }
        static Vector3 Weights(float depth,Vector2 normal)
        {
            float rim=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.5f,3.5f,depth));
            float bevel=(1-rim)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.5f,8.5f,depth)));
            float facing=Vector2.Dot(normal,new Vector2(-.7071068f,.7071068f));
            float highlight=bevel*Mathf.Max(0,facing)*.55f;
            float shadow=1-bevel*Mathf.Max(0,-facing)*.35f;
            return new Vector3(Mathf.Max(0,1-rim-highlight)*shadow,rim,highlight);
        }
        static float SignedDistance(Vector2 p,Vector2 half,float radius,out Vector2 normal)
        {
            var q=new Vector2(Mathf.Abs(p.x),Mathf.Abs(p.y))-half+Vector2.one*radius;
            var outside=new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0));
            float length=outside.magnitude;
            Vector2 n=length>.00001f?outside/length:(q.x>q.y?Vector2.right:Vector2.up);
            normal=new Vector2(n.x*(p.x<0?-1:1),n.y*(p.y<0?-1:1));
            return length+Mathf.Min(Mathf.Max(q.x,q.y),0)-radius;
        }
        internal static Color32[] Pixels(int width,int height,float radius)
        {
            const int samples=4;const float padding=2;
            var half=new Vector2(width*.5f-padding,height*.5f-padding);
            var pixels=new Color32[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                int covered=0;Vector3 rgb=Vector3.zero;
                for(int j=0;j<samples;j++)for(int i=0;i<samples;i++)
                {
                    var point=new Vector2(x+(i+.5f)/samples-width*.5f,y+(j+.5f)/samples-height*.5f);
                    float distance=SignedDistance(point,half,radius,out var normal);
                    if(distance>0)continue;
                    covered++;rgb+=Weights(-distance,normal);
                }
                // Extend border RGB through transparent padding for clean bilinear alpha edges.
                rgb=covered>0?rgb/covered:Vector3.up;
                pixels[y*width+x]=new Color(Mathf.Clamp01(rgb.x),Mathf.Clamp01(rgb.y),Mathf.Clamp01(rgb.z),covered/(float)(samples*samples));
            }
            return pixels;
        }
    }
}
