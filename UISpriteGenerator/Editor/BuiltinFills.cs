using UnityEngine;
namespace ModularUISprites
{
    public class SolidFill : ISpriteFill { public string Name=>"Solid"; public Color Sample(Vector2 uv,SpriteRecipe r,bool border)=>border?r.borderColor:r.color; }
    public class LinearFill : ISpriteFill
    {
        public string Name=>"Vertical Gradient";
        public Color Sample(Vector2 uv,SpriteRecipe r,bool border)
        { float a=r.angle*Mathf.Deg2Rad; float t=.5f+Vector2.Dot(uv-Vector2.one*.5f,new Vector2(Mathf.Sin(a),Mathf.Cos(a))); return Color.Lerp(r.bottom,r.top,t); }
    }
    public class RadialFill : ISpriteFill { public string Name=>"Radial Gradient"; public Color Sample(Vector2 uv,SpriteRecipe r,bool border)=>Color.Lerp(r.top,r.bottom,(uv-Vector2.one*.5f).magnitude*2); }
    public class MetallicFill : ISpriteFill
    {
        public string Name=>"Metallic";
        public Color Sample(Vector2 uv,SpriteRecipe r,bool border)
        {
            float a=r.angle*Mathf.Deg2Rad,t=Mathf.Clamp01(.5f+Vector2.Dot(uv-Vector2.one*.5f,new Vector2(Mathf.Sin(a),Mathf.Cos(a))));
            float p=Mathf.Clamp(r.reflection,.05f,.9f), e=Mathf.Min(.99f,p+Mathf.Max(.001f,r.reflectionWidth));
            if(t<p)return Color.Lerp(r.metalBottom,r.metalHighlight,t/p);
            if(t<e)return Color.Lerp(r.metalHighlight,r.metalDark,(t-p)/(e-p));
            return Color.Lerp(r.metalDark,r.metalTop,(t-e)/(1-e));
        }
    }
}
