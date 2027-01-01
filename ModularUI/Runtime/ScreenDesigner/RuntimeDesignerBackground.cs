using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    public sealed partial class ModularUIRuntimeDesigner
    {
        ScreenBackgroundSettings backgroundEdit,appBackgroundEdit;
        GameObject designerAppBackground;
        bool appBackgroundExpanded=true;
        bool backgroundExpanded=true;
        Texture2D checkerTexture;
        bool IsBackground(RuntimeScreenElement e)=>e!=null&&Prototype(e.TemplateId)?.Kind==ScreenElementKind.Background;
        void CreatePreviewChecker()
        {
            checkerTexture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            checkerTexture.name="Screen Preview Checker";checkerTexture.wrapMode=TextureWrapMode.Repeat;checkerTexture.filterMode=FilterMode.Point;
            checkerTexture.SetPixels(new[]{new Color(.31f,.31f,.34f),new Color(.40f,.40f,.43f),new Color(.40f,.40f,.43f),new Color(.31f,.31f,.34f)});
            checkerTexture.Apply(false,true);
            var node=new GameObject("Preview Checker (designer only)",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
            node.transform.SetParent(previewFrame,false);node.transform.SetAsFirstSibling();
            RuntimeScreenInstance.SetRect((RectTransform)node.transform,new Rect(0,0,1,1));
            var image=node.GetComponent<RawImage>();image.texture=checkerTexture;image.uvRect=new Rect(0,0,10,10);image.raycastTarget=false;
        }
        void DrawScreenBackground()
        {
            backgroundExpanded=GUILayout.Toggle(backgroundExpanded,"Screen Background");
            if(!backgroundExpanded)return;
            if(backgroundEdit==null)backgroundEdit=(draft.Background??new ScreenBackgroundSettings()).Copy();
            var d=backgroundEdit;
            DrawBackgroundFields(d,Definition.BackgroundSprites,false);
            if(d.Mode==ScreenBackgroundMode.SharedBackground)GUILayout.Label("Inherit a background behind this screen.");
            if(GUILayout.Button("Apply Background"))Queue(()=>
            {
                var next=Clone(draft);next.Background=d.Copy();Commit(next);status="Screen background updated.";
            });
        }
        void DrawAppBackground()
        {
            appBackgroundExpanded=GUILayout.Toggle(appBackgroundExpanded,"App Background");
            if(!appBackgroundExpanded)return;
            if(appBackgroundEdit==null)appBackgroundEdit=(appProject.Settings.Background??new ScreenBackgroundSettings{Mode=ScreenBackgroundMode.Transparent}).Copy();
            var data=appBackgroundEdit;
            DrawBackgroundFields(data,AppDefinition.BackgroundSprites,true);
            if(GUILayout.Button("Apply App Background"))Queue(()=>
            {
                var next=data.Copy();AppDefinition.ValidateBackground(next);
                appProject.Settings.Background=next;RefreshDesignerAppBackground();status="Shared app background updated.";
            });
        }
        void DrawBackgroundFields(ScreenBackgroundSettings d,List<Sprite> sprites,bool app)
        {
            if(app)
            {
                // App mode has no parent/shared or legacy background mode.
                var modes=new[]{ScreenBackgroundMode.Transparent,ScreenBackgroundMode.SolidColor,ScreenBackgroundMode.Gradient,ScreenBackgroundMode.Palette,ScreenBackgroundMode.CustomSprite};
                int n=Mathf.Max(0,Array.IndexOf(modes,d.Mode));
                GUILayout.BeginHorizontal();GUILayout.Label("Mode");
                if(GUILayout.Button("‹",GUILayout.Width(28)))n=(n+modes.Length-1)%modes.Length;
                GUILayout.Label(modes[n]==ScreenBackgroundMode.Transparent?"Off":modes[n].ToString());
                if(GUILayout.Button("›",GUILayout.Width(28)))n=(n+1)%modes.Length;
                GUILayout.EndHorizontal();d.Mode=modes[n];
            }
            else d.Mode=Cycle("Mode",d.Mode);
            if(d.HasVisual)
            {
                if(d.Mode==ScreenBackgroundMode.Palette)DesignerPaletteSelector.Runtime("Palette",ref d.Palette,ref d.CustomPalette);
                else if(d.Mode==ScreenBackgroundMode.CustomSprite){GUILayout.Label("Tint");d.SpriteTint=ColorSliders(d.SpriteTint);}
                else {GUILayout.Label("Color");d.Color=ColorSliders(d.Color);}
                if(d.Mode==ScreenBackgroundMode.Gradient){GUILayout.Label("End color");d.EndColor=ColorSliders(d.EndColor);}
                if(d.Mode==ScreenBackgroundMode.Gradient||d.Mode==ScreenBackgroundMode.Palette)d.Direction=Cycle("Direction",d.Direction);
                if(d.Mode==ScreenBackgroundMode.CustomSprite)
                {
                    if(sprites!=null&&sprites.Count>0)
                    {
                        d.SpriteIndex=Mathf.Clamp(d.SpriteIndex,0,sprites.Count-1);
                        GUILayout.BeginHorizontal();
                        if(GUILayout.Button("‹",GUILayout.Width(28)))d.SpriteIndex=(d.SpriteIndex+sprites.Count-1)%sprites.Count;
                        var sprite=sprites[d.SpriteIndex];
                        GUILayout.Label(sprite?sprite.name:"Missing sprite");
                        if(GUILayout.Button("›",GUILayout.Width(28)))d.SpriteIndex=(d.SpriteIndex+1)%sprites.Count;
                        GUILayout.EndHorizontal();
                    }
                    else GUILayout.Label("Add sprites to the definition's Background Sprites list in Unity.");
                    d.SpriteFit=Cycle("Scale",d.SpriteFit);
                }
                d.Opacity=Slider("Opacity",d.Opacity,0,1);
            }
        }
        void RefreshDesignerAppBackground()
        {
            ClearDesignerAppBackground();
            if(!AppMode||appProject==null||!previewFrame||preview)return;
            designerAppBackground=AppDefinition.CreateBackground(previewFrame,appProject.Settings.Background);
            // Checkerboard is sibling 0; persistent background belongs above it and below all content.
            if(designerAppBackground)designerAppBackground.transform.SetSiblingIndex(1);
        }
        void ClearDesignerAppBackground()
        {
            if(designerAppBackground){designerAppBackground.SetActive(false);designerAppBackground.transform.SetAsLastSibling();Destroy(designerAppBackground);}
            designerAppBackground=null;
        }
    }
}
