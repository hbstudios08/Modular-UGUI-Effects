using System;
using UnityEngine;

namespace ModularUIEffects
{
    public enum ScreenLayoutOperation
    {
        AlignLeft, AlignCenter, AlignRight, AlignTop, AlignMiddle, AlignBottom,
        EqualWidth, EqualHeight, DistributeHorizontal, DistributeVertical
    }

    // Shared authoring math only. Normalized, top-left coordinates; no scene or asset access.
    public static class ScreenLayoutGeometry
    {
        // Same mouse geometry for individual controls and container roots.
        public static Rect DragRect(Rect original,Vector2 delta,bool resize,bool snap)
        {
            if(resize)
            {
                original.width+=delta.x;original.height+=delta.y;
                if(snap){original.width=Mathf.Round(original.width/.02f)*.02f;original.height=Mathf.Round(original.height/.02f)*.02f;}
                original.width=Mathf.Clamp(original.width,Mathf.Min(.02f,1-original.x),1-original.x);
                original.height=Mathf.Clamp(original.height,Mathf.Min(.02f,1-original.y),1-original.y);
            }
            else original.position+=DragDelta(original,delta,snap);
            return original;
        }
        public static Vector2 DragDelta(Rect bounds,Vector2 delta,bool snap)
        {
            if(snap)
            {
                delta.x=Mathf.Round((bounds.x+delta.x)/.02f)*.02f-bounds.x;
                delta.y=Mathf.Round((bounds.y+delta.y)/.02f)*.02f-bounds.y;
            }
            delta.x=Mathf.Clamp(delta.x,-bounds.xMin,Mathf.Max(-bounds.xMin,1-bounds.xMax));
            delta.y=Mathf.Clamp(delta.y,-bounds.yMin,Mathf.Max(-bounds.yMin,1-bounds.yMax));
            return delta;
        }
        public static Rect ContainerHandle(Rect r,float size=12){size=Mathf.Min(size,Mathf.Min(r.width,r.height));return new Rect(r.xMax-size,r.yMax-size,size,size);}
        public static Rect ContainerGrip(Rect r)=>new Rect(r.x,r.y,r.width,Mathf.Min(18,r.height));
        public static bool ContainerBorder(Rect r,Vector2 point)
        {
            if(!r.Contains(point))return false;
            return point.x-r.xMin<=4||r.xMax-point.x<=4||r.yMax-point.y<=4||ContainerGrip(r).Contains(point);
        }
        public static Rect Bounds(Rect[] items)
        {
            if(items.Length==0)return new Rect();
            var b=items[0];
            for(int i=1;i<items.Length;i++)
                b=Rect.MinMaxRect(Mathf.Min(b.xMin,items[i].xMin),Mathf.Min(b.yMin,items[i].yMin),
                    Mathf.Max(b.xMax,items[i].xMax),Mathf.Max(b.yMax,items[i].yMax));
            return b;
        }

        public static bool TryApply(Rect[] items,ScreenLayoutOperation operation,out Rect[] result)
        {
            result=(Rect[])items.Clone();
            if(items.Length<2)return false;
            var group=Bounds(items);
            if(operation==ScreenLayoutOperation.DistributeHorizontal||operation==ScreenLayoutOperation.DistributeVertical)
            {
                if(items.Length<3)return false;
                bool horizontal=operation==ScreenLayoutOperation.DistributeHorizontal;
                var order=new int[items.Length];double total=0;
                for(int i=0;i<items.Length;i++){order[i]=i;total+=horizontal?items[i].width:items[i].height;}
                if(total>1.0000001)return false;
                Array.Sort(order,(a,b)=>{
                    float first=horizontal?items[a].center.x:items[a].center.y;
                    float second=horizontal?items[b].center.x:items[b].center.y;
                    int compare=first.CompareTo(second);return compare==0?a.CompareTo(b):compare;
                });
                double span=Math.Min(1,Math.Max(total,horizontal?group.width:group.height));
                double start=Math.Max(0,Math.Min(horizontal?group.xMin:group.yMin,1-span));
                double gap=Math.Max(0,(span-total)/(items.Length-1)),cursor=start;
                foreach(int index in order)
                {
                    var r=items[index];
                    if(horizontal){r.x=Mathf.Clamp((float)cursor,0,Mathf.Max(0,1-r.width));cursor+=r.width+gap;}
                    else{r.y=Mathf.Clamp((float)cursor,0,Mathf.Max(0,1-r.height));cursor+=r.height+gap;}
                    result[index]=r;
                }
                return true;
            }

            float maxWidth=0,maxHeight=0;
            foreach(var item in items){maxWidth=Mathf.Max(maxWidth,item.width);maxHeight=Mathf.Max(maxHeight,item.height);}
            for(int i=0;i<items.Length;i++)
            {
                var r=items[i];
                switch(operation)
                {
                    case ScreenLayoutOperation.AlignLeft:r.x=group.xMin;break;
                    case ScreenLayoutOperation.AlignCenter:r.x=group.center.x-r.width*.5f;break;
                    case ScreenLayoutOperation.AlignRight:r.x=group.xMax-r.width;break;
                    case ScreenLayoutOperation.AlignTop:r.y=group.yMin;break;
                    case ScreenLayoutOperation.AlignMiddle:r.y=group.center.y-r.height*.5f;break;
                    case ScreenLayoutOperation.AlignBottom:r.y=group.yMax-r.height;break;
                    case ScreenLayoutOperation.EqualWidth:r.x=r.center.x-maxWidth*.5f;r.width=maxWidth;break;
                    case ScreenLayoutOperation.EqualHeight:r.y=r.center.y-maxHeight*.5f;r.height=maxHeight;break;
                    default:return false;
                }
                r.x=Mathf.Clamp(r.x,0,Mathf.Max(0,1-r.width));r.y=Mathf.Clamp(r.y,0,Mathf.Max(0,1-r.height));
                result[i]=r;
            }
            return true;
        }

        public static Vector2 ResizeScale(Rect[] items,Rect group,Vector2 delta,bool snap)
        {
            float minX=0,minY=0;
            foreach(var r in items)
            {
                minX=Mathf.Max(minX,Mathf.Min(.02f,r.width)/r.width);
                minY=Mathf.Max(minY,Mathf.Min(.02f,r.height)/r.height);
            }
            var size=group.size+delta;
            if(snap){size.x=Mathf.Round(size.x/.02f)*.02f;size.y=Mathf.Round(size.y/.02f)*.02f;}
            float maxWidth=Mathf.Max(0,1-group.xMin),maxHeight=Mathf.Max(0,1-group.yMin);
            return new Vector2(
                Mathf.Clamp(size.x,Mathf.Min(maxWidth,group.width*minX),maxWidth)/group.width,
                Mathf.Clamp(size.y,Mathf.Min(maxHeight,group.height*minY),maxHeight)/group.height);
        }

        public static Rect ResizeMember(Rect item,Rect group,Vector2 scale)
        {
            var position=group.position+Vector2.Scale(item.position-group.position,scale);
            var size=Vector2.Scale(item.size,scale);
            return new Rect(position,size);
        }
    }
}
