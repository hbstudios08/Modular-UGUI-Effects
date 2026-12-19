using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [DisallowMultipleComponent, AddComponentMenu("UI/Effects/Modular UI Theme")]
    public sealed class ModularUITheme : MonoBehaviour
    {
        [Serializable] public sealed class ImageBinding { public ModularUIImage image; public ModularPaletteRole role; }
        [Serializable] public sealed class TextBinding { public TMP_Text text; public ModularPaletteRole role; }
        public ModularUIColorPalette palette = new ModularUIColorPalette();
        public List<ImageBinding> images = new List<ImageBinding>();
        public List<TextBinding> texts = new List<TextBinding>();
        public List<Graphic> accents = new List<Graphic>();
        public void Apply()
        {
            if(palette==null)return;
            foreach(var b in images)if(b!=null && b.image && b.image.Initialized && b.image.Baked && b.image.ActiveMode!=ModularImageMode.LiveEffects)
            { b.image.Baked.ImportPaletteStyleJson(palette.StyleJson(b.role),palette.StyleName(b.role));b.image.Refresh(); }
            foreach(var g in accents)if(g)g.color=palette.accent;
            foreach(var b in texts)if(b!=null && b.text)
            { b.text.color=palette.TextColor(b.role);var tint=b.text.GetComponent<UIBakedText>();if(tint){tint.ApplyPreset(UIBakedText.TextPalette.Custom);tint.Refresh();} }
        }
        public void SetPalette(ModularUIColorPalette value) { if(value==null)return;palette=value.Copy();Apply(); }
    }
}
