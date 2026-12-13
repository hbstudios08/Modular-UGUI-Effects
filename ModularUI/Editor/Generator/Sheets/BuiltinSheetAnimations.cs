using UnityEditor;
using UnityEngine;

namespace ModularUISprites
{
    public sealed class PulseAnimation : ISpriteSheetAnimation, ISpriteSheetAnimationGUI
    {
        public string Name=>"Pulse";
        public void Evaluate(float t,SpriteSheetSettings s,ref SpriteFrameTransform f){float k=SpriteSheetModules.Ping(t);f.scale=Mathf.Lerp(s.maxScale,s.minScale,k);f.opacity=Mathf.Lerp(s.maxOpacity,s.minOpacity,k);}
        public void DrawSettings(SpriteSheetSettings s){SheetAnimationFields.Scale(s);SheetAnimationFields.Opacity(s);}
    }
    public sealed class RotationAnimation : ISpriteSheetAnimation, ISpriteSheetAnimationGUI
    {
        public string Name=>"Rotation";
        public void Evaluate(float t,SpriteSheetSettings s,ref SpriteFrameTransform f){f.angle=s.degrees*t;f.scale=s.maxScale;}
        public void DrawSettings(SpriteSheetSettings s){s.degrees=EditorGUILayout.FloatField("Total degrees",s.degrees);s.maxScale=EditorGUILayout.Slider("Scale",s.maxScale,.05f,2);}
    }
    public sealed class ScaleAnimation : ISpriteSheetAnimation, ISpriteSheetAnimationGUI
    {
        public string Name=>"Scale";
        public void Evaluate(float t,SpriteSheetSettings s,ref SpriteFrameTransform f){f.scale=Mathf.Lerp(s.minScale,s.maxScale,SpriteSheetModules.Amount(t,s.loop));}
        public void DrawSettings(SpriteSheetSettings s)=>SheetAnimationFields.Scale(s);
    }
    public sealed class FadeAnimation : ISpriteSheetAnimation, ISpriteSheetAnimationGUI
    {
        public string Name=>"Fade";
        public void Evaluate(float t,SpriteSheetSettings s,ref SpriteFrameTransform f){f.opacity=Mathf.Lerp(s.maxOpacity,s.minOpacity,SpriteSheetModules.Amount(t,s.loop));}
        public void DrawSettings(SpriteSheetSettings s)=>SheetAnimationFields.Opacity(s);
    }
    public sealed class ShineAnimation : ISpriteSheetAnimation, ISpriteSheetAnimationGUI
    {
        public string Name=>"Shine";
        public void Evaluate(float t,SpriteSheetSettings s,ref SpriteFrameTransform f){f.shinePosition=Mathf.Lerp(-.8f,.8f,t);f.shineWidth=s.shineWidth;f.shineIntensity=s.shineIntensity;f.shineColor=s.shineColor;}
        public void DrawSettings(SpriteSheetSettings s){s.shineWidth=EditorGUILayout.Slider("Band width",s.shineWidth,.01f,.5f);s.shineIntensity=EditorGUILayout.Slider("Intensity",s.shineIntensity,0,2);s.shineColor=EditorGUILayout.ColorField("Shine color",s.shineColor);}
    }
    public sealed class BurstAnimation : ISpriteSheetAnimation, ISpriteSheetAnimationGUI
    {
        public string Name=>"Burst (scale/fade)";
        public void Evaluate(float t,SpriteSheetSettings s,ref SpriteFrameTransform f){f.scale=Mathf.Lerp(s.minScale,s.maxScale,Mathf.Sqrt(Mathf.Clamp01(t)));f.opacity=Mathf.Lerp(s.maxOpacity,s.minOpacity,t);f.angle=s.degrees*t;}
        public void DrawSettings(SpriteSheetSettings s){SheetAnimationFields.Scale(s);SheetAnimationFields.Opacity(s);s.degrees=EditorGUILayout.FloatField("Total degrees",s.degrees);}
    }
    public sealed class ColorTransitionAnimation : ISpriteSheetAnimation, ISpriteSheetAnimationGUI
    {
        public string Name=>"Color Transition";
        public void Evaluate(float t,SpriteSheetSettings s,ref SpriteFrameTransform f){f.tint=Color.Lerp(s.startTint,s.endTint,SpriteSheetModules.Amount(t,s.loop));}
        public void DrawSettings(SpriteSheetSettings s){s.startTint=EditorGUILayout.ColorField("Start tint",s.startTint);s.endTint=EditorGUILayout.ColorField("End tint",s.endTint);}
    }
    public sealed class CurvesAnimation : ISpriteSheetAnimation, ISpriteSheetAnimationGUI
    {
        public string Name=>"Custom Curves";
        public void Evaluate(float t,SpriteSheetSettings s,ref SpriteFrameTransform f){f.scale=s.scaleCurve!=null?s.scaleCurve.Evaluate(t):1;f.angle=s.angleCurve!=null?s.angleCurve.Evaluate(t):0;f.opacity=s.opacityCurve!=null?s.opacityCurve.Evaluate(t):1;f.tint=Color.Lerp(s.startTint,s.endTint,t);}
        public void DrawSettings(SpriteSheetSettings s){s.scaleCurve=EditorGUILayout.CurveField("Scale",s.scaleCurve??AnimationCurve.Linear(0,1,1,1));s.angleCurve=EditorGUILayout.CurveField("Angle",s.angleCurve??AnimationCurve.Linear(0,0,1,0));s.opacityCurve=EditorGUILayout.CurveField("Opacity",s.opacityCurve??AnimationCurve.Linear(0,1,1,1));s.startTint=EditorGUILayout.ColorField("Start tint",s.startTint);s.endTint=EditorGUILayout.ColorField("End tint",s.endTint);}
    }
    static class SheetAnimationFields
    {
        public static void Scale(SpriteSheetSettings s){s.minScale=EditorGUILayout.Slider("Minimum scale",s.minScale,.05f,2);s.maxScale=EditorGUILayout.Slider("Maximum scale",s.maxScale,.05f,2);}
        public static void Opacity(SpriteSheetSettings s){s.minOpacity=EditorGUILayout.Slider("Minimum opacity",s.minOpacity,0,1);s.maxOpacity=EditorGUILayout.Slider("Maximum opacity",s.maxOpacity,0,1);}
    }
}
