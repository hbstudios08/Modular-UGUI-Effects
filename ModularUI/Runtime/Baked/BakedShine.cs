using System;
using UnityEngine;

namespace ModularUIEffects
{
    public enum BakedShinePreset { Custom, Soft, MetallicSweep, GoldReflection, BorderShine, Reward, SlowPremium, FastSweep }
    public enum BakedShineRegion { EntireSprite, Fill, Border, Highlights }
    [Serializable]
    public sealed class BakedShine
    {
        public bool enabled;
        public BakedShinePreset preset;
        [SerializeField, HideInInspector] BakedShinePreset appliedPreset;
        public BakedShineRegion region;
        [Range(0,1)] public float intensity=.35f;
        [Range(.03f,.5f)] public float width=.18f;
        [Range(0,360)] public float angle=25;
        [Range(.25f,4)] public float duration=1.2f;
        [Range(.5f,12)] public float interval=6;
        public void SyncPreset(){if(preset!=appliedPreset)Apply(preset);}
        public void Apply(BakedShinePreset value)
        {
            preset=appliedPreset=value;if(value==BakedShinePreset.Custom)return;
            enabled=true;region=BakedShineRegion.EntireSprite;angle=25;width=.18f;duration=1.2f;interval=6;intensity=.35f;
            switch(value){case BakedShinePreset.MetallicSweep:intensity=.55f;width=.12f;interval=4;break;case BakedShinePreset.GoldReflection:intensity=.65f;region=BakedShineRegion.Highlights;break;case BakedShinePreset.BorderShine:region=BakedShineRegion.Border;intensity=.65f;break;case BakedShinePreset.Reward:duration=.8f;interval=3;intensity=.7f;break;case BakedShinePreset.SlowPremium:duration=2;interval=8;width=.25f;break;case BakedShinePreset.FastSweep:duration=.5f;interval=3;width=.1f;break;}
        }
        static int Q(float v,float lo,float hi)=>Mathf.Clamp(Mathf.RoundToInt(Mathf.InverseLerp(lo,hi,v)*31),0,31);
        public static float PackBorder(float brightness,float strength)=>Mathf.RoundToInt(Mathf.Clamp(brightness,0,2)*511.5f)+1024*Mathf.RoundToInt(Mathf.Clamp01(strength)*255);
        public float Pack(){if(!enabled)return 0;return Q(intensity,0,1)+32*Q(width,.03f,.5f)+1024*Q(duration,.25f,4)+32768*Q(interval,.5f,12)+1048576*(int)region;}
        public float Position(Vector2 pos){float a=angle*Mathf.Deg2Rad;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));return .5f+Vector2.Dot(pos-new Vector2(.5f,.5f),d)/Mathf.Max(.0001f,Mathf.Abs(d.x)+Mathf.Abs(d.y));}
        public float Amount(Vector2 pos,Color mask,float time,float border)
        {
            if(!enabled)return 0;float power=Q(intensity,0,1)/31f,w=Mathf.Lerp(.03f,.5f,Q(width,.03f,.5f)/31f),d=Mathf.Lerp(.25f,4,Q(duration,.25f,4)/31f),period=Mathf.Max(d,Mathf.Lerp(.5f,12,Q(interval,.5f,12)/31f));
            float phase=Mathf.Repeat(time,period)/d;if(phase>=1)return 0;float center=Mathf.Lerp(-w,1+w,phase);float k=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Abs(Position(pos)-center)/w));
            float total=mask.r+mask.g+mask.b;float weight=1;if(region==BakedShineRegion.Fill)weight=(mask.r+mask.g*(1-border))/Mathf.Max(.0001f,total);if(region==BakedShineRegion.Border)weight=mask.g*border/Mathf.Max(.0001f,total);if(region==BakedShineRegion.Highlights)weight=mask.b/Mathf.Max(.0001f,total);return power*k*Mathf.Clamp01(weight);
        }
    }
}
