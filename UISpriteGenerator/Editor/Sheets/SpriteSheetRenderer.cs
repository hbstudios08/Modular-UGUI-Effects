using System;
using UnityEngine;

namespace ModularUISprites
{
    public struct SpriteSheetLayout
    {
        public int FrameWidth, FrameHeight, Frames, Columns, Rows, Gap, Margin, Width, Height;
        public static SpriteSheetLayout Create(SpriteRecipe r,SpriteSheetSettings s)
        {
            var l=new SpriteSheetLayout();
            l.FrameWidth=Mathf.Clamp(r.width,8,2048);l.FrameHeight=Mathf.Clamp(r.height,8,2048);
            l.Frames=Mathf.Clamp(s.frames,1,128);l.Columns=Mathf.Clamp(s.columns,1,l.Frames);l.Rows=(l.Frames+l.Columns-1)/l.Columns;
            l.Gap=Mathf.Clamp(s.gap,0,64);l.Margin=Mathf.Clamp(s.margin,0,64);
            l.Width=l.Columns*l.FrameWidth+(l.Columns-1)*l.Gap+2*l.Margin;l.Height=l.Rows*l.FrameHeight+(l.Rows-1)*l.Gap+2*l.Margin;
            return l;
        }
        public RectInt FrameRect(int i)=>new RectInt(Margin+i%Columns*(FrameWidth+Gap),Margin+(Rows-1-i/Columns)*(FrameHeight+Gap),FrameWidth,FrameHeight);
        public bool Fits=>Width<=Mathf.Min(4096,SystemInfo.maxTextureSize)&&Height<=Mathf.Min(4096,SystemInfo.maxTextureSize);
    }
    public sealed class SpriteSheetRenderer
    {
        readonly Color32[] source;
        readonly int width,height;
        public SpriteSheetRenderer(Texture2D texture){source=texture.GetPixels32();width=texture.width;height=texture.height;}
        public Color32[] Frame(SpriteSheetSettings settings,int index)
        {
            int n=Mathf.Clamp(settings.frames,1,128);
            float t=n<=1?0:Mathf.Clamp(index,0,n-1)/(float)(settings.loop?n:n-1);
            var f=SpriteFrameTransform.Identity;
            SpriteSheetModules.Get(settings.animation).Evaluate(t,settings,ref f);
            var output=new Color32[width*height];
            float scale=Mathf.Max(.001f,f.scale),angle=-f.angle*Mathf.Deg2Rad,cs=Mathf.Cos(angle),sn=Mathf.Sin(angle);
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                float px=x+.5f-width*.5f,py=y+.5f-height*.5f;
                float sx=(cs*px-sn*py)/scale+width*.5f-.5f,sy=(sn*px+cs*py)/scale+height*.5f-.5f;
                Color c=Sample(sx,sy);
                c.r*=f.tint.r;c.g*=f.tint.g;c.b*=f.tint.b;c.a*=Mathf.Clamp01(f.opacity)*f.tint.a;
                if(f.shineIntensity>0&&c.a>0)
                {
                    float pos=(x+.5f)/width-.5f+((y+.5f)/height-.5f)*.35f;
                    float band=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Abs(pos-f.shinePosition)/Mathf.Max(.001f,f.shineWidth)));
                    c.r+=f.shineColor.r*band*f.shineIntensity*f.shineColor.a;c.g+=f.shineColor.g*band*f.shineIntensity*f.shineColor.a;c.b+=f.shineColor.b*band*f.shineIntensity*f.shineColor.a;
                }
                output[y*width+x]=c;
            }
            return output;
        }
        Color PremulAt(int x,int y)
        {
            if(x<0||x>=width||y<0||y>=height)return Color.clear;
            Color c=source[y*width+x];return new Color(c.r*c.a,c.g*c.a,c.b*c.a,c.a);
        }
        Color Sample(float x,float y)
        {
            int ix=Mathf.FloorToInt(x),iy=Mathf.FloorToInt(y);
            float fx=x-ix,fy=y-iy;
            Color c=Color.LerpUnclamped(Color.LerpUnclamped(PremulAt(ix,iy),PremulAt(ix+1,iy),fx),Color.LerpUnclamped(PremulAt(ix,iy+1),PremulAt(ix+1,iy+1),fx),fy);
            return c.a<=.00001f?Color.clear:new Color(c.r/c.a,c.g/c.a,c.b/c.a,c.a);
        }
        public static Texture2D Generate(SpriteRecipe recipe,SpriteSheetSettings settings,Action<int,int> progress=null)
        {
            GeneratorRuntimeEffects.CheckExport(recipe);
            var layout=SpriteSheetLayout.Create(recipe,settings);
            if(!layout.Fits)throw new ArgumentException("Sheet exceeds the 4096/device texture limit. Reduce frame size, count or columns.");
            Texture2D baseTex=null,sheet=null;
            try
            {
                baseTex=SpriteRendererCore.Generate(recipe);
                var renderer=new SpriteSheetRenderer(baseTex);
                var pixels=new Color32[layout.Width*layout.Height];
                for(int i=0;i<layout.Frames;i++)
                {
                    progress?.Invoke(i,layout.Frames);
                    var frame=renderer.Frame(settings,i);var rect=layout.FrameRect(i);
                    for(int y=0;y<layout.FrameHeight;y++)Array.Copy(frame,y*layout.FrameWidth,pixels,(rect.y+y)*layout.Width+rect.x,layout.FrameWidth);
                }
                sheet=new Texture2D(layout.Width,layout.Height,TextureFormat.RGBA32,false);sheet.SetPixels32(pixels);sheet.Apply(false,false);
                sheet.hideFlags=HideFlags.HideAndDontSave;return sheet;
            }
            catch{if(sheet!=null)UnityEngine.Object.DestroyImmediate(sheet);throw;}
            finally{if(baseTex!=null)UnityEngine.Object.DestroyImmediate(baseTex);}
        }
    }
}
