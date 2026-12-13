using System;
using UnityEngine;

namespace ModularUIEffects
{
    public enum BakedBorderPreset { Custom, Default, Solid, Metallic, Gold, Silver, Bronze }

    [Serializable]
    public sealed class BakedBorderData
    {
        public Color color = Color.white;
        public BakedGradient gradient = new BakedGradient();
        public float strength = 1, brightness = 1;

        public static BakedBorderData Capture(Color color, BakedGradient gradient, float strength, float brightness)
        {
            return new BakedBorderData { color = color, gradient = Copy(gradient), strength = strength, brightness = brightness };
        }

        static BakedGradient Copy(BakedGradient source)
        {
            return source == null ? new BakedGradient() : new BakedGradient { mode = source.mode, bottom = source.bottom, angle = source.angle, metallicStrength = source.metallicStrength };
        }

        public static BakedBorderData FromStyle(UIBakedSprite.StyleData style) => Capture(style.border, style.borderGradient, Mathf.Clamp01(style.borderStrength), Mathf.Clamp(style.borderBrightness, 0, 2));

        public static BakedBorderData PaletteDefault(BakedPalette palette)
        {
            var result = new BakedBorderData();
            if (palette != BakedPalette.Custom)
                BakedGradient.ApplyPalette(palette, new BakedGradient(), result.gradient, out _, out result.color);
            return result;
        }

        public BakedBorderData Resolve(BakedBorderPreset preset)
        {
            var result = Capture(color, gradient, strength, brightness);
            switch (preset)
            {
                case BakedBorderPreset.Solid: result.gradient.mode = BakedGradientMode.Solid; break;
                case BakedBorderPreset.Metallic: result.gradient.mode = BakedGradientMode.Metallic; result.gradient.metallicStrength = .65f; break;
                case BakedBorderPreset.Gold: result = PaletteDefault(BakedPalette.Gold); break;
                case BakedBorderPreset.Silver: result = PaletteDefault(BakedPalette.Silver); break;
                case BakedBorderPreset.Bronze: result = PaletteDefault(BakedPalette.Bronze); break;
            }
            return result;
        }

        public BakedBorderPreset Identify(BakedBorderData actual)
        {
            string json = JsonUtility.ToJson(actual);
            foreach (BakedBorderPreset preset in Enum.GetValues(typeof(BakedBorderPreset)))
                if (preset != BakedBorderPreset.Custom && JsonUtility.ToJson(Resolve(preset)) == json) return preset;
            return BakedBorderPreset.Custom;
        }
    }
}
