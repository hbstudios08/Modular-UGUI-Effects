using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    [InitializeOnLoad]
    internal static class EditorPaletteSelector
    {
        static EditorPaletteSelector(){EditorApplication.projectChanged+=DesignerPaletteSelector.RefreshCatalog;}
        public static void Draw(string label,ref BakedPalette palette,ref ModularUIColorPalette custom,bool editColors=true)
            =>DesignerPaletteSelector.Draw(label,ref palette,ref custom,(l,i,options)=>DesignerDropdown.Popup(l,i,options),(l,c)=>EditorGUILayout.ColorField(l,c),ModularUIThemeGenerator.Open,editColors);
    }
}
