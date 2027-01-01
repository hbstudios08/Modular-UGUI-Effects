using System;
using UnityEngine;

namespace ModularUIEffects
{
    public enum ScreenContainerMode { Free, Horizontal, Vertical, Grid }

    [Serializable]
    public sealed class ScreenContainer
    {
        public string Id,Name="Layout";
        public ScreenContainerMode Mode;
        public Rect Bounds=new Rect(.15f,.2f,.7f,.6f);
        // Fractions of container width/height: left, top, right, bottom.
        public Vector4 Padding=new Vector4(.03f,.03f,.03f,.03f);
        public float Spacing=.025f;
        public int Columns=3,PortraitColumns=2;
        public bool Responsive=true,OverridePortraitBounds,StackInPortrait;
        public Rect PortraitBounds=new Rect(.1f,.15f,.8f,.7f);
        public bool UsesPortraitBounds(bool portrait)=>Responsive&&OverridePortraitBounds&&portrait;
        public Rect BoundsFor(bool portrait)=>UsesPortraitBounds(portrait)?PortraitBounds:Bounds;
        public void SetBoundsFor(bool portrait,Rect value){if(UsesPortraitBounds(portrait))PortraitBounds=value;else Bounds=value;}
        public ScreenContainer Copy()=>(ScreenContainer)MemberwiseClone();
    }

    // Normalized authoring geometry used by both builders. Actual automatic
    // layouts are implemented by native Unity layout groups on generated slots.
    public static class ScreenContainerLayout
    {
        public const int MaxContainers=64;
        public static bool ValidRect(Rect r)=>Finite(r.x)&&Finite(r.y)&&Finite(r.width)&&Finite(r.height)&&
            r.x>=0&&r.y>=0&&r.width>0&&r.height>0&&r.xMax<=1.0001f&&r.yMax<=1.0001f;
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static bool Valid(ScreenContainer c)=>c!=null&&!string.IsNullOrEmpty(c.Id)&&c.Id.Length<=128&&
            (c.Name?.Length??0)<=256&&ValidRect(c.Bounds)&&(!c.OverridePortraitBounds||ValidRect(c.PortraitBounds))&&Enum.IsDefined(typeof(ScreenContainerMode),c.Mode)&&
            ValidPadding(c.Padding.x)&&ValidPadding(c.Padding.y)&&ValidPadding(c.Padding.z)&&ValidPadding(c.Padding.w)&&
            Finite(c.Spacing)&&c.Spacing>=0&&c.Spacing<=.2f&&c.Columns>=1&&c.Columns<=32&&c.PortraitColumns>=1&&c.PortraitColumns<=32;
        static bool ValidPadding(float p)=>Finite(p)&&p>=0&&p<=.25f;
        public static Rect Clamp(Rect r)
        {
            r.width=Mathf.Clamp(r.width,.02f,1);r.height=Mathf.Clamp(r.height,.02f,1);
            r.x=Mathf.Clamp(r.x,0,1-r.width);r.y=Mathf.Clamp(r.y,0,1-r.height);return r;
        }
        public static int ColumnCount(ScreenContainer c,int count,bool portrait)
        {
            count=Mathf.Max(1,count);
            if(c.Mode==ScreenContainerMode.Horizontal)return c.Responsive&&c.StackInPortrait&&portrait?1:count;
            if(c.Mode==ScreenContainerMode.Vertical)return 1;
            return Mathf.Clamp(c.Responsive&&portrait?c.PortraitColumns:c.Columns,1,count);
        }
        // Clamp spacing so even dense grids retain positive slot sizes.
        public static float Gap(float available,int count,float desired)=>count<=1?0:Mathf.Min(desired,available/(count-1)*.5f);
        public static Rect Slot(ScreenContainer c,int index,int count,bool portrait)
        {
            int columns=ColumnCount(c,count,portrait),rows=Mathf.Max(1,Mathf.CeilToInt((float)count/columns));
            float width=1-c.Padding.x-c.Padding.z,height=1-c.Padding.y-c.Padding.w;
            float gapX=Gap(width,columns,c.Spacing),gapY=Gap(height,rows,c.Spacing);
            float w=(width-gapX*(columns-1))/columns,h=(height-gapY*(rows-1))/rows;
            return new Rect(c.Padding.x+(index%columns)*(w+gapX),c.Padding.y+(index/columns)*(h+gapY),w,h);
        }
        public static void Reflow(RuntimeScreenLayout layout,bool portrait)
        {
            if(layout?.Containers==null||layout.Elements==null)return;
            foreach(var c in layout.Containers)
            {
                if(!Valid(c))continue;
                var members=layout.Elements.FindAll(e=>e!=null&&e.ContainerId==c.Id&&(c.Mode==ScreenContainerMode.Free||e.Visible));
                for(int i=0;i<members.Count;i++)
                {
                    var item=members[i];var local=c.Mode==ScreenContainerMode.Free?item.ContainerLocalBounds:Slot(c,i,members.Count,portrait);
                    item.Bounds=Absolute(c.BoundsFor(portrait),local);
                }
            }
        }
        public static Rect Absolute(Rect parent,Rect child)=>new Rect(parent.x+child.x*parent.width,parent.y+child.y*parent.height,child.width*parent.width,child.height*parent.height);
        public static Rect Relative(Rect parent,Rect child)=>Clamp(new Rect((child.x-parent.x)/parent.width,(child.y-parent.y)/parent.height,child.width/parent.width,child.height/parent.height));
    }
}
