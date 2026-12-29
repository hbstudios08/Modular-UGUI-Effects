using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ModularUISprites;

namespace ModularUIEffects
{
    // Editor-only verification. Never reads a texture or checks asset paths in a player.
    internal static class SlicedOutlineOptimizer
    {
        internal static bool TryOptimize(UIBakedSprite tint,Dictionary<Sprite,bool> verificationCache=null)
        {
            if(!tint)return false;
            var image=tint.GetComponent<Image>();
            if(!image||!image.fillCenter||!tint.CanOptimizeOutlineCenter(image.sprite))return false;
            bool verified;
            if(verificationCache==null||!verificationCache.TryGetValue(image.sprite,out verified))
            {
                verified=VerifiedCenter(image.sprite);
                if(verificationCache!=null)verificationCache[image.sprite]=verified;
            }
            if(!verified)return false;
            if(!tint.OptimizeVerifiedOutlineCenter(image.sprite))return false;
            EditorUtility.SetDirty(tint);EditorUtility.SetDirty(image);
            PrefabUtility.RecordPrefabInstancePropertyModifications(tint);
            PrefabUtility.RecordPrefabInstancePropertyModifications(image);
            return true;
        }

        internal static bool CenterHasNoBorder(Color32[] pixels,int width,int height,Vector4 border)
        {
            // Include one source texel around the center for bilinear interpolation.
            if(pixels==null||width<=0||height<=0||pixels.Length!=width*height)return false;
            int x0=Mathf.FloorToInt(border.x)-1, y0=Mathf.FloorToInt(border.y)-1;
            int x1=width-Mathf.FloorToInt(border.z)+1, y1=height-Mathf.FloorToInt(border.w)+1;
            if(x0<0||y0<0||x1>width||y1>height||x1-x0<=2||y1-y0<=2)return false;
            for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)
                if(pixels[y*width+x].g!=0)return false;
            return true;
        }

        static bool VerifiedCenter(Sprite sprite)
        {
            string path=AssetDatabase.GetAssetPath(sprite);
            bool known=false;
            foreach(string name in CanonicalShapeMasks.Names)
                if(path==CanonicalShapeMasks.Folder+"/"+name+"_TintMask.png"){known=true;break;}
            if(!known)return false;
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!importer||importer.spriteImportMode!=SpriteImportMode.Single||importer.sRGBTexture||
               importer.alphaIsTransparency||importer.mipmapEnabled||importer.filterMode==FilterMode.Trilinear||
               importer.textureCompression!=TextureImporterCompression.Uncompressed)return false;
            // Verify actual PNG data, rather than trusting a name or assuming that the stock file was never edited.
            Texture2D texture=null;
            try
            {
                texture=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
                if(!ImageConversion.LoadImage(texture,File.ReadAllBytes(path)))return false;
                var rect=sprite.rect;
                if(rect.x!=0||rect.y!=0||rect.width!=texture.width||rect.height!=texture.height)return false;
                return CenterHasNoBorder(texture.GetPixels32(),texture.width,texture.height,sprite.border);
            }
            catch(Exception e){Debug.LogWarning("Modular UI skipped unverified outline mask: "+path+" ("+e.Message+")");return false;}
            finally{if(texture)UnityEngine.Object.DestroyImmediate(texture);}
        }
    }
}
