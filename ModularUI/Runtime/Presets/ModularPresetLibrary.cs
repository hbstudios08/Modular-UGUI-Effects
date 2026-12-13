using System;
using System.Linq;
using UnityEngine;

namespace ModularUIEffects
{
    public static class ModularPresetLibrary
    {
        public static TextAsset LoadTintStyle(string name) => Resources.Load<TextAsset>("ModularUI/TintStyles/" + name);
        public static TextAsset LoadRecipe(string name) => Resources.Load<TextAsset>("ModularUI/Recipes/" + name);
        public static TextAsset[] TintStyles() => Resources.LoadAll<TextAsset>("ModularUI/TintStyles").OrderBy(a => a.name, StringComparer.OrdinalIgnoreCase).ToArray();
        [Serializable] sealed class PaletteMetadata { public string palette; }
        public static BakedPalette StylePalette(string json, string name = null)
        {
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var metadata = JsonUtility.FromJson<PaletteMetadata>(json);
                    if (metadata != null && Enum.TryParse(metadata.palette, true, out BakedPalette value) && Enum.IsDefined(typeof(BakedPalette), value)) return value;
                }
                catch (ArgumentException) { return BakedPalette.Custom; }
            }
            if (!string.IsNullOrEmpty(name))
                foreach (BakedPalette value in Enum.GetValues(typeof(BakedPalette)))
                    if (value != BakedPalette.Custom && name.StartsWith(value.ToString(), StringComparison.OrdinalIgnoreCase)) return value;
            return BakedPalette.Custom;
        }
        public static string WithPalette(string json, BakedPalette palette)
        {
            int end = json.LastIndexOf('}');
            return json.Insert(end, ",\n  \"palette\": \"" + palette + "\"\n");
        }
        public static TextAsset[] TintStyles(BakedPalette palette) => TintStyles().Where(a => StylePalette(a.text, a.name) == palette).ToArray();
        public static TextAsset[] Recipes() => Resources.LoadAll<TextAsset>("ModularUI/Recipes").OrderBy(a => a.name, StringComparer.OrdinalIgnoreCase).ToArray();
        public static bool ApplyTintStyle(UIBakedSprite target, string name)
        {
            var asset = LoadTintStyle(name);
            if (!target || !asset) return false;
            target.ImportStyleJson(asset.text, asset.name);
            return true;
        }
    }
}
