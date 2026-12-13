using System;
using UnityEngine;

namespace ModularUIEffects
{
    public enum BakedGradientMode { Solid, Vertical, Horizontal, Angled, Metallic }
    public enum BakedPalette { Custom, Amethyst, Ruby, Emerald, Sapphire, Gold, Silver, Bronze }

    [Serializable]
    public sealed class BakedGradient
    {
        public BakedGradientMode mode;
        public Color bottom = Color.white;
        public float angle = 90;
        [Range(0,1)] public float metallicStrength = .65f;
        public bool Metallic => mode == BakedGradientMode.Metallic && metallicStrength > 0;
        public float Position(Vector2 p)
        {
            if(mode == BakedGradientMode.Horizontal) return p.x;
            if(mode == BakedGradientMode.Vertical) return p.y;
            float a=angle*Mathf.Deg2Rad;
            Vector2 d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            return Mathf.Clamp01(.5f+Vector2.Dot(p-new Vector2(.5f,.5f),d)/Mathf.Max(.0001f,Mathf.Abs(d.x)+Mathf.Abs(d.y)));
        }
        public static readonly float[] Stops = { .36f,.48f,.55f,.68f };
        public Color Evaluate(Color top,Vector2 p,bool linear=false)
        {
            if(mode==BakedGradientMode.Solid)return top;
            Color b=linear?bottom.linear:bottom;
            float t=Position(p);
            Color c=Color.Lerp(b,top,t);
            if(Metallic)
            {
                Color a=MetalStop(b,top,0), z=MetalStop(b,top,1);
                float lo=0,hi=1;
                foreach(float s in Stops){if(t<=s){hi=s;z=MetalStop(b,top,s);break;}lo=s;a=MetalStop(b,top,s);}
                c=Color.Lerp(a,z,Mathf.InverseLerp(lo,hi,t));
            }
            c.a=top.a;return c;
        }
        Color MetalStop(Color b,Color top,float t)
        {
            Color c=Color.Lerp(b,top,t);
            if(t==.48f)c=Color.Lerp(c,c*.62f,metallicStrength);
            if(t==.55f)c=Color.Lerp(c,Color.white,metallicStrength*.55f);
            return c;
        }
        public static void ApplyPalette(BakedPalette p,BakedGradient fill,BakedGradient border,out Color top,out Color edge)
        {
            string a="FFFFFF",b="AAAAAA",c="E5BB65",d="80501C";
            switch(p){
                case BakedPalette.Amethyst:a="9865C1";b="35154F";break;
                case BakedPalette.Ruby:a="BD2167";b="65002C";break;
                case BakedPalette.Emerald:a="479B68";b="153D29";break;
                case BakedPalette.Sapphire:a="477DBB";b="163858";break;
                case BakedPalette.Gold:a="FFE29A";b="A46E20";break;
                case BakedPalette.Silver:a="F0F5FF";b="79889B";c="EDF2FF";d="647287";break;
                case BakedPalette.Bronze:a="E5AB79";b="794326";c="F3C191";d="74401F";break;
            }
            top=Hex(a);edge=Hex(c);fill.bottom=Hex(b);border.bottom=Hex(d);
            fill.mode=BakedGradientMode.Vertical;fill.angle=90;fill.metallicStrength=.65f;border.mode=BakedGradientMode.Metallic; border.angle=90;border.metallicStrength=.65f;
        }
        static Color Hex(string s){ColorUtility.TryParseHtmlString("#"+s,out Color c);return c;}
    }
}
