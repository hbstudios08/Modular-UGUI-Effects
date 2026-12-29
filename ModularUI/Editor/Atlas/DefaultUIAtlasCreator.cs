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
        internal const string RootForEditor=Root;
        internal const int CircularSize=256;
        const int CircularSamples=4;
        internal static readonly int[] CircleOutlineThicknesses={2,4,8,12};
        internal static string CircleOutlinePath(int thickness)=>Root+"/Masks/CircleOutline_"+thickness+"px_TintMask.png";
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
            if(circle){r.width=CircularSize;r.height=CircularSize;r.padding=4;r.borderWidth*=2;r.pixelsPerUnit=400;r.supersampling=CircularSamples;}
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
            yield return new Item{mask=true,recipe=Shape("CircleButton",128,128,0,false,false,true)};
            yield return new Item{mask=true,recipe=Styled(Shape("InputField",256,80,12,true),"Generic_Gray_ThinOutline")};
            yield return new Item{mask=true,recipe=Styled(Shape("SoftPanel",256,256,20,true),"Generic_Gray_SoftPanel")};
            yield return new Item{mask=true,recipe=Styled(Shape("FramedPanel",512,320,40,true),"Generic_Gray_FramedPanel")};
            yield return new Item{mask=true,recipe=Shape("OutlinedCircle",128,128,0,false,false,true)};
        }
        static bool IsRingMask(string name) => name=="CircleRing" || name=="ArcRing";
        static bool IsStyledCircle(string name) => name=="CircleButton" || name=="OutlinedCircle";
        static bool IsCircularMask(string name) => IsRingMask(name) || IsStyledCircle(name);

        // Default radial masks use continuous circle geometry instead of baking a
        // thresholded, layout-resolution edge field. RGB stays independent of coverage.
        static Vector3 RadialWeights(string name,Vector2 p,float radius)
        {
            if(IsRingMask(name))
            {
                float edge=Mathf.Max(0,Mathf.Min(radius-.31f,.47f-radius));
                float border=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.008f,.018f,edge));
                float bevel=(1-border)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.018f,.042f,edge)))*Mathf.Clamp01(.5f+p.y/Mathf.Max(.001f,radius)*.5f);
                return new Vector3(1-border-bevel,border,bevel);
            }
            // Preserve the default thin outline and soft inner bevel roles.
            // Lighting is analytic for this starter mask, not a generic effect bake.
            const float outline=1.5f/64f, bevelWidth=4f/64f;
            float depth=Mathf.Max(0,.47f-radius);
            float rim=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(outline-.002f,outline+.002f,depth));
            if(name=="OutlinedCircle")return new Vector3(1-rim,rim,0);
            float t=Mathf.Clamp01((depth-outline)/bevelWidth);
            float relief=1-Mathf.SmoothStep(0,1,t);
            float facing=Vector2.Dot(p/Mathf.Max(.001f,radius),new Vector2(-.7071068f,.7071068f));
            float highlight=(1-rim)*relief*Mathf.Max(0,facing)*.45f;
            float shadow=1-relief*Mathf.Max(0,-facing)*.35f;
            return new Vector3(Mathf.Max(0,1-rim-highlight)*shadow,rim,highlight);
        }
        static Color32[] RadialPixels(string name,int size)
        {
            var pixels=new Color32[size*size];bool ring=IsRingMask(name);
            const int samples=CircularSamples;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                int covered=0;Vector3 rgb=Vector3.zero;
                for(int j=0;j<samples;j++)for(int i=0;i<samples;i++)
                {
                    var p=new Vector2((x+(i+.5f)/samples)/size-.5f,(y+(j+.5f)/samples)/size-.5f);
                    float radius=p.magnitude;
                    if(radius>.47f || (ring&&radius<.31f))continue;
                    covered++;rgb+=RadialWeights(name,p,radius);
                }
                if(covered>0)rgb/=covered;
                else
                {
                    // Extend edge RGB into transparent pixels to prevent dark seams
                    // when the linear mask is bilinearly sampled or atlas padded.
                    var p=new Vector2((x+.5f)/size-.5f,(y+.5f)/size-.5f);
                    float radius=p.magnitude;
                    float edgeRadius=Mathf.Clamp(radius,ring ? .31f : 0f,.47f);
                    rgb=RadialWeights(name,p*(edgeRadius/Mathf.Max(.001f,radius)),edgeRadius);
                }
                pixels[y*size+x]=new Color(Mathf.Clamp01(rgb.x),Mathf.Clamp01(rgb.y),Mathf.Clamp01(rgb.z),covered/(float)(samples*samples));
            }
            return pixels;
        }
        static string FlatMask(string name,bool upgrade=false)
        {
            string path=Root+"/Masks/"+name+"_TintMask.png";
            bool circular=IsCircularMask(name);
            if(!File.Exists(path)||(upgrade&&circular))
            {
                int size=circular?CircularSize:64;const int samples=4;
                var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,true);
                try
                {
                    Color32[] pixels;
                    if(circular)pixels=RadialPixels(name,size);
                    else
                    {
                        pixels=new Color32[size*size];
                        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                        {
                            int covered=0;
                            for(int j=0;j<samples;j++)for(int i=0;i<samples;i++)
                            {
                                var q=new Vector2((x+(i+.5f)/samples)/size,(y+(j+.5f)/samples)/size);
                                bool inside=name=="Rectangle" || (name=="DropdownArrow" ? q.y>=.25f && q.y<=.72f && Mathf.Abs(q.x-.5f)<=(q.y-.25f)*.85f :
                                    SegmentDistance(q,new Vector2(.16f,.50f),new Vector2(.39f,.25f))<.075f || SegmentDistance(q,new Vector2(.39f,.25f),new Vector2(.84f,.76f))<.075f);
                                if(inside)covered++;
                            }
                            pixels[y*size+x]=new Color32(255,0,0,(byte)Mathf.RoundToInt(255f*covered/(samples*samples)));
                        }
                    }
                    texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());
                }
                finally{UnityEngine.Object.DestroyImmediate(texture);}
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var imp=AssetImporter.GetAtPath(path) as TextureImporter;
                if(!imp)throw new InvalidOperationException("Cannot import "+path);
                imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.sRGBTexture=false;imp.alphaIsTransparency=false;imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Bilinear;imp.spritePixelsPerUnit=IsStyledCircle(name)?400:100;imp.maxTextureSize=circular?CircularSize:2048;imp.npotScale=TextureImporterNPOTScale.None;
                if(circular){imp.alphaSource=TextureImporterAlphaSource.FromInput;imp.isReadable=false;}
                var settings=new TextureImporterSettings();imp.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;imp.SetTextureSettings(settings);imp.spriteBorder=Vector4.zero;imp.SaveAndReimport();
            }
            var existing=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!existing||existing.textureType!=TextureImporterType.Sprite||existing.sRGBTexture||existing.alphaIsTransparency||existing.textureCompression!=TextureImporterCompression.Uncompressed)throw new InvalidOperationException("Incompatible existing mask: "+path);
            return path;
        }
        static Vector3 CircleOutlineWeights(Vector2 p,float radius,int thicknessPixels,int size)
        {
            const float outer=.47f;
            float depth=Mathf.Max(0,outer-radius);
            float outline=thicknessPixels/(float)size;
            float antialias=.5f/size;
            float rim=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(outline-antialias,outline+antialias,depth));
            float bevelWidth=4f/64f;
            float t=Mathf.Clamp01((depth-outline)/bevelWidth);
            float relief=1-Mathf.SmoothStep(0,1,t);
            float facing=Vector2.Dot(p/Mathf.Max(.001f,radius),new Vector2(-.7071068f,.7071068f));
            float highlight=(1-rim)*relief*Mathf.Max(0,facing)*.45f;
            float shadow=1-relief*Mathf.Max(0,-facing)*.35f;
            return new Vector3(Mathf.Max(0,1-rim-highlight)*shadow,rim,highlight);
        }
        static Color32[] CircleOutlinePixels(int size,int thicknessPixels)
        {
            var pixels=new Color32[size*size];
            const float outer=.47f;
            const int samples=CircularSamples;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                int covered=0;Vector3 rgb=Vector3.zero;
                for(int j=0;j<samples;j++)for(int i=0;i<samples;i++)
                {
                    var p=new Vector2((x+(i+.5f)/samples)/size-.5f,(y+(j+.5f)/samples)/size-.5f);
                    float radius=p.magnitude;
                    if(radius>outer)continue;
                    covered++;rgb+=CircleOutlineWeights(p,radius,thicknessPixels,size);
                }
                if(covered>0)rgb/=covered;
                else
                {
                    // Extend the nearest edge's RGB roles through transparent pixels
                    // so bilinear sampling does not create dark fringes.
                    var p=new Vector2((x+.5f)/size-.5f,(y+.5f)/size-.5f);
                    float radius=Mathf.Clamp(p.magnitude,0,outer);
                    rgb=CircleOutlineWeights(p*(radius/Mathf.Max(.001f,p.magnitude)),radius,thicknessPixels,size);
                }
                pixels[y*size+x]=new Color(Mathf.Clamp01(rgb.x),Mathf.Clamp01(rgb.y),Mathf.Clamp01(rgb.z),covered/(float)(samples*samples));
            }
            return pixels;
        }
        static string EnsureCircleOutlineMask(int thicknessPixels,out bool created)
        {
            string path=CircleOutlinePath(thicknessPixels);
            created=!File.Exists(path);
            if(created)
            {
                Directory.CreateDirectory(Root+"/Masks");
                var texture=new Texture2D(CircularSize,CircularSize,TextureFormat.RGBA32,false,true);
                try
                {
                    texture.SetPixels32(CircleOutlinePixels(CircularSize,thicknessPixels));
                    texture.Apply();
                    File.WriteAllBytes(path,texture.EncodeToPNG());
                }
                finally{UnityEngine.Object.DestroyImmediate(texture);}
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(!importer)throw new InvalidOperationException("Cannot import circle outline mask: "+path);
                importer.textureType=TextureImporterType.Sprite;
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.sRGBTexture=false;
                importer.alphaIsTransparency=false;
                importer.alphaSource=TextureImporterAlphaSource.FromInput;
                importer.mipmapEnabled=false;
                importer.isReadable=false;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.wrapMode=TextureWrapMode.Clamp;
                importer.filterMode=FilterMode.Bilinear;
                importer.npotScale=TextureImporterNPOTScale.None;
                importer.maxTextureSize=CircularSize;
                importer.spritePixelsPerUnit=400;
                var settings=new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType=SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.spriteBorder=Vector4.zero;
                importer.SaveAndReimport();
            }
            var existing=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!existing||existing.textureType!=TextureImporterType.Sprite||existing.sRGBTexture||existing.alphaIsTransparency||
               existing.textureCompression!=TextureImporterCompression.Uncompressed)
                throw new InvalidOperationException("Incompatible existing circle outline mask; retained without changes: "+path);
            return path;
        }
        static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b)
        {
            var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude));
        }
        internal static void CreateCircleOutlineVariants()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var paths=new List<string>();var errors=new List<string>();int created=0;
            try
            {
                bool existed=File.Exists(Root+"/Masks/CircleButton_TintMask.png");
                paths.Add(FlatMask("CircleButton"));
                if(!existed)created++;
            }
            catch(Exception e){errors.Add("CircleButton 6 px: "+e.Message);Debug.LogException(e);}
            foreach(int thickness in CircleOutlineThicknesses)
            {
                try
                {
                    var path=EnsureCircleOutlineMask(thickness,out bool generated);
                    paths.Add(path);
                    if(generated)created++;
                }
                catch(Exception e){errors.Add(thickness+" px: "+e.Message);Debug.LogException(e);}
            }
            try
            {
                if(paths.Count>0)GeneratedUIAtlas.AddBatch(true,paths);
                AssetDatabase.SaveAssets();
            }
            catch(Exception e){errors.Add("Baked mask atlas: "+e.Message);Debug.LogException(e);}
            string summary="Created "+created+" new circle outline sprites; "+(paths.Count-created)+" already existed. Errors: "+errors.Count+".";
            if(errors.Count>0)Debug.LogWarning(summary+"\n"+string.Join("\n",errors));
            EditorUtility.DisplayDialog("Circle Outline Sprites",summary+(errors.Count>0?"\nSee Console for details.":""),"OK");
        }
        internal static void Create() => CreateInternal(false);
        internal static void CreateForMigration(string backupPath,bool optimizeCircles) => CreateInternal(optimizeCircles,backupPath);
        static void CreateInternal(bool upgrade,string migrationBackup=null)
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
                        if(!File.Exists(path)||(upgrade&&item.recipe.shape=="Ellipse"))
                        {
                            if(item.mask&&IsStyledCircle(item.recipe.name))FlatMask(item.recipe.name,upgrade);
                            else if(item.mask)BakedMaskExport.Save(item.recipe,path);
                            else
                            {
                                SpriteExport.Save(item.recipe,path);
                                if(item.recipe.shape=="Ellipse"&&AssetImporter.GetAtPath(path) is TextureImporter circularImporter)
                                {
                                    circularImporter.maxTextureSize=CircularSize;circularImporter.isReadable=false;circularImporter.SaveAndReimport();
                                }
                            }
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
                if(!cancelled)foreach(var name in new[]{"Rectangle","DropdownArrow","Checkmark","CircleRing","ArcRing"})
                {
                    try{var path=Root+"/Masks/"+name+"_TintMask.png";bool existed=File.Exists(path);masks.Add(FlatMask(name,upgrade));if(existed&&!(upgrade&&IsCircularMask(name)))retained++;else created++;}
                    catch(Exception e){errors.Add(name+": "+e.Message);Debug.LogException(e);}
                }
                if(!cancelled)foreach(var name in CanonicalShapeMasks.Names)
                {
                    try{var path=CanonicalShapeMasks.Ensure(name,out bool generated);masks.Add(path);if(generated)created++;else retained++;}
                    catch(Exception e){errors.Add(name+": "+e.Message);Debug.LogException(e);}
                }
                if(!cancelled)foreach(int thickness in CircleOutlineThicknesses)
                {
                    try{var path=EnsureCircleOutlineMask(thickness,out bool generated);masks.Add(path);if(generated)created++;else retained++;}
                    catch(Exception e){errors.Add("Circle outline "+thickness+"px: "+e.Message);Debug.LogException(e);}
                }
                if(normal.Count>0)GeneratedUIAtlas.AddBatch(false,normal);
                if(masks.Count>0)GeneratedUIAtlas.AddBatch(true,masks);
                if(migrationBackup==null)AssetDatabase.SaveAssets();
                Selection.activeObject=AssetDatabase.LoadAssetAtPath<DefaultAsset>(Root);
                if(Selection.activeObject!=null)EditorGUIUtility.PingObject(Selection.activeObject);
            }
            catch(Exception e){errors.Add(e.Message);Debug.LogException(e);}
            finally{GeneratedUIAtlas.Auto=auto;EditorUtility.ClearProgressBar();}
            string circularSummary="";
            if(upgrade && !cancelled)
            {
                var circularPaths=new List<string>();
                foreach(var item in Catalog())if(item.recipe.shape=="Ellipse")circularPaths.Add(item.Path);
                foreach(var name in new[]{"CircleRing","ArcRing"})circularPaths.Add(Root+"/Masks/"+name+"_TintMask.png");
                foreach(int thickness in CircleOutlineThicknesses)circularPaths.Add(CircleOutlinePath(thickness));
                int verified=0;
                foreach(var path in circularPaths)
                {
                    var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                    if(importer==null){errors.Add("Cannot verify circular texture: "+path);continue;}
                    importer.GetSourceTextureWidthAndHeight(out int width,out int height);
                    var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if(width!=CircularSize || height!=CircularSize || !sprite || Mathf.RoundToInt(sprite.rect.width)!=CircularSize || Mathf.RoundToInt(sprite.rect.height)!=CircularSize)
                        errors.Add($"Circular texture size mismatch: {path} (source {width} × {height}).");
                    else verified++;
                }
                circularSummary=$"\nVerified {verified}/{circularPaths.Count} circular sprites at {CircularSize} × {CircularSize} px. Packed atlas pages may be larger.";
            }
            string summary=$"Created {created} sprites, retained {retained} existing files. Errors: {errors.Count}."+(cancelled?" Cancelled; completed sprites retained.":"")+circularSummary;
            if(errors.Count>0)Debug.LogWarning(summary+"\n"+string.Join("\n",errors));else Debug.Log(summary);
            EditorUtility.DisplayDialog(migrationBackup==null?"Default UI Atlases":"Safe Migration",
                summary+"\nSee Assets/ModularUIAtlases and Console for details."+
                (migrationBackup==null?"":"\n\nBackup of original atlas assets: "+migrationBackup),"OK");
        }
    }
}
