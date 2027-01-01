using System;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    internal static class ScreenBackgroundEditor
    {
        static bool expanded=true,appExpanded=true;
        public static void Draw(ScreenLayout layout,Action<string> undo,Action repaint)
        {
            expanded=EditorGUILayout.Foldout(expanded,"Screen Background",true);
            if(!expanded)return;
            var data=(layout.Background??new ScreenBackgroundSettings()).Copy();var sprite=layout.BackgroundSprite;
            EditorGUI.BeginChangeCheck();
            DrawFields(data,ref sprite,false);
            if(data.Mode==ScreenBackgroundMode.SharedBackground)
                EditorGUILayout.HelpBox("Uses the app background configured in Shared, or a host Canvas background for standalone screens. No local image is generated.",MessageType.None);
            if(EditorGUI.EndChangeCheck()){undo?.Invoke("Edit Screen Background");layout.Background=data;layout.BackgroundSprite=sprite;repaint?.Invoke();}
        }
        public static void DrawApp(AppBuilderDraft draft,Action<string> undo,Action repaint)
        {
            appExpanded=EditorGUILayout.Foldout(appExpanded,"App Background",true);
            if(!appExpanded)return;
            var data=(draft.Settings.Background??new ScreenBackgroundSettings{Mode=ScreenBackgroundMode.Transparent}).Copy();
            var sprite=draft.BackgroundSprite;
            EditorGUI.BeginChangeCheck();
            DrawFields(data,ref sprite,true);
            if(EditorGUI.EndChangeCheck()){undo?.Invoke("Edit App Background");draft.Settings.Background=data;draft.BackgroundSprite=sprite;repaint?.Invoke();}
            EditorGUILayout.LabelField("Visible behind transparent screens and the shared navigation bar.",EditorStyles.wordWrappedMiniLabel);
        }
        static void DrawFields(ScreenBackgroundSettings data,ref Sprite sprite,bool app)
        {
            if(app)
            {
                var modes=new[]{ScreenBackgroundMode.Transparent,ScreenBackgroundMode.SolidColor,ScreenBackgroundMode.Gradient,ScreenBackgroundMode.Palette,ScreenBackgroundMode.CustomSprite};
                int index=Mathf.Max(0,Array.IndexOf(modes,data.Mode));
                data.Mode=modes[DesignerDropdown.Popup("Mode",index,new[]{"Off","Solid Color","Gradient","Palette","Custom Sprite"})];
            }
            else data.Mode=(ScreenBackgroundMode)ModularUIEffects.DesignerDropdown.EnumPopup("Mode",data.Mode);
            if(data.HasVisual)
            {
                if(data.Mode==ScreenBackgroundMode.Palette)
                    EditorPaletteSelector.Draw("Palette",ref data.Palette,ref data.CustomPalette);
                else if(data.Mode==ScreenBackgroundMode.CustomSprite)data.SpriteTint=EditorGUILayout.ColorField("Tint",data.SpriteTint);
                else data.Color=EditorGUILayout.ColorField("Color",data.Color);
                if(data.Mode==ScreenBackgroundMode.Gradient)data.EndColor=EditorGUILayout.ColorField("End Color",data.EndColor);
                if(data.Mode==ScreenBackgroundMode.Gradient||data.Mode==ScreenBackgroundMode.Palette)
                    data.Direction=(ScreenBackgroundDirection)ModularUIEffects.DesignerDropdown.EnumPopup("Direction",data.Direction);
                if(data.Mode==ScreenBackgroundMode.CustomSprite)
                {
                    sprite=(Sprite)EditorGUILayout.ObjectField("Sprite",sprite,typeof(Sprite),false);
                    data.SpriteFit=(ScreenBackgroundSpriteFit)ModularUIEffects.DesignerDropdown.EnumPopup("Scale",data.SpriteFit);
                    if(!sprite)EditorGUILayout.HelpBox("Assign a background sprite.",MessageType.Info);
                }
                data.Opacity=EditorGUILayout.Slider("Opacity",data.Opacity,0,1);
            }
        }
        public static void DrawPreview(Rect frame,ScreenLayout layout,bool checker=true)
            =>DrawPreview(frame,layout.Background,layout.BackgroundSprite,checker);
        public static void DrawPreview(Rect frame,ScreenBackgroundSettings data,Sprite sprite,bool checker=true)
        {
            if(data==null||!data.OverridesLegacy)return;
            // Checkerboard belongs to the workspace, never the generated scene.
            data.Colors(out var first,out var end);
            bool check=!data.HasVisual||data.Mode==ScreenBackgroundMode.CustomSprite||first.a<1||end.a<1;
            float cell=Mathf.Max(15,Mathf.Max(frame.width,frame.height)/28f);
            int cols=Mathf.CeilToInt(frame.width/cell),rows=Mathf.CeilToInt(frame.height/cell);
            if(checker&&check)for(int y=0;y<rows;y++)for(int x=0;x<cols;x++)
                EditorGUI.DrawRect(new Rect(frame.x+x*cell,frame.y+y*cell,Mathf.Min(cell,frame.width-x*cell),Mathf.Min(cell,frame.height-y*cell)),
                    (x+y)%2==0?new Color(.31f,.31f,.34f):new Color(.40f,.40f,.43f));
            if(!data.HasVisual||data.Opacity<=0)return;
            if(data.Mode==ScreenBackgroundMode.CustomSprite)
            {
                if(!sprite)return;
                Rect draw=frame;
                if(data.SpriteFit==ScreenBackgroundSpriteFit.Fit)
                {float factor=Mathf.Min(frame.width/sprite.rect.width,frame.height/sprite.rect.height);var size=sprite.rect.size*factor;draw=new Rect(frame.center-size*.5f,size);}
                Color saved=GUI.color;
                try
                {
                    GUI.color=first;
                    if(!sprite.packed)
                    {
                        var tex=sprite.texture;var r=sprite.textureRect;
                        GUI.DrawTextureWithTexCoords(draw,tex,new Rect(r.x/tex.width,r.y/tex.height,r.width/tex.width,r.height/tex.height),true);
                    }
                    else
                    {
                        var preview=AssetPreview.GetAssetPreview(sprite);
                        if(preview)GUI.DrawTexture(draw,preview,ScaleMode.ScaleToFit,true);
                    }
                }
                finally{GUI.color=saved;}
                return;
            }
            if(data.Mode==ScreenBackgroundMode.SolidColor){EditorGUI.DrawRect(frame,first);return;}
            bool horizontal=data.Direction==ScreenBackgroundDirection.Horizontal;
            for(int i=0;i<48;i++)
            {
                float a=i/48f,b=(i+1)/48f;
                var rect=horizontal?Rect.MinMaxRect(frame.x+frame.width*a,frame.y,frame.x+frame.width*b,frame.yMax):
                    Rect.MinMaxRect(frame.x,frame.y+frame.height*a,frame.xMax,frame.y+frame.height*b);
                EditorGUI.DrawRect(rect,Color.Lerp(first,end,(a+b)*.5f));
            }
        }
    }
}
