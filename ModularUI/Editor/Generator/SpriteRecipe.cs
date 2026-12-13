using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUISprites
{
    [Serializable]
    public class ModuleValue { public string key; public float value; }

    [Serializable]
    public class SpriteRecipe
    {
        public string name = "GoldButton";
        public int width = 512, height = 192;
        public string shape = "Rounded Rectangle", fill = "Vertical Gradient", borderFill = "Metallic";
        public Color color = new Color(.38f,.08f,.48f), top = new Color(.68f,.25f,.77f), bottom = new Color(.19f,.03f,.28f);
        public Color metalTop = new Color(1,.97f,.74f), metalDark = new Color(.72f,.42f,.02f), metalHighlight = new Color(1,.94f,.55f), metalBottom = new Color(.65f,.37f,0);
        public float reflection = .5f, reflectionWidth = .06f, angle = 0, cornerRadius = 24, padding = 12, borderWidth = 5, feather = 1;
        public bool fillEnabled = true, glowEnabled = false, shadowEnabled = false, nineSlice = true;
        public Color borderColor = new Color(1,.75f,.15f), glowColor = new Color(1,.65f,.05f,.75f), shadowColor = new Color(0,0,0,.5f);
        public float glowRadius = 12, shadowRadius = 8, pixelsPerUnit = 100;
        public Vector2 shadowOffset = new Vector2(0,-5);
        public Vector4 slice = new Vector4(40,40,40,40);
        public float shapeParameter = .45f;
        public string effectJson = "";
        public float effectTime;
        public Vector2 effectLayoutSize;
        public bool neutralEffectBase = true;
        public bool useLegacyBake, autoEffectPadding = true;
        public bool preserveOuterEffectsAtZeroPadding;
        public bool paddingAsShapeInset;
        public string sourceSpriteGuid = "";
        public long sourceSpriteId;
        public int sourceImageType, sourceFillMethod, sourceFillOrigin, previewScalingMode, previewEdgeMode;
        public Color sourceTint = Color.white;
        public bool sourcePreserveAspect, sourceUseSpriteMesh, sourceFillCenter = true, sourceFillClockwise = true;
        public bool previewCachedEdge = true, previewExpand = true, previewVertexGradient = true;
        public float sourcePixelsMultiplier = 1, sourceFillAmount = 1;
        public float previewReferencePPU = 100;
        public Vector2 previewScreenScale = Vector2.one;
        public int supersampling = 2;
        public bool previewHighQuality = true;
        public bool autoSlice = true;
        public string glassBackdropGuid = "";
        public bool allowOmitLiveEffects;
        public List<ModuleValue> moduleValues = new List<ModuleValue>();
        public static SpriteRecipe CreateNeutral() => new SpriteRecipe { name="RoundedRectangle", fill="Solid", borderFill="Solid", color=Color.white, top=Color.white, bottom=Color.white, borderColor=Color.white, borderWidth=0, padding=2, preserveOuterEffectsAtZeroPadding=true };
        public float Get(string key, float fallback = 0)
        {
            if(moduleValues != null) foreach(var v in moduleValues) if(v != null && v.key == key) return v.value;
            return fallback;
        }
        public void Set(string key,float value)
        {
            if(moduleValues == null) moduleValues=new List<ModuleValue>();
            foreach(var v in moduleValues) if(v != null && v.key==key){v.value=value;return;}
            moduleValues.Add(new ModuleValue{key=key,value=value});
        }
    }
}
