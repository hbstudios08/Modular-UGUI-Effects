using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [ExecuteAlways, AddComponentMenu("")]
    public sealed class AtmosphereGraphic : MaskableGraphic
    {
        public VolumetricLightEffect rays;
        public LightningEffect lightning;
        public float elapsed;
        readonly Vector2[] points = new Vector2[65];

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(rays != null && rays.enabled) DrawRays(vh,rays);
            if(lightning != null && lightning.enabled && (lightning.loop || elapsed < Mathf.Max(.01f,lightning.duration))) DrawLightning(vh,lightning);
        }

        Vector2 Point(Vector2 uv)
        {
            var r=rectTransform.rect;
            return new Vector2(r.xMin+r.width*uv.x,r.yMin+r.height*uv.y);
        }
        static Vector2 Direction(float angle)
        {
            angle*=Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        }
        static Color Alpha(Color c,float a){c.a=Mathf.Clamp01(c.a*a);return c;}
        static float Hash(int n,int seed)
        {
            unchecked { uint x=(uint)(n*374761393+seed*668265263);x=(x^(x>>13))*1274126177u;return (x^(x>>16))/4294967295f; }
        }
        static void Quad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ca,Color cb,Color cc,Color cd)
        {
            int i=v.currentVertCount;
            v.AddVert(a,ca,Vector2.zero);v.AddVert(b,cb,Vector2.zero);v.AddVert(c,cc,Vector2.zero);v.AddVert(d,cd,Vector2.zero);
            v.AddTriangle(i,i+1,i+2);v.AddTriangle(i+2,i+3,i);
        }
        void DrawRays(VertexHelper v,VolumetricLightEffect s)
        {
            int count=Mathf.Clamp(s.rayCount,1,64);float spread=Mathf.Clamp(s.spreadAngle,0,360),len=Mathf.Max(0,s.rayLength);
            Vector2 origin=Point(s.origin);
            for(int i=0;i<count;i++)
            {
                float a=s.angle+elapsed*s.rotationSpeed-spread*.5f+spread*(i+.5f)/count;
                float jitter=1+Mathf.Clamp01(s.noiseStrength)*Mathf.Sin(i*13.7f+elapsed*2);
                float width=Mathf.Clamp(s.rayWidth,.1f,45)*.5f*jitter;
                Color center=Alpha(s.color,s.intensity*.24f*jitter), edge=Alpha(center,1-Mathf.Clamp01(s.softness)), clear=Alpha(center,0);
                Vector2 left=Direction(a-width),mid=Direction(a),right=Direction(a+width);
                Vector2 l=origin+left*len,m=origin+mid*len,r=origin+right*len;
                Vector2 near=origin+mid*Mathf.Min(2,len*.1f);
                Quad(v,origin,near,m,l,edge,center,clear,clear);
                Quad(v,near,origin,r,m,center,edge,clear,clear);
            }
        }
        static void Segment(VertexHelper v,Vector2 a,Vector2 b,float width,float glow,Color c,Color core,float intensity)
        {
            Vector2 delta=b-a;if(delta.sqrMagnitude<.000001f)return;
            Vector2 n=new Vector2(-delta.y,delta.x).normalized;
            float w=Mathf.Max(.05f,width)*.5f;
            Color inner=Alpha(c,intensity*.65f),outer=Alpha(c,0),bright=Alpha(core,intensity);
            if(glow>0)
            {
                Vector2 g=n*(w+glow),k=n*w;
                Quad(v,a-g,b-g,b-k,a-k,outer,outer,inner,inner);
                Quad(v,a+k,b+k,b+g,a+g,inner,inner,outer,outer);
            }
            Vector2 q=n*w;
            Quad(v,a-q,b-q,b+q,a+q,bright,bright,bright,bright);
        }
        void DrawLightning(VertexHelper v,LightningEffect s)
        {
            int count=Mathf.Clamp(s.segments,2,64), branches=Mathf.Clamp(s.branches,0,8);
            int frame=Mathf.FloorToInt(elapsed*Mathf.Clamp(s.frequency,0,60)),seed=unchecked(s.seed+frame*1013);
            Vector2 start=Point(s.start),end=Point(s.end),delta=end-start;
            if(delta.sqrMagnitude<.000001f)return;
            Vector2 n=new Vector2(-delta.y,delta.x).normalized;
            float flicker=s.intensity*(.65f+.35f*Hash(97,seed));
            for(int i=0;i<=count;i++)
            {
                float t=(float)i/count;
                points[i]=Vector2.Lerp(start,end,t)+n*((Hash(i,seed)*2-1)*Mathf.Max(0,s.randomness)*Mathf.Sin(t*Mathf.PI));
                if(i>0)Segment(v,points[i-1],points[i],s.thickness,s.glowRadius,s.color,s.coreColor,flicker);
            }
            for(int b=0;b<branches;b++)
            {
                int index=Mathf.Clamp(1+Mathf.FloorToInt(Hash(b+200,seed)*(count-1)),1,count-1);
                Vector2 p=points[index],target=p+delta.normalized*delta.magnitude*.14f+n*((b%2==0?1:-1)*Mathf.Max(0,s.randomness)*2);
                Vector2 origin=p;
                for(int j=1;j<=5;j++)
                {
                    float t=j/5f;
                    Vector2 q=Vector2.Lerp(origin,target,t)+n*((Hash(b*7+j+300,seed)*2-1)*s.randomness*.45f*Mathf.Sin(t*Mathf.PI));
                    Segment(v,p,q,s.thickness*(1-t*.8f)*.6f,s.glowRadius*.5f,s.color,s.coreColor,flicker*(1-t*.8f));p=q;
                }
            }
        }
    }
}
