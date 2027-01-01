using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ModularUIEffects;
using Object = UnityEngine.Object;

namespace ModularUISprites
{
    internal static class RuntimeSpritePreview
    {
        internal static bool IsSupported => UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline==null;
        public static Sprite Source(SpriteRecipe r)
        {
            if(string.IsNullOrEmpty(r.sourceSpriteGuid))return null;
            return AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(r.sourceSpriteGuid)).OfType<Sprite>().FirstOrDefault(s=>AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s,out string _,out long id)&&id==r.sourceSpriteId);
        }
        public static void Capture(SpriteRecipe r,Image image)
        {
            var sprite=image.overrideSprite!=null?image.overrideSprite:image.sprite;
            if(sprite==null||!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite,out string guid,out long id))throw new InvalidOperationException("Select an Image with a saved source sprite asset.");
            r.sourceSpriteGuid=guid;r.sourceSpriteId=id;r.effectLayoutSize=image.rectTransform.rect.size;
            r.nineSlice=image.type==Image.Type.Sliced && sprite.border.sqrMagnitude>0;
            r.autoSlice=r.nineSlice;
            r.previewReferencePPU=image.canvas!=null?image.canvas.referencePixelsPerUnit:100;
            var camera=image.canvas==null||image.canvas.rootCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:image.canvas.rootCanvas.worldCamera;
            var tr=image.rectTransform;var center=tr.rect.center;
            Vector2 a=RectTransformUtility.WorldToScreenPoint(camera,tr.TransformPoint(center));
            r.previewScreenScale=new Vector2(Mathf.Max(.001f,Vector2.Distance(a,RectTransformUtility.WorldToScreenPoint(camera,tr.TransformPoint(center+Vector2.right)))),Mathf.Max(.001f,Vector2.Distance(a,RectTransformUtility.WorldToScreenPoint(camera,tr.TransformPoint(center+Vector2.up)))));
            r.sourceImageType=(int)image.type;r.sourceTint=image.color;r.sourcePreserveAspect=image.preserveAspect;r.sourceUseSpriteMesh=image.useSpriteMesh;
            r.sourceFillCenter=image.fillCenter;r.sourcePixelsMultiplier=image.pixelsPerUnitMultiplier;r.sourceFillAmount=image.fillAmount;r.sourceFillMethod=(int)image.fillMethod;r.sourceFillOrigin=image.fillOrigin;r.sourceFillClockwise=image.fillClockwise;
            var fx=image.GetComponent<UISpriteEffects>();
            if(fx!=null){r.effectJson=fx.ExportJson();r.previewScalingMode=(int)fx.effectScalingMode;r.previewEdgeMode=(int)fx.edgeRenderingMode;r.previewCachedEdge=fx.useCachedEdgeField;r.previewExpand=fx.expandSimpleMesh;r.previewVertexGradient=fx.useVertexGradient;r.effectTime=fx.AnimationTime;
                r.glassBackdropGuid=fx.glassBackdrop==null?"":AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(fx.glassBackdrop));}
            else r.effectJson="";
            r.neutralEffectBase=true;r.useLegacyBake=false;
        }
        static GameObject Create(Scene scene,string name,params Type[] types)
        {
            var go=new GameObject(name,types);SceneManager.MoveGameObjectToScene(go,scene);go.hideFlags=HideFlags.HideAndDontSave;return go;
        }
        public static Texture2D Render(Texture2D source,SpriteRecipe r,int width,int height,bool baked=false)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode before using runtime sprite capture or export.");
            if(!IsSupported)throw new InvalidOperationException("Camera-based Image comparison and captured sprite previews require Built-in Render Pipeline. Generated shapes use automatic compatibility baking in SRP.");
            var scene=EditorSceneManager.NewPreviewScene();RenderTexture rt=null;Texture2D output=null;Sprite generated=null;var prev=RenderTexture.active;bool srgb=GL.sRGBWrite;
            try
            {
                var sprite=baked?null:Source(r);
                if(!baked&&sprite==null&&!string.IsNullOrEmpty(r.sourceSpriteGuid))throw new InvalidOperationException("Captured source sprite asset is missing.");
                if(sprite==null){generated=Sprite.Create(source,new Rect(0,0,source.width,source.height),new Vector2(.5f,.5f),Mathf.Max(1,r.pixelsPerUnit),0,SpriteMeshType.FullRect,baked&&r.nineSlice?SpriteExport.SliceBorders(r):Vector4.zero);sprite=generated;}
                var cg=Create(scene,"Preview Camera",typeof(Camera));var cam=cg.GetComponent<Camera>();cam.enabled=false;cam.scene=scene;cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;cam.nearClipPlane=.01f;cam.farClipPlane=2000;cam.transform.position=new Vector3(0,0,-100);cam.allowHDR=false;cam.allowMSAA=false;
                var root=Create(scene,"Preview Canvas",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=cam;canvas.referencePixelsPerUnit=Mathf.Max(1,r.previewReferencePPU);canvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;
                float w=r.effectLayoutSize.x>0?r.effectLayoutSize.x:Mathf.Clamp(r.width,8,2048),h=r.effectLayoutSize.y>0?r.effectLayoutSize.y:Mathf.Clamp(r.height,8,2048);
                var rootRect=(RectTransform)root.transform;rootRect.sizeDelta=new Vector2(w,h);
                var obj=Create(scene,"Preview Image",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));obj.SetActive(false);obj.transform.SetParent(root.transform,false);
                var image=obj.GetComponent<Image>();image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,.5f);image.rectTransform.sizeDelta=new Vector2(w,h);image.sprite=sprite;image.raycastTarget=false;
                if(generated==null){image.type=(Image.Type)r.sourceImageType;image.color=r.sourceTint;image.preserveAspect=r.sourcePreserveAspect;image.useSpriteMesh=r.sourceUseSpriteMesh;image.fillCenter=r.sourceFillCenter;image.pixelsPerUnitMultiplier=Mathf.Max(.01f,r.sourcePixelsMultiplier);image.fillMethod=(Image.FillMethod)r.sourceFillMethod;image.fillOrigin=r.sourceFillOrigin;image.fillClockwise=r.sourceFillClockwise;image.fillAmount=r.sourceFillAmount;}
                if(baked){image.type=r.nineSlice?Image.Type.Sliced:Image.Type.Simple;image.color=r.sourceTint;}
                var fx=obj.AddComponent<UISpriteEffects>();fx.modules=GeneratorRuntimeEffects.Read(r).Where(GeneratorRuntimeEffects.IsShaderEffect).ToList();fx.previewInEditor=true;fx.animateInEditor=false;fx.useGpuShine=false;fx.useSharedEffectMaterials=false;fx.useVertexGradient=r.previewVertexGradient;fx.useCachedEdgeField=r.previewCachedEdge;fx.edgeRenderingMode=(EdgeRenderingMode)r.previewEdgeMode;fx.effectScalingMode=(EffectScalingMode)r.previewScalingMode;fx.expandSimpleMesh=r.previewExpand;fx.glassBackdrop=GeneratorRuntimeEffects.Backdrop(r);
                fx.EditorSnapshotHighQuality=r.previewHighQuality;
                if(fx.modules.Any(m=>m.enabled && m is ExtrusionEffect)) { fx.edgeRenderingMode=EdgeRenderingMode.LegacyQuality;fx.useCachedEdgeField=false; }
                fx.EditorSnapshotScreenScale=r.previewScreenScale;if(baked)fx.enabled=false;obj.SetActive(true);if(!baked)fx.PrepareEditorSnapshot(r.effectTime);
                float pad=!baked&&r.autoEffectPadding&&r.previewExpand?fx.RequiredPadding()+1:0;
                if(fx.effectScalingMode==EffectScalingMode.ScreenPixels)pad/=Mathf.Max(.001f,Mathf.Min(r.previewScreenScale.x,r.previewScreenScale.y));
                if(fx.effectScalingMode==EffectScalingMode.Relative)pad*=Mathf.Min(w,h)*.01f;
                if(fx.effectScalingMode==EffectScalingMode.TexturePixels)pad*=Mathf.Max(w/sprite.rect.width,h/sprite.rect.height);
                cam.aspect=width/(float)height;cam.orthographicSize=Mathf.Max(h+2*pad,(w+2*pad)/cam.aspect)*.5f;
                int ss=Mathf.Clamp(r.supersampling,1,4);ss=Mathf.Min(ss,Mathf.Max(1,Mathf.Min(4096,SystemInfo.maxTextureSize)/Mathf.Max(width,height)));
                var format=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)?RenderTextureFormat.ARGBHalf:RenderTextureFormat.ARGB32;
                rt=RenderTexture.GetTemporary(width*ss,height*ss,24,format,RenderTextureReadWrite.Linear);cam.targetTexture=rt;
                Canvas.ForceUpdateCanvases();if(!baked)fx.PrepareEditorSnapshot(r.effectTime);Canvas.ForceUpdateCanvases();
                GL.sRGBWrite=false;cam.Render();RenderTexture.active=rt;
                output=new Texture2D(width*ss,height*ss,SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf)?TextureFormat.RGBAHalf:TextureFormat.RGBA32,false,true){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};output.ReadPixels(new Rect(0,0,width*ss,height*ss),0,0);output.Apply();
                var raw=output.GetPixels();var pixels=new Color[width*height];
                for(int y=0;y<height;y++)for(int x=0;x<width;x++){Color sum=Color.clear;for(int j=0;j<ss;j++)for(int i=0;i<ss;i++)sum+=raw[(y*ss+j)*width*ss+x*ss+i];pixels[y*width+x]=sum/(ss*ss);}bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;
                for(int i=0;i<pixels.Length;i++){var c=pixels[i];if(c.a>0.0001f){c.r=Mathf.Clamp01(c.r/c.a);c.g=Mathf.Clamp01(c.g/c.a);c.b=Mathf.Clamp01(c.b/c.a);if(linear){c.r=Mathf.LinearToGammaSpace(c.r);c.g=Mathf.LinearToGammaSpace(c.g);c.b=Mathf.LinearToGammaSpace(c.b);}}else c=Color.clear;pixels[i]=c;}
                Object.DestroyImmediate(output);output=new Texture2D(width,height,TextureFormat.RGBA32,false,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};output.SetPixels(pixels);output.Apply();return output;
            }
            catch{if(output!=null)Object.DestroyImmediate(output);throw;}
            finally{RenderTexture.active=prev;GL.sRGBWrite=srgb;EditorSceneManager.ClosePreviewScene(scene);if(rt!=null)RenderTexture.ReleaseTemporary(rt);if(generated!=null)Object.DestroyImmediate(generated);}
        }
    }
}
