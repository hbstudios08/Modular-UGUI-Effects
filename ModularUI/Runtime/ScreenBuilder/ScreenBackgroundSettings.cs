using System;
using UnityEngine;

namespace ModularUIEffects
{
    // Zero preserves untouched version-1 layouts and their authored background elements.
    public enum ScreenBackgroundMode { PreserveExisting, Transparent, SolidColor, Gradient, CustomSprite, Palette, SharedBackground }
    public enum ScreenBackgroundDirection { Vertical, Horizontal }
    public enum ScreenBackgroundSpriteFit { Stretch, Fit }

    [Serializable]
    public sealed class ScreenBackgroundSettings
    {
        public ScreenBackgroundMode Mode;
        public Color Color=new Color(.12f,.10f,.18f,1),EndColor=new Color(.025f,.025f,.05f,1);
        public Color SpriteTint=UnityEngine.Color.white;
        public float Opacity=1;
        public BakedPalette Palette=BakedPalette.Amethyst;
        public ModularUIColorPalette CustomPalette;
        public ScreenBackgroundDirection Direction;
        public ScreenBackgroundSpriteFit SpriteFit;
        public int SpriteIndex=-1;
        public ScreenBackgroundSettings Copy(){var copy=(ScreenBackgroundSettings)MemberwiseClone();copy.CustomPalette=CustomPalette?.Copy();return copy;}
        public bool OverridesLegacy=>Mode!=ScreenBackgroundMode.PreserveExisting;
        public bool HasVisual=>Mode==ScreenBackgroundMode.SolidColor||Mode==ScreenBackgroundMode.Gradient||Mode==ScreenBackgroundMode.CustomSprite||Mode==ScreenBackgroundMode.Palette;
        static bool Unit(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v)&&v>=0&&v<=1;
        static bool ValidColor(Color c)=>Unit(c.r)&&Unit(c.g)&&Unit(c.b)&&Unit(c.a);
        public bool Valid=>Enum.IsDefined(typeof(ScreenBackgroundMode),Mode)&&Enum.IsDefined(typeof(ScreenBackgroundDirection),Direction)&&Enum.IsDefined(typeof(ScreenBackgroundSpriteFit),SpriteFit)&&Enum.IsDefined(typeof(BakedPalette),Palette)&&Unit(Opacity)&&ValidColor(Color)&&ValidColor(EndColor)&&ValidColor(SpriteTint)&&DesignerPaletteSelector.Valid(CustomPalette);
        public void Colors(out Color first,out Color second)
        {
            first=Mode==ScreenBackgroundMode.CustomSprite?SpriteTint:Color;second=Mode==ScreenBackgroundMode.Gradient?EndColor:first;
            if(Mode==ScreenBackgroundMode.Palette&&Palette==BakedPalette.Custom&&CustomPalette!=null)
            {first=CustomPalette.background;second=CustomPalette.surface;}
            else if(Mode==ScreenBackgroundMode.Palette)
            {
                var g=new BakedGradient();
                BakedGradient.ApplyPalette(Palette,g,new BakedGradient(),out first,out var border);
                second=g.bottom;
            }
            first.a*=Opacity;second.a*=Opacity;
        }
    }
}
