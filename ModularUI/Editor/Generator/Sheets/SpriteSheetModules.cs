using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUISprites
{
    [Serializable]
    public sealed class SpriteSheetSettings
    {
        public string animation = "Pulse";
        public int frames = 16, columns = 4, gap = 2, margin = 2;
        public float fps = 12;
        public bool loop = true, autoSlice = true, createAnimationClip = false, clipForUI = true;
        public float minScale = .72f, maxScale = 1f, minOpacity = .25f, maxOpacity = 1f;
        public float degrees = 360f, shineWidth = .12f, shineIntensity = .8f;
        public Color startTint = Color.white, endTint = new Color(1,.6f,.1f,1), shineColor = new Color(1,.95f,.75f,1);
        public AnimationCurve scaleCurve = AnimationCurve.Linear(0,.6f,1,1f);
        public AnimationCurve angleCurve = AnimationCurve.Linear(0,0,1,360);
        public AnimationCurve opacityCurve = AnimationCurve.Linear(0,1,1,0);
        public List<ModuleValue> moduleValues = new List<ModuleValue>();
        public float Get(string key,float fallback=0)
        {
            if(moduleValues!=null)foreach(var v in moduleValues)if(v!=null&&v.key==key)return v.value;
            return fallback;
        }
        public void Set(string key,float value)
        {
            if(moduleValues==null)moduleValues=new List<ModuleValue>();
            foreach(var v in moduleValues)if(v!=null&&v.key==key){v.value=value;return;}
            moduleValues.Add(new ModuleValue{key=key,value=value});
        }
    }

    [Serializable]
    public sealed class SpriteSheetProject
    {
        public SpriteRecipe recipe = new SpriteRecipe();
        public SpriteSheetSettings sheet = new SpriteSheetSettings();
    }

    public struct SpriteFrameTransform
    {
        public float scale, angle, opacity, shinePosition, shineWidth, shineIntensity;
        public Color tint, shineColor;
        public static SpriteFrameTransform Identity => new SpriteFrameTransform{scale=1,opacity=1,tint=Color.white,shineColor=Color.white};
    }

    public interface ISpriteSheetAnimation
    {
        string Name { get; }
        void Evaluate(float phase,SpriteSheetSettings settings,ref SpriteFrameTransform frame);
    }

    public interface ISpriteSheetAnimationGUI { void DrawSettings(SpriteSheetSettings settings); }

    public static class SpriteSheetModules
    {
        public static readonly ISpriteSheetAnimation[] Animations = Discover();
        static ISpriteSheetAnimation[] Discover()
        {
            var list=new List<ISpriteSheetAnimation>();
            foreach(var t in TypeCache.GetTypesDerivedFrom<ISpriteSheetAnimation>())
            {
                if(t.IsAbstract||t.IsInterface||t.ContainsGenericParameters||t.GetConstructor(Type.EmptyTypes)==null)continue;
                try{list.Add((ISpriteSheetAnimation)Activator.CreateInstance(t));}catch(Exception e){Debug.LogException(e);}
            }
            return list.OrderBy(x=>x.Name).ToArray();
        }
        public static ISpriteSheetAnimation Get(string name)=>Animations.FirstOrDefault(x=>x.Name==name)??Animations.First(x=>x.Name=="Pulse");
        public static float Ping(float t)=>.5f-.5f*Mathf.Cos(t*Mathf.PI*2);
        public static float Amount(float t,bool loop)=>loop?Ping(t):t;
    }
}
