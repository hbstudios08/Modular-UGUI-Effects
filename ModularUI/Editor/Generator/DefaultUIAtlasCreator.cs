using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using ModularUIEffects;

namespace ModularUISprites
{
    internal static class DefaultUIAtlasCreator
    {
        const string Root="Assets/ModularUIAtlases/DefaultSprites";
        sealed class Item
        {
            public SpriteRecipe recipe;
            public bool mask;
            public string Path => Root+(mask?"/Masks/":"/Normal/")+recipe.name+(mask?"_TintMask.png":".png");
        }
        static SpriteRecipe Shape(string name,int w,int h,float radius,bool slice,bool ring=false,bool circle=false)
        {
            var r=SpriteRecipe.CreateNeutral();
            r.name=name;r.width=w;r.height=h;r.cornerRadius=radius;r.shape=circle?"Ellipse":"Rounded Rectangle";
            r.nineSlice=slice;r.autoSlice=slice;r.fillEnabled=!ring;r.borderWidth=ring?4:0;
            r.effectLayoutSize=new Vector2(w/2f,h/2f);r.pixelsPerUnit=200;
            r.padding=2;r.paddingAsShapeInset=false;r.supersampling=2;
            return r;
        }
        static SpriteRecipe Styled(SpriteRecipe r,string effect)
        {
            var asset=Resources.Load<TextAsset>("ModularUI/Presets/"+effect);
            if(asset==null)throw new InvalidOperationException("Missing default effect: "+effect);
            r.effectJson=asset.text;
            return r;
        }
        static IEnumerable<Item> Catalog()
        {
            yield return new Item{recipe=Shape("Rectangle",64,64,0,true)};
            yield return new Item{recipe=Shape("RoundedRectangle",128,128,16,true)};
            yield return new Item{recipe=Shape("RoundedButton",256,96,18,true)};
            yield return new Item{recipe=Shape("Pill",256,96,46,true)};
            yield return new Item{recipe=Shape("Circle",128,128,0,false,false,true)};
            yield return new Item{recipe=Shape("CircleRing",128,128,0,false,true,true)};
            yield return new Item{recipe=Shape("RoundedOutline",128,128,16,true,true)};
            yield return new Item{recipe=Shape("RectangleOutline",64,64,0,true,true)};
            yield return new Item{mask=true,recipe=Styled(Shape("SoftButton",256,96,18,true),"Generic_Gray_SoftBevelButton")};
            yield return new Item{mask=true,recipe=Styled(Shape("RoundedBevelButton",256,96,20,true),"Generic_Gray_Advanced_Rounded")};
            yield return new Item{mask=true,recipe=Styled(Shape("PillButton",256,96,46,true),"Generic_Gray_SoftBevelButton")};
            yield return new Item{mask=true,recipe=Styled(Shape("CircleButton",128,128,0,false,false,true),"Generic_Gray_SoftBevelButton")};
            yield return new Item{mask=true,recipe=Styled(Shape("InputField",256,80,12,true),"Generic_Gray_ThinOutline")};
            yield return new Item{mask=true,recipe=Styled(Shape("SoftPanel",256,256,20,true),"Generic_Gray_SoftPanel")};
            yield return new Item{mask=true,recipe=Styled(Shape("FramedPanel",512,320,40,true),"Generic_Gray_FramedPanel")};
            yield return new Item{mask=true,recipe=Styled(Shape("OutlinedCircle",128,128,0,false,false,true),"Generic_Gray_ThinOutline")};
        }
        internal static void Create()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var normal=new List<string>();var masks=new List<string>();var errors=new List<string>();
            bool auto=GeneratedUIAtlas.Auto;int created=0,retained=0;bool cancelled=false;
            try
            {
                var items=new List<Item>(Catalog());
                Directory.CreateDirectory(Root+"/Normal");Directory.CreateDirectory(Root+"/Masks");AssetDatabase.Refresh();
                GeneratedUIAtlas.Auto=false;
                for(int i=0;i<items.Count;i++)
                {
                    var item=items[i];string path=item.Path;
                    if(EditorUtility.DisplayCancelableProgressBar("Create Default UI Atlases",item.recipe.name,(float)i/items.Count)){cancelled=true;break;}
                    try
                    {
                        if(!File.Exists(path))
                        {
                            if(item.mask)BakedMaskExport.Save(item.recipe,path);else SpriteExport.Save(item.recipe,path);
                            created++;
                        }
                        else retained++;
                        var imp=AssetImporter.GetAtPath(path) as TextureImporter;
                        if(imp==null||imp.textureType!=TextureImporterType.Sprite||imp.sRGBTexture==item.mask||
                           (item.mask&&(imp.alphaIsTransparency||imp.textureCompression!=TextureImporterCompression.Uncompressed)))
                            throw new InvalidOperationException("Existing sprite import settings are incompatible; not modified.");
                        (item.mask?masks:normal).Add(path);
                    }
                    catch(Exception e){errors.Add(path+": "+e.Message);Debug.LogException(e);}
                }
                if(normal.Count>0)GeneratedUIAtlas.AddBatch(false,normal);
                if(masks.Count>0)GeneratedUIAtlas.AddBatch(true,masks);
                AssetDatabase.SaveAssets();
                Selection.activeObject=AssetDatabase.LoadAssetAtPath<DefaultAsset>(Root);
                if(Selection.activeObject!=null)EditorGUIUtility.PingObject(Selection.activeObject);
            }
            catch(Exception e){errors.Add(e.Message);Debug.LogException(e);}
            finally{GeneratedUIAtlas.Auto=auto;EditorUtility.ClearProgressBar();}
            string summary=$"Created {created} sprites, retained {retained} existing files. Errors: {errors.Count}."+(cancelled?" Cancelled; completed sprites retained.":"");
            if(errors.Count>0)Debug.LogWarning(summary+"\n"+string.Join("\n",errors));else Debug.Log(summary);
            EditorUtility.DisplayDialog("Default UI Atlases",summary+"\nSee Assets/ModularUIAtlases and Console for details.","OK");
        }
    }
}
