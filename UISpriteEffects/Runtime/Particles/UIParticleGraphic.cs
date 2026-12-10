using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [ExecuteAlways]
    [AddComponentMenu("")]
    public sealed class UIParticleGraphic : MaskableGraphic
    {
        public ParticleSettings settings;
        public readonly ParticleSimulation simulation = new ParticleSimulation();
        Texture2D generated;
        string generatedKey;
        sealed class PoolEntry { public Texture2D texture; public int users; }
        static readonly System.Collections.Generic.Dictionary<string,PoolEntry> pool = new System.Collections.Generic.Dictionary<string,PoolEntry>();
        Texture2D Acquire(string kind)
        {
            generatedKey = kind ?? "soft";
            if(!pool.TryGetValue(generatedKey,out var entry) || entry.texture==null)
            { entry=new PoolEntry { texture=CreateTexture(generatedKey) };pool[generatedKey]=entry; }
            entry.users++;return entry.texture;
        }
        Texture texture;
        public override Texture mainTexture => texture != null ? texture : Texture2D.whiteTexture;
        string textureKey;
        Texture2D lastOverride;
        public void Configure(ParticleSettings s, Texture2D textureOverride = null)
        {
            settings=s;raycastTarget=false;
            string key=s.texture+"|"+s.textureResource;
            if(key==textureKey && lastOverride==textureOverride && texture!=null)return;
            textureKey=key;lastOverride=textureOverride;ReleaseTexture();
            texture=textureOverride;
            if(texture==null && !string.IsNullOrEmpty(s.textureResource))texture=Resources.Load<Texture2D>(s.textureResource);
            if(texture==null)texture=generated=Acquire(s.texture);
            SetMaterialDirty();SetVerticesDirty();
        }
        static Texture2D CreateTexture(string kind)
        {
            if(kind=="smoke")return SmokeTextureGenerator.Create();
            const int n=64;var t=new Texture2D(n,n,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=2*(x+.5f)/n-1,v=2*(y+.5f)/n-1,d=Mathf.Sqrt(u*u+v*v),a;
                switch(kind){case "square":a=Mathf.Clamp01((1-Mathf.Max(Mathf.Abs(u),Mathf.Abs(v)))*n*.5f);break;case "circle":a=Mathf.Clamp01((.94f-d)*n*.5f);break;case "ring":a=Mathf.Clamp01((.13f-Mathf.Abs(d-.68f))*n*.5f);break;case "spark":case "goldspark":a=Mathf.Max(Mathf.Pow(Mathf.Clamp01(1-d),3),Mathf.Pow(Mathf.Clamp01(1-Mathf.Sqrt(Mathf.Abs(u))-Mathf.Sqrt(Mathf.Abs(v))),.5f));break;default:a=Mathf.Pow(Mathf.Clamp01(1-d),1.5f);break;}
                pixels[y*n+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(a*255));
            }
            t.SetPixels32(pixels);t.Apply(false,true);return t;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var s=settings;if(s==null)return;
            foreach(var p in simulation.particles)
            {
                float t=Mathf.Clamp01(p.age/p.lifetime),a=s.opacity;
                if(s.fadeIn>0)a*=Mathf.Clamp01(t/s.fadeIn);
                if(s.fadeOut<1)a*=Mathf.Clamp01((1-t)/Mathf.Max(.001f,1-s.fadeOut));
                Color c=p.color;c.a*=a;Quad(vh,p.position,p.size*Mathf.Lerp(1,s.endSize,t),p.angle,c);
            }
            if(s.shape=="rectangle" && simulation.emitting && (s.loop || simulation.elapsed<s.duration) && s.headSize>0)
            {
                var p=ParticleSimulation.PathPoint(rectTransform.rect,s,simulation.distance)+s.emitterOffset;
                Quad(vh,p,s.headSize,0,new Color(1,.94f,.65f,s.opacity));
            }
        }
        static void Quad(VertexHelper vh,Vector2 p,float size,float angle,Color c)
        {
            if(size<=0)return;int i=vh.currentVertCount;float r=size*.5f,a=angle*Mathf.Deg2Rad;Vector2 x=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,y=new Vector2(-x.y,x.x);
            vh.AddVert(p-x-y,c,new Vector2(0,0));vh.AddVert(p-x+y,c,new Vector2(0,1));vh.AddVert(p+x+y,c,new Vector2(1,1));vh.AddVert(p+x-y,c,new Vector2(1,0));vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i+2,i+3,i);
        }
        void ReleaseTexture(){if(generated!=null && generatedKey!=null && pool.TryGetValue(generatedKey,out var entry) && --entry.users<=0){pool.Remove(generatedKey);if(Application.isPlaying)Destroy(generated);else DestroyImmediate(generated);}generatedKey=null;generated=null;texture=null;}
        protected override void OnDestroy(){ReleaseTexture();base.OnDestroy();}
    }
}
