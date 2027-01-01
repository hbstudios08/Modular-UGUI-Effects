using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace ModularUIEffects
{
    // Editor-only: render actual TMP geometry with ModularUI's baked SDF material.
    // No camera render, scene assets, texture readback or runtime preview work.
    internal sealed class ScreenDesignerTextPresetPreview : IDisposable
    {
        const int CacheLimit=24;
        readonly Dictionary<(TMP_FontAsset,string,UIBakedText.TextPalette,int,int,int,bool,bool),RenderTexture> cache=
            new Dictionary<(TMP_FontAsset,string,UIBakedText.TextPalette,int,int,int,bool,bool),RenderTexture>();
        Scene scene;
        TextMeshProUGUI text;
        UIBakedText baked;
        Material unpremultiply;
        internal ScreenDesignerTextPresetPreview(){EditorApplication.projectChanged+=Clear;}
        void Clear()
        {
            foreach(var value in cache.Values)if(value){value.Release();Object.DestroyImmediate(value);}
            cache.Clear();
        }
        public void Dispose()
        {
            EditorApplication.projectChanged-=Clear;Clear();
            if(unpremultiply)Object.DestroyImmediate(unpremultiply);
            if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);
            text=null;baked=null;scene=default;
        }
        internal bool TryDraw(Rect rect,ScreenElement item,int pointSize,bool bold,float alpha)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||!ScreenElementDetails.HasTextPreset(item)||rect.width<1||rect.height<1||
                (!string.IsNullOrEmpty(item.EditId)&&!item.EditUsesBakedText))return false;
            var font=item.TextFont?item.TextFont:TMP_Settings.defaultFontAsset;
            if(!font||!font.material||!font.material.HasProperty("_GradientScale"))return false;
            float scale=Mathf.Min(EditorGUIUtility.pixelsPerPoint,Mathf.Min(1024f/rect.width,512f/rect.height));
            int w=Mathf.Max(1,Mathf.CeilToInt(rect.width*scale)),h=Mathf.Max(1,Mathf.CeilToInt(rect.height*scale));
            int size=Mathf.Max(1,Mathf.RoundToInt(pointSize*scale));
            var key=(font,item.Text,item.TextPreset,w,h,size,item.TextAutoSize,bold);
            if(!cache.TryGetValue(key,out var texture))
            {
                if(cache.Count>=CacheLimit)
                {
                    // Evict a single entry, retaining the other cached labels.
                    var iter=cache.GetEnumerator();iter.MoveNext();var victim=iter.Current;iter.Dispose();
                    if(victim.Value){victim.Value.Release();Object.DestroyImmediate(victim.Value);}
                    cache.Remove(victim.Key);
                }
                try{texture=Render(font,item.Text,item.TextPreset,w,h,size,item.TextAutoSize,bold);}
                catch(Exception ex){Debug.LogWarning("ModularUI text preview: "+ex.Message);texture=null;}
                cache[key]=texture;
            }
            if(!texture)return false;
            var old=GUI.color;
            try{GUI.color=new Color(old.r,old.g,old.b,old.a*Mathf.Clamp01(alpha));GUI.DrawTexture(rect,texture,ScaleMode.StretchToFill,true);}
            finally{GUI.color=old;}
            return true;
        }
        bool EnsurePreview(TMP_FontAsset font)
        {
            if(!unpremultiply)
            {
                var shader=Shader.Find("Hidden/ModularUI/TextPreviewStraightAlpha");
                if(!shader||!shader.isSupported)return false;
                unpremultiply=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            }
            if(text)return true;
            scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var root=EditorUtility.CreateGameObjectWithHideFlags("ModularUI Text Preview",HideFlags.HideAndDontSave,typeof(RectTransform),typeof(Canvas));
                SceneManager.MoveGameObjectToScene(root,scene);
                root.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                var child=EditorUtility.CreateGameObjectWithHideFlags("Preview TMP",HideFlags.HideAndDontSave,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
                SceneManager.MoveGameObjectToScene(child,scene);child.transform.SetParent(root.transform,false);
                text=child.GetComponent<TextMeshProUGUI>();text.font=font;text.fontSharedMaterial=font.material;
                text.raycastTarget=false;text.alignment=TextAlignmentOptions.Center;text.richText=false;
                text.margin=Vector4.zero;text.overflowMode=TextOverflowModes.Truncate;
                baked=child.AddComponent<UIBakedText>();
                return true;
            }
            catch
            {
                if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);
                text=null;baked=null;scene=default;throw;
            }
        }
        RenderTexture Render(TMP_FontAsset font,string value,UIBakedText.TextPalette preset,int w,int h,int size,bool autoSize,bool bold)
        {
            if(!SystemInfo.supportsRenderTextures||!EnsurePreview(font))return null;
            if(text.font!=font)baked.SetFontAsset(font);
            var rt=text.rectTransform;((RectTransform)rt.parent).sizeDelta=new Vector2(w,h);rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);rt.sizeDelta=new Vector2(w,h);rt.anchoredPosition=Vector2.zero;
            text.text=value;text.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;
            text.enableAutoSizing=autoSize;text.fontSize=size;text.fontSizeMin=Mathf.Min(5,size);text.fontSizeMax=size;
            baked.ApplyPreset(preset);
            text.ForceMeshUpdate(true,true);
            var info=text.textInfo;
            if(info==null||info.characterCount==0||!text.fontSharedMaterial||text.fontSharedMaterial.shader.name!="ModularUI/BakedTextSDF")return null;
            var previous=RenderTexture.active;bool previousSrgb=GL.sRGBWrite,pushed=false;
            RenderTexture raw=null,output=null;
            try
            {
                raw=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default);
                output=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default){name="ModularUI Text Preview",hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                if(!output.Create())return null;
                RenderTexture.active=raw;GL.sRGBWrite=raw.sRGB;GL.Clear(true,true,Color.clear);
                GL.PushMatrix();pushed=true;GL.LoadPixelMatrix(0,w,0,h);
                var matrix=Matrix4x4.Translate(new Vector3(w*.5f,h*.5f,0));
                bool drawn=false;
                for(int i=0;i<info.materialCount&&i<info.meshInfo.Length;i++)
                {
                    var meshInfo=info.meshInfo[i];
                    var mesh=meshInfo.mesh;var material=i==0?text.fontSharedMaterial:meshInfo.material;
                    if(!mesh||meshInfo.vertexCount==0||!material||!material.shader.isSupported||!material.SetPass(0))continue;
                    Graphics.DrawMeshNow(mesh,matrix);drawn=true;
                }
                GL.PopMatrix();pushed=false;
                if(!drawn)return null;
                // The baked UI shader outputs premultiplied alpha. Convert to
                // straight alpha for the standard IMGUI texture compositor.
                GL.sRGBWrite=output.sRGB;Graphics.Blit(raw,output,unpremultiply);
                var result=output;output=null;return result;
            }
            finally
            {
                if(pushed)GL.PopMatrix();
                RenderTexture.active=previous;GL.sRGBWrite=previousSrgb;
                if(raw)RenderTexture.ReleaseTemporary(raw);
                if(output){output.Release();Object.DestroyImmediate(output);}
            }
        }
    }
}
