using UnityEngine;
using UnityEditor;
namespace ModularUISprites
{
    public class StripeFill : ISpriteFill, ISpriteModuleGUI
    {
        public string Name=>"Stripes";
        public Color Sample(Vector2 uv,SpriteRecipe r,bool border)
        {
            float frequency=Mathf.Max(1,r.Get("stripes.frequency",8));
            float a=r.Get("stripes.angle",45)*Mathf.Deg2Rad;
            float t=Mathf.Repeat(Vector2.Dot(uv,new Vector2(Mathf.Cos(a),Mathf.Sin(a)))*frequency,1);
            return Color.Lerp(r.bottom,r.top,Mathf.SmoothStep(.0f,1f,Mathf.Clamp01((t-.45f)*10)));
        }
        public void DrawSettings(SpriteRecipe r)
        {
            EditorGUILayout.LabelField("Stripe settings",EditorStyles.boldLabel);
            r.Set("stripes.frequency",EditorGUILayout.Slider("Frequency",r.Get("stripes.frequency",8),1,32));
            r.Set("stripes.angle",EditorGUILayout.Slider("Angle",r.Get("stripes.angle",45),-180,180));
        }
    }
}
