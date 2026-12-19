using System;
using System.Linq;
using UnityEngine;

namespace ModularUIEffects
{
    public enum ModularPaletteRole { Panel, Input, Button }
    public enum ModularPaletteStyle { Flat, Soft, Metallic, Outline }
    public enum ModularPaletteHarmony { Analogous, Complementary, Triadic, Monochromatic, Tetradic }

    [Serializable]
    public sealed class ModularUIColorPalette
    {
        public string name = "CustomPalette";
        public Color background = new Color(.14f,.08f,.20f,1), surface = new Color(.34f,.20f,.47f,1), primary = new Color(.70f,.54f,.85f,1), accent = new Color(.91f,.76f,.44f,1);
        public ModularPaletteStyle style = ModularPaletteStyle.Soft;
        public Color[] Colors() => new[]{background,surface,primary,accent};
        public void SetColors(Color[] c) { background=Opaque(c[0]);surface=Opaque(c[1]);primary=Opaque(c[2]);accent=Opaque(c[3]); }
        static Color Opaque(Color c) { c.a=1;return c; }
        public ModularUIColorPalette Copy() => JsonUtility.FromJson<ModularUIColorPalette>(JsonUtility.ToJson(this));
        public static TextAsset[] Assets() => Resources.LoadAll<TextAsset>("ModularUI/Palettes").OrderBy(a=>a.name,StringComparer.OrdinalIgnoreCase).ToArray();
        public static ModularUIColorPalette Load(string name)
        {
            if(string.IsNullOrEmpty(name))return null;
            var asset=Assets().FirstOrDefault(a=>a.name==name);if(!asset)return null;
            try {var p=JsonUtility.FromJson<ModularUIColorPalette>(asset.text);if(p!=null)p.name=asset.name;return p;}catch(ArgumentException){return null;}
        }
        public static Color[] Generate(ModularPaletteHarmony harmony, Color[] current, bool[] locked, System.Random random)
        {
            float h=(float)random.NextDouble();
            float[] offsets;
            switch(harmony)
            {
                case ModularPaletteHarmony.Complementary: offsets=new[]{0f,0f,0f,.5f};break;
                case ModularPaletteHarmony.Triadic: offsets=new[]{0f,0f,1f/3,2f/3};break;
                case ModularPaletteHarmony.Monochromatic: offsets=new[]{0f,0f,0f,0f};break;
                case ModularPaletteHarmony.Tetradic: offsets=new[]{0f,.25f,.5f,.75f};break;
                default: offsets=new[]{-.055f,0f,.055f,.115f};break;
            }
            for(int i=0;i<4;i++)if(locked[i]){Color.RGBToHSV(current[i],out var lh,out _,out _);h=lh-offsets[i];break;}
            float[] sat={.52f,.56f,.56f,.68f}, value={.17f,.40f,.80f,.95f};
            var result=new Color[4];
            for(int i=0;i<4;i++)result[i]=locked[i]?current[i]:Color.HSVToRGB(Mathf.Repeat(h+offsets[i],1),Mathf.Clamp01(sat[i]+((float)random.NextDouble()-.5f)*.24f),Mathf.Clamp01(value[i]+((float)random.NextDouble()-.5f)*.12f));
            return result;
        }
        public UIBakedSprite.StyleData Build(ModularPaletteRole role)
        {
            var top=role==ModularPaletteRole.Panel?surface:role==ModularPaletteRole.Input?background:primary;
            var bottom=Color.Lerp(top,Color.black,role==ModularPaletteRole.Button?.25f:.18f);
            bool flat=style==ModularPaletteStyle.Flat||style==ModularPaletteStyle.Outline;
            var s=new UIBakedSprite.StyleData {fill=Opaque(top),border=Opaque(accent),highlightColor=Color.white,highlight=flat?0:role==ModularPaletteRole.Button?.25f:.14f,shadow=flat?0:.35f,adaptive=true,bevelLighting=!flat,borderEnabled=style!=ModularPaletteStyle.Flat,borderStrength=1};
            s.fillGradient.mode=flat||role==ModularPaletteRole.Input?BakedGradientMode.Solid:BakedGradientMode.Vertical;s.fillGradient.bottom=Opaque(bottom);
            s.borderGradient.mode=style==ModularPaletteStyle.Metallic?BakedGradientMode.Metallic:BakedGradientMode.Solid;s.borderGradient.bottom=Opaque(Color.Lerp(accent,Color.black,.35f));
            if(role==ModularPaletteRole.Input)
            {
                s.bevelLighting=false;s.highlight=0;s.shadow=0;
                s.border=Opaque(Color.Lerp(surface,accent,.45f));
                s.borderGradient.mode=BakedGradientMode.Solid;
                s.borderGradient.bottom=s.border;
                s.fillGradient.mode=flat?BakedGradientMode.Solid:BakedGradientMode.Vertical;
                s.fillGradient.bottom=Opaque(Color.Lerp(background,surface,.22f));
            }
            else if(role==ModularPaletteRole.Panel)
            {
                s.highlight=flat?0:.14f;s.shadow=flat?0:.45f;
            }
            s.shine.enabled=false;return s;
        }
        public string StyleJson(ModularPaletteRole role)
        {
            var data=Build(role);data.generatedPalette=name;
            return ModularPresetLibrary.WithPalette(JsonUtility.ToJson(data),BakedPalette.Custom);
        }
        public string StyleName(ModularPaletteRole role)=>name+" "+role;
        public static float Contrast(Color a,Color b)
        {
            var x=a.linear;var y=b.linear;float l=.2126f*x.r+.7152f*x.g+.0722f*x.b,m=.2126f*y.r+.7152f*y.g+.0722f*y.b;
            return (Mathf.Max(l,m)+.05f)/(Mathf.Min(l,m)+.05f);
        }
        public Color TextColor(ModularPaletteRole role)
        {
            var s=Build(role);var b=s.fillGradient.mode==BakedGradientMode.Solid?s.fill:s.fillGradient.bottom;
            float white=Mathf.Min(Contrast(Color.white,s.fill),Contrast(Color.white,b)),black=Mathf.Min(Contrast(Color.black,s.fill),Contrast(Color.black,b));
            return white>=black?Color.white:Color.black;
        }
    }
}
