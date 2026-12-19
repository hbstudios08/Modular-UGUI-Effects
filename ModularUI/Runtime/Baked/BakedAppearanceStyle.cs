using UnityEngine;

namespace ModularUIEffects
{
    /// <summary>Palette-independent appearances for compatible RGB masks. Zero preserves legacy style JSON.</summary>
    public enum BakedAppearanceStyle
    {
        Custom, Flat, VerticalGradient, HorizontalGradient, DiagonalGradient,
        Metallic, SoftBevel, DeepBevel, SolidBorder, GradientBorder,
        MetallicBorder, Framed, Glossy
    }

    public static class BakedAppearance
    {
        public static string Label(BakedAppearanceStyle style)
        {
            switch(style)
            {
                case BakedAppearanceStyle.VerticalGradient: return "Vertical Gradient";
                case BakedAppearanceStyle.HorizontalGradient: return "Horizontal Gradient";
                case BakedAppearanceStyle.DiagonalGradient: return "Diagonal Gradient";
                case BakedAppearanceStyle.SoftBevel: return "Soft Bevel";
                case BakedAppearanceStyle.DeepBevel: return "Deep Bevel";
                case BakedAppearanceStyle.SolidBorder: return "Solid Border";
                case BakedAppearanceStyle.GradientBorder: return "Gradient Border";
                case BakedAppearanceStyle.MetallicBorder: return "Metallic Border";
                default: return style.ToString();
            }
        }

        public static bool NeedsBorder(BakedAppearanceStyle style) =>
            style==BakedAppearanceStyle.SolidBorder || style==BakedAppearanceStyle.GradientBorder ||
            style==BakedAppearanceStyle.MetallicBorder || style==BakedAppearanceStyle.Framed;
        public static bool NeedsBevel(BakedAppearanceStyle style) =>
            style==BakedAppearanceStyle.SoftBevel || style==BakedAppearanceStyle.DeepBevel || style==BakedAppearanceStyle.Framed;

        static void SetGradient(BakedGradient gradient, Color top, BakedGradientMode mode, float angle=90)
        {
            // Keep the second palette color. If both colors are effectively equal,
            // create a useful darker endpoint without changing its alpha.
            if(mode!=BakedGradientMode.Solid &&
               Mathf.Abs(top.r-gradient.bottom.r)+Mathf.Abs(top.g-gradient.bottom.g)+Mathf.Abs(top.b-gradient.bottom.b)<.001f)
            {
                float opacity=gradient.bottom.a;
                var bottom=Color.Lerp(top,Color.black,.36f);bottom.a=opacity;gradient.bottom=bottom;
            }
            gradient.mode=mode;gradient.angle=angle;
            if(mode==BakedGradientMode.Metallic)gradient.metallicStrength=.65f;
        }

        // Mutates only appearance, never shape, sources, layout or palette identity.
        public static void Apply(UIBakedSprite.StyleData data, BakedAppearanceStyle style)
        {
            if(data==null || style==BakedAppearanceStyle.Custom || !System.Enum.IsDefined(typeof(BakedAppearanceStyle),style))return;
            data.appearanceStyle=style;data.outlineOnly=false;
            data.fillGradient=data.fillGradient??new BakedGradient();
            data.borderGradient=data.borderGradient??new BakedGradient();
            data.shine=data.shine??new BakedShine();
            var fill=BakedGradientMode.Solid;var edge=BakedGradientMode.Solid;float angle=90;
            data.bevelLighting=NeedsBevel(style);data.highlight=0;data.shadow=1;data.contrast=1;data.adaptive=true;
            data.borderEnabled=NeedsBorder(style);
            if(data.borderEnabled&&data.borderStrength<=0)data.borderStrength=1;
            data.shine.enabled=false;
            switch(style)
            {
                case BakedAppearanceStyle.VerticalGradient: fill=BakedGradientMode.Vertical;break;
                case BakedAppearanceStyle.HorizontalGradient: fill=BakedGradientMode.Horizontal;break;
                case BakedAppearanceStyle.DiagonalGradient: fill=BakedGradientMode.Angled;angle=45;break;
                case BakedAppearanceStyle.Metallic: fill=BakedGradientMode.Metallic;break;
                case BakedAppearanceStyle.SoftBevel: fill=BakedGradientMode.Vertical;data.highlight=.35f;data.shadow=.55f;break;
                case BakedAppearanceStyle.DeepBevel: fill=BakedGradientMode.Vertical;data.highlight=.8f;data.shadow=1;data.contrast=1.25f;break;
                case BakedAppearanceStyle.GradientBorder: fill=BakedGradientMode.Vertical;edge=BakedGradientMode.Vertical;break;
                case BakedAppearanceStyle.MetallicBorder: edge=BakedGradientMode.Metallic;break;
                case BakedAppearanceStyle.Framed: fill=BakedGradientMode.Vertical;edge=BakedGradientMode.Metallic;data.highlight=.55f;data.shadow=.75f;break;
                case BakedAppearanceStyle.Glossy: fill=BakedGradientMode.Metallic;data.shine.Apply(BakedShinePreset.Soft);break;
            }
            SetGradient(data.fillGradient,data.fill,fill,angle);
            SetGradient(data.borderGradient,data.border,edge);
        }
    }
}
