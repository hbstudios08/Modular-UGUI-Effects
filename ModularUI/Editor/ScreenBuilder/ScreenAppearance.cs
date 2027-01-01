using System;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System.Collections.Generic;

namespace ModularUIEffects
{
    internal enum ScreenShape { Default, Rectangle, RoundedRectangle, Pill, Circle }
    internal enum ScreenFinish { Default, Flat, VerticalGradient, HorizontalGradient, DiagonalGradient, Metallic, SoftBevel, DeepBevel, SolidBorder, GradientBorder, MetallicBorder, Framed, Glossy, Outline }
    internal static class ScreenAppearance
    {
        public static void AssignNewPalettes(ScreenLayout layout,BakedPalette palette,bool project,ModularUIColorPalette custom=null)
        {
            if(layout==null)return;
            foreach(var e in layout.Elements)
                if(string.IsNullOrEmpty(e.EditId)&&!e.PaletteAssigned)
                {e.PaletteAssigned=true;e.Palette=palette;e.UseProjectPalette=project;e.CustomPalette=custom?.Copy();}
        }
        public static BakedPalette PaletteFor(ScreenElement e,BakedPalette fallback)
        {
            var p=e.PaletteAssigned?e.Palette:fallback;return p==BakedPalette.Custom?BakedPalette.Amethyst:p;
        }
        public static ModularUIColorPalette GeneratedFor(ScreenElement e,ModularUIColorPalette project)
            =>e.PaletteAssigned&&e.UseProjectPalette?project:e.Palette==BakedPalette.Custom?e.CustomPalette:null;
        public static bool UsesProjectPalette(ScreenElement e,bool fallback)=>e.PaletteAssigned?e.UseProjectPalette:fallback;
        public static ModularPaletteRole PaletteRole(ScreenElementKind kind)
            =>kind==ScreenElementKind.Button?ModularPaletteRole.Button:kind==ScreenElementKind.Input||kind==ScreenElementKind.Password?ModularPaletteRole.Input:ModularPaletteRole.Panel;
        public static bool Supports(ScreenElementKind kind) => kind==ScreenElementKind.Button || kind==ScreenElementKind.Panel || kind==ScreenElementKind.Background || kind==ScreenElementKind.Image || kind==ScreenElementKind.Input || kind==ScreenElementKind.Password;
        public static ScreenShape ResolvedShape(ScreenElement e,ScreenShape global)
        {
            if(e.Shape!=ScreenShape.Default)return e.Shape;
            if(global!=ScreenShape.Default && e.Kind!=ScreenElementKind.Background)return global;
            return e.Kind==ScreenElementKind.Background||e.Kind==ScreenElementKind.Image?ScreenShape.Rectangle:ScreenShape.RoundedRectangle;
        }
        public static ScreenFinish ResolvedFinish(ScreenElement e,ScreenFinish global)=>e.Finish!=ScreenFinish.Default?e.Finish:global;
        public static string Mask(ScreenShape shape)
        {
            switch(shape)
            {
                case ScreenShape.Rectangle:return "ShapeRectangle";
                case ScreenShape.RoundedRectangle:return "ShapeRoundedRectangle";
                case ScreenShape.Pill:return "ShapePill";
                case ScreenShape.Circle:return "CircleButton";
                default:return null;
            }
        }
        public static string Normal(ScreenShape shape)
        {
            switch(shape)
            {
                case ScreenShape.Rectangle:return "Rectangle";
                case ScreenShape.Pill:return "Pill";
                case ScreenShape.Circle:return "Circle";
                default:return "RoundedRectangle";
            }
        }
        public static bool NeedsMask(ScreenElement e,ScreenShape shape,ScreenFinish finish)
            => Supports(e.Kind) && (e.Shape!=ScreenShape.Default || (shape!=ScreenShape.Default && e.Kind!=ScreenElementKind.Background) || ResolvedFinish(e,finish)!=ScreenFinish.Default || (HasIconBackground(e)&&(e.ForceIcon||e.IconEnabled&&e.IconPosition==MaterialSymbolPosition.IconOnly)));
        public static bool CanEditIconBackground(ScreenElement e)
            => e.Kind==ScreenElementKind.Button && (string.IsNullOrEmpty(e.EditId)||e.EditStyleAllowed);
        public static bool CanEditButtonText(ScreenElement e)
            => e.Kind==ScreenElementKind.Button&&(string.IsNullOrEmpty(e.EditId)||e.EditTextAllowed);
        public static bool ButtonTextVisible(ScreenElement e,bool useIcons)
            => (e.OverrideButtonTextVisibility||!string.IsNullOrEmpty(e.EditId))?e.ButtonTextEnabled:!ShowIcon(e,useIcons)||e.IconPosition!=MaterialSymbolPosition.IconOnly;
        public static MaterialSymbolPosition EffectiveIconPosition(ScreenElement e)
            => e.OverrideButtonTextVisibility&&e.ButtonTextEnabled&&e.IconPosition==MaterialSymbolPosition.IconOnly?MaterialSymbolPosition.Left:e.IconPosition;
        public static bool ButtonTextVisibilityChanged(ScreenElement e,ScreenElement before)
            => CanEditButtonText(e)&&e.OverrideButtonTextVisibility&&e.ButtonTextEnabled!=before.ButtonTextEnabled;
        public static void ApplyButtonTextVisibility(Graphic label,ScreenElement e)
        {
            if(!CanEditButtonText(e)||!e.OverrideButtonTextVisibility||!label||label.enabled==e.ButtonTextEnabled)return;
            Undo.RecordObject(label,"Button Text Visibility");label.enabled=e.ButtonTextEnabled;
            EditorUtility.SetDirty(label);PrefabUtility.RecordPrefabInstancePropertyModifications(label);
        }
        public static bool FillVisible(ScreenElement e,ScreenFinish fallback)
            => HasIconBackground(e)?e.IconFill:ResolvedFinish(e,fallback)!=ScreenFinish.Outline;
        public static bool OutlineVisible(ScreenElement e,ScreenFinish fallback)
            => HasIconBackground(e)?e.IconOutline:e.Effects!=null&&e.Effects.OverrideBorder?e.Effects.BorderEnabled:DefaultOutline(ResolvedFinish(e,fallback));
        public static void SetButtonBackground(ScreenElement e,ScreenFinish fallback,bool fill,bool enabled)
        {
            bool previousFill=FillVisible(e,fallback),previousOutline=OutlineVisible(e,fallback);
            e.IconBackgroundOverride=true;e.IconFill=fill?enabled:previousFill;e.IconOutline=fill?previousOutline:enabled;
        }
        public static bool HasIconBackground(ScreenElement e)=>CanEditIconBackground(e)&&e.IconBackgroundOverride;
        public static bool DefaultOutline(ScreenFinish finish)
            => finish==ScreenFinish.Default||finish==ScreenFinish.Outline||finish==ScreenFinish.Framed||finish==ScreenFinish.SolidBorder||finish==ScreenFinish.GradientBorder||finish==ScreenFinish.MetallicBorder;
        public static bool IconBackgroundChanged(ScreenElement e,ScreenElement before)
            => HasIconBackground(e)&&(!HasIconBackground(before)||e.IconFill!=before.IconFill||e.IconOutline!=before.IconOutline);
        public static void ApplyIconBackground(GameObject go,ScreenElement e,Dictionary<Sprite,bool> cache)
        {
            if(!HasIconBackground(e))return;
            var owner=go.GetComponent<ModularUIImage>();var image=go.GetComponent<Image>();
            if(!owner||!owner.Baked||!image||owner.ActiveMode!=ModularImageMode.Baked)
                throw new InvalidOperationException("Baked button background is not available for "+go.name);
            var baked=owner.Baked;
            Undo.RecordObjects(new UnityEngine.Object[]{owner,baked,image},"Icon Button Background");
            // Outline mode suppresses fill; zero border weight then suppresses the entire background.
            // Keep the native Image and raycast target, and do not touch the icon child.
            baked.SetOutlineStyle(!e.IconFill);
            baked.BorderEnabled=e.IconOutline;
            if(e.IconOutline&&baked.BorderStrength<=0)baked.BorderStrength=1;
            if(!e.IconFill&&e.IconOutline)SlicedOutlineOptimizer.TryOptimize(baked,cache);
            owner.Refresh();
            foreach(var obj in new UnityEngine.Object[]{owner,baked,image})
            {EditorUtility.SetDirty(obj);PrefabUtility.RecordPrefabInstancePropertyModifications(obj);}
        }
        public static bool ShowIcon(ScreenElement e,bool useIcons)
            => e.Kind==ScreenElementKind.Button && e.IconEnabled && (useIcons||e.ForceIcon||!string.IsNullOrEmpty(e.EditId));
        public static MaterialSymbolStyle IconStyleFor(ScreenElement e,MaterialSymbolStyle fallback)
            => e.OverrideIconVariant||!string.IsNullOrEmpty(e.EditId)?e.EditIconStyle:fallback;
        public static bool IconFilledFor(ScreenElement e,bool fallback)
            => e.OverrideIconVariant||!string.IsNullOrEmpty(e.EditId)?e.EditIconFilled:fallback;
        public static string IconName(ScreenElement e)
            => !string.IsNullOrEmpty(e.Icon)?e.Icon:MaterialSymbolPlacement.DefaultForButton(e.Text)??"touch_app";
        public static Rect FitCircle(Rect b,Vector2 designSize)
        {
            float d=Mathf.Min(b.width*designSize.x,b.height*designSize.y);
            var size=new Vector2(d/designSize.x,d/designSize.y);
            return new Rect(b.center-size*.5f,size);
        }
        public static Rect Clamp(Rect b)
        {
            if(float.IsNaN(b.x)||float.IsInfinity(b.x)||float.IsNaN(b.y)||float.IsInfinity(b.y)||float.IsNaN(b.width)||float.IsInfinity(b.width)||float.IsNaN(b.height)||float.IsInfinity(b.height))return new Rect(.35f,.4f,.3f,.2f);
            b.width=Mathf.Clamp(b.width,.02f,1);b.height=Mathf.Clamp(b.height,.02f,1);
            b.x=Mathf.Clamp(b.x,0,1-b.width);b.y=Mathf.Clamp(b.y,0,1-b.height);
            return b;
        }
    }
}
