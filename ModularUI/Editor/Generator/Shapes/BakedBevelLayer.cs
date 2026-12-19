using UnityEngine;
using UnityEditor;
namespace ModularUISprites
{
    public sealed class BakedBevelLayer : ISpriteLayer, ISpriteModuleGUI
    {
        public int Order => 30;
        public void DrawSettings(SpriteRecipe r)
        {
            EditorGUILayout.LabelField("Baked Bevel / Bezel",EditorStyles.boldLabel);
            bool enabled=EditorGUILayout.Toggle("Enabled",r.Get("bevel.enabled")>0);
            r.Set("bevel.enabled",enabled?1:0);
            if(!enabled)return;
            r.Set("bevel.width",EditorGUILayout.Slider("Thickness",r.Get("bevel.width",12),1,64));
            r.Set("bevel.depth",EditorGUILayout.Slider("Depth",r.Get("bevel.depth",.75f),0,1));
            r.Set("bevel.angle",EditorGUILayout.Slider("Light angle",r.Get("bevel.angle",135),0,360));
            r.Set("bevel.metal",EditorGUILayout.Toggle("Metal bezel",r.Get("bevel.metal",1)>0)?1:0);
            r.Set("bevel.double",EditorGUILayout.Toggle("Double bezel",r.Get("bevel.double")>0)?1:0);
            r.Set("bevel.inset",EditorGUILayout.Toggle("Engraved",r.Get("bevel.inset")>0)?1:0);
        }
        public Color Apply(Color below,PixelContext p,SpriteRecipe r)
        {
            if(r.Get("bevel.enabled")<=0 || p.Distance>0 || below.a<=0)return below;
            float width=Mathf.Clamp(r.Get("bevel.width",12),1,64);
            float t=Mathf.Clamp01(-p.Distance/width);
            if(t>=1)return below;
            if(!r.fillEnabled && -p.Distance>r.borderWidth)return below;
            float a=r.Get("bevel.angle",135)*Mathf.Deg2Rad;
            Vector2 l=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            float light=Mathf.Clamp(p.Shape.Distance(p.Position+l,p.Half,r)-p.Shape.Distance(p.Position-l,p.Half,r),-2,2)*.5f;
            if(r.Get("bevel.inset")>0)light=-light;
            float phase=r.Get("bevel.double")>0?Mathf.Repeat(t*2,1):t;
            Color edge=Color.Lerp(r.metalDark,r.metalTop,.5f+.5f*light);
            if(r.Get("bevel.metal",1)>0)edge=Color.Lerp(edge,r.metalHighlight,(1-Mathf.Abs(phase*2-1))*.55f);
            else edge=Color.Lerp(below,light>0?Color.white:Color.black,Mathf.Abs(light));
            Color result=Color.Lerp(below,edge,Mathf.Clamp01(r.Get("bevel.depth",.75f))*(1-Mathf.SmoothStep(.8f,1,t)));
            result.a=below.a;return result;
        }
    }
}
