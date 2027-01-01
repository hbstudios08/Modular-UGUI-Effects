using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    internal static class MaterialSymbolRasterizer
    {
        struct Hit { public float x; public int winding; }
        internal static Texture2D Render(Vector2[][] contours,int size)
        {
            if(contours==null)throw new ArgumentException("Icon not found.");
            if(size<16 || size>256)throw new ArgumentOutOfRangeException(nameof(size));
            const int samples=4;
            int fine=size*samples;
            var coverage=new int[size*size];
            var hits=new List<Hit>(128);
            // Scan from bottom to top (Unity texture origin); non-zero winding retains holes.
            for(int row=0;row<fine;row++)
            {
                float y=(row+.5f)/fine;
                hits.Clear();
                foreach(var path in contours)
                {
                    for(int k=0;k<path.Length;k++)
                    {
                        var a=path[k];var b=path[(k+1)%path.Length];
                        if((a.y<=y && b.y>y)||(b.y<=y && a.y>y))
                            hits.Add(new Hit{x=(a.x+(y-a.y)*(b.x-a.x)/(b.y-a.y))*fine,winding=b.y>a.y?1:-1});
                    }
                }
                hits.Sort((a,b)=>a.x.CompareTo(b.x));
                int winding=0;float start=0;
                foreach(var hit in hits)
                {
                    int next=winding+hit.winding;
                    if(winding==0 && next!=0)start=hit.x;
                    if(winding!=0 && next==0)
                    {
                        int lo=Mathf.Clamp(Mathf.CeilToInt(start-.5f),0,fine),hi=Mathf.Clamp(Mathf.CeilToInt(hit.x-.5f),0,fine);
                        for(int x=lo;x<hi;x++)coverage[(row/samples)*size+x/samples]++;
                    }
                    winding=next;
                }
            }
            var pixels=new Color32[size*size];
            for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(255,255,255,(byte)Mathf.RoundToInt(coverage[i]*255f/(samples*samples)));
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,false){name="Material Symbol",hideFlags=HideFlags.HideAndDontSave};
            texture.SetPixels32(pixels);texture.Apply(false,false);return texture;
        }
    }
}
