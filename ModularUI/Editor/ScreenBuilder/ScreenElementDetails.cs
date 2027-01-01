using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    // Editor-only detail overrides applied after normal palette/style setup.
    internal static class ScreenElementDetails
    {
        internal static bool HasText(ScreenElementKind k)=>k==ScreenElementKind.Label||k==ScreenElementKind.Title||k==ScreenElementKind.Button||k==ScreenElementKind.Input||k==ScreenElementKind.Password||k==ScreenElementKind.Toggle||k==ScreenElementKind.Dropdown;
        internal static void ReadText(ScreenElement e,Graphic graphic)
        {
            e.EditTypographyAllowed=graphic is TMP_Text;
            if(graphic is TMP_Text tmp)
            {
                var renderer=tmp.GetComponent<UIBakedText>();e.EditUsesBakedText=renderer&&renderer.enabled;
                e.TextFont=tmp.font;e.EditOriginalFont=tmp.font;e.TextSize=tmp.enableAutoSizing?tmp.fontSizeMax:tmp.fontSize;
                e.TextAutoSize=tmp.enableAutoSizing;e.TextColor=tmp.color;
                e.EditDefaultTextSize=e.TextSize;e.EditDefaultTextAutoSize=e.TextAutoSize;
            }
        }
        internal static void ApplyText(TMP_Text text,ScreenElement e)
        {
            if(!text||!(e.CustomFont||e.CustomTextSize||e.CustomTextColor||HasTextPreset(e)))return;
            var baked=text.GetComponent<UIBakedText>();
            Undo.RecordObject(text,"Edit Element Typography");
            if(baked)Undo.RecordObject(baked,"Edit Baked Text");
            if(e.CustomFont)
            {
                var font=e.TextFont?e.TextFont:TMP_Settings.defaultFontAsset;
                if(!font)throw new InvalidOperationException("Choose a TMP Font Asset.");
                if(baked)baked.SetFontAsset(font);
                else {text.font=font;text.fontSharedMaterial=font.material;text.SetAllDirty();}
                if(text.font!=font)throw new InvalidOperationException("TMP rejected the selected font: "+font.name);
            }
            if(e.CustomTextSize)
            {
                float size=Mathf.Clamp(e.TextSize,1,300);
                text.enableAutoSizing=e.TextAutoSize;text.fontSize=size;
                text.fontSizeMin=Mathf.Min(10,size);text.fontSizeMax=size;
            }
            if(HasTextPreset(e))
            {
                // Use the existing baked TMP preset path. Plain/live TMP stays in its current renderer.
                if(baked&&baked.enabled)baked.ApplyPreset(e.TextPreset);
                else text.color=PresetColor(e.TextPreset,text.color);
            }
            if(e.CustomTextColor)
            {
                if(baked)baked.ApplyPreset(UIBakedText.TextPalette.Custom);
                text.color=e.TextColor;
            }
            if(baked)baked.Refresh();
            if(e.CustomFont&&text.isActiveAndEnabled)text.ForceMeshUpdate(true,true);
            EditorUtility.SetDirty(text);PrefabUtility.RecordPrefabInstancePropertyModifications(text);
            if(baked){EditorUtility.SetDirty(baked);PrefabUtility.RecordPrefabInstancePropertyModifications(baked);}
        }
        internal static bool HasTextPreset(ScreenElement e)=>!e.CustomTextColor&&e.TextPreset!=UIBakedText.TextPalette.Custom;
        // The runtime baked palette owns the actual color values.
        internal static Color PresetColor(UIBakedText.TextPalette preset,Color fallback)
            => UIBakedText.PresetFillColor(preset,fallback);
        internal static Color PreviewText(ScreenElement e,Color fallback)
            =>e.CustomTextColor?e.TextColor:HasTextPreset(e)?PresetColor(e.TextPreset,fallback):fallback;
        internal static bool HasColors(ScreenElement e)=>e.CustomFill||e.CustomBottom||e.CustomBorder;
        internal static void ApplyColors(GameObject go,ScreenElement e)
        {
            if(!HasColors(e))return;
            var owner=go.GetComponent<ModularUIImage>();var image=go.GetComponent<Image>();
            if(!owner||!owner.Baked||!image||owner.ActiveMode!=ModularImageMode.Baked)throw new InvalidOperationException("Baked colors are not available for "+go.name);
            var baked=owner.Baked;
            Undo.RecordObjects(new UnityEngine.Object[]{owner,baked,image},"Edit Element Colors");
            if(e.CustomFill)baked.FillColor=e.Fill;
            if(e.CustomBottom){baked.fillGradient.bottom=e.Bottom;if(baked.fillGradient.mode==BakedGradientMode.Solid)baked.fillGradient.mode=BakedGradientMode.Vertical;}
            if(e.CustomBorder)baked.BorderColor=e.Border;
            baked.Refresh();
            foreach(var obj in new UnityEngine.Object[]{owner,baked,image}){EditorUtility.SetDirty(obj);PrefabUtility.RecordPrefabInstancePropertyModifications(obj);}
        }
        internal static Color IconTint(ScreenElement e,Color label)=>e.CustomIconColor?e.IconColor:e.IconPreset==BakedPalette.Custom?label:Color.white;
        internal static void OffsetIcon(Image icon,Vector2 offset)
        {
            if(!icon)return;
            Undo.RecordObject(icon.rectTransform,"Edit Icon Offset");
            icon.rectTransform.anchoredPosition=offset;
            EditorUtility.SetDirty(icon.rectTransform);PrefabUtility.RecordPrefabInstancePropertyModifications(icon.rectTransform);
        }
    }
}
