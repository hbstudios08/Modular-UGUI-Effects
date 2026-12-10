using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;

namespace ModularUIEffects
{
    internal static class SpriteEdgeFieldCache
    {
        internal struct Key : IEquatable<Key>
        {
            internal Sprite sprite;
            internal Texture texture;
            internal Vector2 size;
            internal Vector4 innerLayout, innerUV, outerUV, bounds;
            internal int padding;
            public bool Equals(Key b) => ReferenceEquals(sprite,b.sprite) && ReferenceEquals(texture,b.texture) && size.Equals(b.size) && innerLayout.Equals(b.innerLayout) && innerUV.Equals(b.innerUV) && outerUV.Equals(b.outerUV) && bounds.Equals(b.bounds) && padding==b.padding;
            public override bool Equals(object obj) => obj is Key key && Equals(key);
            public override int GetHashCode()
            {
                unchecked
                {
                    int h=ReferenceEquals(sprite,null)?0:System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(sprite);
                    h=h*31+(ReferenceEquals(texture,null)?0:System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(texture));
                    h=h*31+size.GetHashCode(); h=h*31+innerLayout.GetHashCode(); h=h*31+innerUV.GetHashCode(); h=h*31+outerUV.GetHashCode(); h=h*31+bounds.GetHashCode();
                    return h*31+padding;
                }
            }
        }
        internal sealed class Entry
        {
            internal Texture2D texture;
            internal Vector4 uv;
            internal float range;
            internal int users, bytes;
            internal double lastUsed;
        }
        internal enum Result { Pending, Success, Unsupported }
        static readonly Dictionary<Key,Entry> entries = new Dictionary<Key,Entry>();
        const int MaxAxis=1024, MaxBytes=16*1024*1024;
        static int bytes, lastFrame=-1;
        static double lastBuild=-10;
        internal static Result Acquire(Key key, out Entry entry)
        {
            if (entries.TryGetValue(key,out entry) && entry.texture!=null)
            { entry.users++; entry.lastUsed=Time.realtimeSinceStartupAsDouble; return Result.Success; }
            if(entry!=null){entries.Remove(key);bytes-=entry.bytes;}
            entry=null;
            if (key.sprite==null || key.texture==null || key.size.x<=0 || key.size.y<=0 || key.padding>128) return Result.Unsupported;
            double now=Time.realtimeSinceStartupAsDouble;
            if (Application.isPlaying ? lastFrame==Time.frameCount : now-lastBuild<.05) return Result.Pending;
            lastFrame=Time.frameCount; lastBuild=now;
            try { entry=Build(key); }
            catch (Exception) { return Result.Unsupported; }
            if (entry==null) return Result.Unsupported;
            Trim(entry.bytes);
            if (bytes+entry.bytes>MaxBytes) { DestroyTexture(entry.texture); entry=null; return Result.Unsupported; }
            entry.users=1; entry.lastUsed=now; entries[key]=entry; bytes+=entry.bytes;
            return Result.Success;
        }
        internal static void Release(Entry entry)
        {
            if(entry==null)return;
            entry.users=Mathf.Max(0,entry.users-1);
            entry.lastUsed=Time.realtimeSinceStartupAsDouble;
            Trim(0);
        }
        static void Trim(int incoming)
        {
            while(bytes+incoming>MaxBytes || entries.Count>48)
            {
                Key victim=default; Entry oldest=null;
                foreach(var pair in entries) if(pair.Value.users==0 && (oldest==null || pair.Value.lastUsed<oldest.lastUsed)) { victim=pair.Key; oldest=pair.Value; }
                if(oldest==null)break;
                entries.Remove(victim);bytes-=oldest.bytes;DestroyTexture(oldest.texture);
            }
        }
        static void DestroyTexture(Texture2D t)
        {
            if(t==null)return;
            if(Application.isPlaying)UnityEngine.Object.Destroy(t);else UnityEngine.Object.DestroyImmediate(t);
        }
        static Color32[] ReadSource(Key k,int w,int h)
        {
            if(k.texture is Texture2D readable && readable.isReadable && readable.width<=MaxAxis && readable.height<=MaxAxis)
            {
                int x=Mathf.RoundToInt(k.bounds.x*readable.width),y=Mathf.RoundToInt(k.bounds.y*readable.height);
                if(x>=0 && y>=0 && x+w<=readable.width && y+h<=readable.height && Mathf.Abs((k.bounds.z-k.bounds.x)*readable.width-w)<.001f && Mathf.Abs((k.bounds.w-k.bounds.y)*readable.height-h)<.001f && Mathf.Abs(k.bounds.x*readable.width-x)<.001f && Mathf.Abs(k.bounds.y*readable.height-y)<.001f)
                {
                    try
                    {
                        var pixels=readable.GetPixels32();var cropped=new Color32[w*h];
                        for(int row=0;row<h;row++)Array.Copy(pixels,(y+row)*readable.width+x,cropped,row*w,w);
                        return cropped;
                    }
                    catch(UnityException) { }
                }
            }
            var old=RenderTexture.active; var oldSRGB=GL.sRGBWrite;
            RenderTexture rt=null;Texture2D copy=null;
            try
            {
                rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                GL.sRGBWrite=false;
                Graphics.Blit(k.texture,rt,new Vector2(k.bounds.z-k.bounds.x,k.bounds.w-k.bounds.y),new Vector2(k.bounds.x,k.bounds.y));
                RenderTexture.active=rt;
                copy=new Texture2D(w,h,TextureFormat.RGBA32,false,true);
                copy.ReadPixels(new Rect(0,0,w,h),0,0,false);
                return copy.GetPixels32();
            }
            finally { RenderTexture.active=old;GL.sRGBWrite=oldSRGB;if(rt!=null)RenderTexture.ReleaseTemporary(rt);DestroyTexture(copy); }
        }
        static float Map(float p,float a,float b,float u0,float u1,float u2,float u3)
        {
            if(p<a && a>1e-6f)return Mathf.Lerp(u0,u1,Mathf.Clamp01(p/a));
            if(p>b && b<.999999f)return Mathf.Lerp(u2,u3,Mathf.Clamp01((p-b)/Mathf.Max(1-b,1e-6f)));
            return Mathf.Lerp(u1,u2,Mathf.Clamp01((p-a)/Mathf.Max(b-a,1e-6f)));
        }
        static float Alpha(Color32[] source,int w,int h,float u,float v)
        {
            float x=Mathf.Clamp(u*w-.5f,0,w-1),y=Mathf.Clamp(v*h-.5f,0,h-1);
            int x0=(int)x,y0=(int)y,x1=Mathf.Min(w-1,x0+1),y1=Mathf.Min(h-1,y0+1);
            return Mathf.Lerp(Mathf.Lerp(source[y0*w+x0].a,source[y0*w+x1].a,x-x0),Mathf.Lerp(source[y1*w+x0].a,source[y1*w+x1].a,x-x0),y-y0)/255f;
        }
        static Entry Build(Key k)
        {
            float du=k.bounds.z-k.bounds.x,dv=k.bounds.w-k.bounds.y;
            if(du<=0 || dv<=0)return null;
            int sw=Mathf.Clamp(Mathf.CeilToInt(du*k.texture.width),1,MaxAxis),sh=Mathf.Clamp(Mathf.CeilToInt(dv*k.texture.height),1,MaxAxis);
            var source=ReadSource(k,sw,sh);
            float cell=Mathf.Max(.5f,(Mathf.Max(k.size.x,k.size.y)+2*k.padding+4)/(MaxAxis-4));
            int pad=Mathf.CeilToInt(k.padding/cell)+2;
            int w=Mathf.CeilToInt(k.size.x/cell)+2*pad,h=Mathf.CeilToInt(k.size.y/cell)+2*pad;
            if(w>MaxAxis || h>MaxAxis || w<1 || h<1)return null;
            var inside=new bool[w*h];bool any=false;
            for(int y=0;y<h;y++)
            {
                float v=(y+.5f-pad)*cell/k.size.y;
                if(v<0 || v>1)continue;
                float sv=(Map(v,k.innerLayout.y,k.innerLayout.w,k.outerUV.y,k.innerUV.y,k.innerUV.w,k.outerUV.w)-k.bounds.y)/dv;
                for(int x=0;x<w;x++)
                {
                    float u=(x+.5f-pad)*cell/k.size.x;
                    if(u<0 || u>1)continue;
                    float su=(Map(u,k.innerLayout.x,k.innerLayout.z,k.outerUV.x,k.innerUV.x,k.innerUV.z,k.outerUV.z)-k.bounds.x)/du;
                    if(Alpha(source,sw,sh,su,sv)>=.5f){inside[y*w+x]=true;any=true;}
                }
            }
            if(!any)return null;
            var toInside=Distances(inside,w,h,true);var toOutside=Distances(inside,w,h,false);
            float range=Mathf.Max(k.padding+2*cell,8);
            var distances=new float[w*h];
            for(int i=0;i<distances.Length;i++)
                distances[i]=(inside[i]?1:-1)*Mathf.Max(0,Mathf.Sqrt(inside[i]?toOutside[i]:toInside[i])-.5f)*cell;
            var colors=new Color32[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                int i=y*w+x;
                float dx=distances[y*w+Mathf.Min(w-1,x+1)]-distances[y*w+Mathf.Max(0,x-1)];
                float dy=distances[Mathf.Min(h-1,y+1)*w+x]-distances[Mathf.Max(0,y-1)*w+x];
                float len=Mathf.Sqrt(dx*dx+dy*dy);
                if(len>1e-5f){dx/=len;dy/=len;}else{dx=dy=0;}
                int packed=Mathf.RoundToInt(Mathf.Clamp01(.5f+distances[i]/(2*range))*65535f);
                colors[i]=new Color32((byte)(packed>>8),Encode(.5f+.5f*dx),Encode(.5f+.5f*dy),(byte)(packed&255));
            }
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false,true){name="Modular UI Cached Edge Field",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            try { texture.SetPixels32(colors);texture.Apply(false,true); }
            catch { DestroyTexture(texture);throw; }
            return new Entry{texture=texture,range=range,bytes=w*h*4,uv=new Vector4(k.size.x/(w*cell),k.size.y/(h*cell),pad/(float)w,pad/(float)h)};
        }
        static byte Encode(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value)*255);
        static float[] Distances(bool[] mask,int w,int h,bool target)
        {
            const float inf=1e12f;
            int n=Mathf.Max(w,h);var f=new float[n];var d=new float[n];var v=new int[n];var z=new float[n+1];
            var result=new float[w*h];
            for(int y=0;y<h;y++)
            {
                for(int x=0;x<w;x++)f[x]=mask[y*w+x]==target?0:inf;
                Transform(f,d,w,v,z);
                for(int x=0;x<w;x++)result[y*w+x]=d[x];
            }
            for(int x=0;x<w;x++)
            {
                for(int y=0;y<h;y++)f[y]=result[y*w+x];
                Transform(f,d,h,v,z);
                for(int y=0;y<h;y++)result[y*w+x]=d[y];
            }
            return result;
        }
        static void Transform(float[] f,float[] d,int n,int[] v,float[] z)
        {
            int k=0;v[0]=0;z[0]=float.NegativeInfinity;z[1]=float.PositiveInfinity;
            for(int q=1;q<n;q++)
            {
                float s;
                do
                {
                    int p=v[k];s=((f[q]-f[p])+(q*q-p*p))/(2f*(q-p));
                    if(s>z[k])break;
                    k--;
                }while(k>=0);
                if(k<0){k=0;v[0]=q;z[0]=float.NegativeInfinity;z[1]=float.PositiveInfinity;continue;}
                k++;v[k]=q;z[k]=s;z[k+1]=float.PositiveInfinity;
            }
            k=0;
            for(int q=0;q<n;q++){while(z[k+1]<q)k++;float delta=q-v[k];d[q]=delta*delta+f[v[k]];}
        }
    }
}
