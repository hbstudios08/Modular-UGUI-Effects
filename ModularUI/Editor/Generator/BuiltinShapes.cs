using UnityEngine;
namespace ModularUISprites
{
    public class RoundedRectangle : ISpriteShape
    {
        public string Name => "Rounded Rectangle";
        public float Distance(Vector2 p,Vector2 h,SpriteRecipe r)
        {
            float rad=Mathf.Clamp(r.cornerRadius,0,Mathf.Min(h.x,h.y));
            Vector2 q=SpriteMath.Abs(p)-h+Vector2.one*rad;
            return new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-rad;
        }
    }
    public class Ellipse : ISpriteShape
    {
        public string Name => "Ellipse";
        public float Distance(Vector2 p,Vector2 h,SpriteRecipe r)
        {
            float k0=new Vector2(p.x/h.x,p.y/h.y).magnitude;
            float k1=new Vector2(p.x/(h.x*h.x),p.y/(h.y*h.y)).magnitude;
            return k1<.000001f?-Mathf.Min(h.x,h.y):k0*(k0-1)/k1;
        }
    }
    public abstract class PolygonShape : ISpriteShape
    {
        public abstract string Name {get;}
        protected abstract Vector2[] Points {get;}
        public float Distance(Vector2 p,Vector2 h,SpriteRecipe r) => SpriteMath.Polygon(new Vector2(p.x/h.x,p.y/h.y),Points)*Mathf.Min(h.x,h.y);
    }
    public class Diamond : PolygonShape { public override string Name=>"Diamond"; static readonly Vector2[] pts={Vector2.up,Vector2.right,Vector2.down,Vector2.left}; protected override Vector2[] Points=>pts; }
    public class Triangle : PolygonShape { public override string Name=>"Triangle"; static readonly Vector2[] pts={Vector2.up,new Vector2(1,-1),new Vector2(-1,-1)}; protected override Vector2[] Points=>pts; }
    public class Hexagon : PolygonShape { public override string Name=>"Hexagon"; static readonly Vector2[] pts={new Vector2(-.5f,1),new Vector2(.5f,1),Vector2.right,new Vector2(.5f,-1),new Vector2(-.5f,-1),Vector2.left}; protected override Vector2[] Points=>pts; }
    public class Star : ISpriteShape
    {
        public string Name=>"Star";
        public float Distance(Vector2 p,Vector2 h,SpriteRecipe r)
        {
            Vector2 q=new Vector2(p.x/h.x,p.y/h.y); float a=Mathf.Atan2(q.y,q.x)-Mathf.PI*.5f;
            float sector=Mathf.PI*2/5, t=Mathf.Abs(Mathf.Repeat(a+sector*.5f,sector)-sector*.5f);
            float inner=Mathf.Clamp(r.shapeParameter,.1f,.95f);
            Vector2 tip=Vector2.right, valley=new Vector2(Mathf.Cos(sector*.5f),Mathf.Sin(sector*.5f))*inner;
            Vector2 v=new Vector2(Mathf.Cos(t),Mathf.Sin(t))*q.magnitude, e=valley-tip;
            float d=(v-tip-e*Mathf.Clamp01(Vector2.Dot(v-tip,e)/e.sqrMagnitude)).magnitude;
            float cross=e.x*(v.y-tip.y)-e.y*(v.x-tip.x);
            return d*(cross>0?-1:1)*Mathf.Min(h.x,h.y);
        }
    }
    public class Spark : ISpriteShape
    {
        public string Name=>"Spark";
        public float Distance(Vector2 p,Vector2 h,SpriteRecipe r)
        { Vector2 q=SpriteMath.Abs(new Vector2(p.x/h.x,p.y/h.y)); return (Mathf.Sqrt(q.x)+Mathf.Sqrt(q.y)-1)*Mathf.Min(h.x,h.y)*.65f; }
    }
    public class Heart : ISpriteShape
    {
        public string Name=>"Heart";
        public float Distance(Vector2 p,Vector2 h,SpriteRecipe r)
        {
            Vector2 q=new Vector2(Mathf.Abs(p.x/h.x),p.y/h.y+.48f)*.5f;
            float d;
            if(q.y+q.x>1) d=(q-new Vector2(.25f,.75f)).magnitude-.353553f;
            else { Vector2 a=q-new Vector2(0,1), b=q-Vector2.one*Mathf.Max(q.x+q.y,0)*.5f; d=Mathf.Sqrt(Mathf.Min(a.sqrMagnitude,b.sqrMagnitude))*Mathf.Sign(q.x-q.y); }
            return d*2*Mathf.Min(h.x,h.y);
        }
    }
}
