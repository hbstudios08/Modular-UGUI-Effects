using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    // Draft-only bulk tools: each Apply changes exactly one selected property family.
    internal sealed class ScreenDesignerGroupAppearance
    {
        internal int Tab;
        static readonly string[] Tabs={"Style","Text / Icons","Effects"};
        static readonly UIBakedText.TextPalette[] TextPresets=Enum.GetValues(typeof(UIBakedText.TextPalette)).Cast<UIBakedText.TextPalette>().Where(p=>p!=UIBakedText.TextPalette.Custom).ToArray();
        BakedPalette palette=BakedPalette.Amethyst,iconPreset=BakedPalette.Gold;
        ModularUIColorPalette customPalette,iconCustomPalette;
        UIBakedText.TextPalette textPreset=UIBakedText.TextPalette.CoinGold;
        ScreenShape shape=ScreenShape.RoundedRectangle;
        ScreenFinish finish=ScreenFinish.SoftBevel;
        Color fill=Color.white,gradient=Color.gray,border=Color.white,text=Color.white,icon=Color.white;
        BakedShinePreset shine=BakedShinePreset.Soft;
        UIAnimationPreset animation=UIAnimationPreset.Pop;
        UIAnimationEase ease=UIAnimationEase.EaseOut;
        float duration=.3f,delay,interval=.3f,strength=1;
        bool loop,projectPalette,bevel=true;
        string particlePreset="sparks";
        string note="";
        static bool Baked(ScreenElement e)=>ScreenAppearance.Supports(e.Kind)&&(string.IsNullOrEmpty(e.EditId)||e.EditStyleAllowed);
        static bool Text(ScreenElement e)=>ScreenElementDetails.HasText(e.Kind)&&(string.IsNullOrEmpty(e.EditId)||e.EditTypographyAllowed);
        static bool Icon(ScreenElement e)=>e.Kind==ScreenElementKind.Button&&(string.IsNullOrEmpty(e.EditId)||e.EditIconAllowed);
        static bool Particle(ScreenElement e)=>e.Effects==null||!e.Effects.LegacyParticles;
        static ScreenElementEffects Effects(ScreenElement e)=>e.Effects??(e.Effects=new ScreenElementEffects());
        void Apply(ScreenLayout l,ScreenDesignerCanvas c,string label,Func<ScreenElement,bool> supports,Action<ScreenElement> change,Action repaint)
        {
            var targets=l.Elements.Where(e=>c.IsSelected(e)&&supports(e)).ToArray();
            if(targets.Length==0){note="No compatible selected elements.";return;}
            c.RecordChange("Bulk "+label);
            foreach(var e in targets)change(e);
            note=label+": "+targets.Length+" updated, "+(c.SelectionCount-targets.Length)+" skipped.";
            repaint?.Invoke();
        }
        void Row(ScreenLayout l,ScreenDesignerCanvas c,string label,Func<ScreenElement,bool> supports,Action<ScreenElement> change,Action repaint)
        {
            using(new EditorGUI.DisabledScope(!l.Elements.Any(e=>c.IsSelected(e)&&supports(e))))
                if(GUILayout.Button(label.StartsWith("Disable ")?label:"Apply "+label))Apply(l,c,label,supports,change,repaint);
        }
        void ColorRow(ScreenLayout l,ScreenDesignerCanvas c,string label,ref Color value,Func<ScreenElement,bool> supports,Action<ScreenElement,Color> setter,Action repaint)
        {
            value=EditorGUILayout.ColorField(label,value);Color chosen=value;
            Row(l,c,label,supports,e=>setter(e,chosen),repaint);
        }
        void OverrideColorRow(ScreenLayout l,ScreenDesignerCanvas c,string label,ref Color color,Func<ScreenElement,bool> enabled,Action<ScreenElement,Color> setter,Action repaint)
        {
            bool Eligible(ScreenElement e)=>Baked(e)&&enabled(e);
            if(!l.Elements.Any(e=>c.IsSelected(e)&&Eligible(e)))return;
            ColorRow(l,c,label,ref color,Eligible,setter,repaint);
        }
        internal void DrawColorOverrides(ScreenLayout l,ScreenDesignerCanvas c,Action repaint)
        {
            int total=l.Elements.Count(e=>c.IsSelected(e)&&Baked(e));
            if(total==0)return;
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Custom Color Overrides",EditorStyles.boldLabel);
            DrawOverrideToggle(l,c,"Fill",total,e=>e.CustomFill,(e,v)=>e.CustomFill=v,repaint);
            DrawOverrideToggle(l,c,"Gradient",total,e=>e.CustomBottom,(e,v)=>e.CustomBottom=v,repaint);
            DrawOverrideToggle(l,c,"Border",total,e=>e.CustomBorder,(e,v)=>e.CustomBorder=v,repaint);
        }
        void DrawOverrideToggle(ScreenLayout l,ScreenDesignerCanvas c,string label,int total,Func<ScreenElement,bool> enabled,Action<ScreenElement,bool> set,Action repaint)
        {
            int active=l.Elements.Count(e=>c.IsSelected(e)&&Baked(e)&&enabled(e));
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(label+" ("+active+"/"+total+")",GUILayout.Width(114));
            using(new EditorGUI.DisabledScope(active==total))
                if(GUILayout.Button("On"))Apply(l,c,"Enable custom "+label,e=>Baked(e)&&!enabled(e),e=>set(e,true),repaint);
            using(new EditorGUI.DisabledScope(active==0))
                if(GUILayout.Button("Off"))Apply(l,c,"Disable custom "+label,e=>Baked(e)&&enabled(e),e=>set(e,false),repaint);
            EditorGUILayout.EndHorizontal();
        }
        internal void Draw(ScreenLayout l,ScreenDesignerCanvas c,ScreenFinish fallback,Action repaint)
        {
            int shown=Mathf.Clamp(Tab,0,2);Tab=GUILayout.Toolbar(shown,Tabs);
            EditorGUILayout.Space(4);
            if(shown==0)
            {
                EditorPaletteSelector.Draw("Palette",ref palette,ref customPalette);
                projectPalette=EditorGUILayout.Toggle("Project Palette",projectPalette);
                Row(l,c,"Palette",e=>string.IsNullOrEmpty(e.EditId)||e.EditStyleAllowed,e=>{e.PaletteAssigned=true;e.UseProjectPalette=projectPalette;e.Palette=palette;e.CustomPalette=customPalette?.Copy();},repaint);
                shape=(ScreenShape)DesignerDropdown.EnumPopup("Shape",shape);
                Row(l,c,"Shape",Baked,e=>e.Shape=shape,repaint);
                finish=(ScreenFinish)DesignerDropdown.EnumPopup("Style",finish);
                Row(l,c,"Style",Baked,e=>{
                    if(e.Finish==finish)return;
                    e.Finish=finish;
                    // Explicit visibility overrides remain independent of the finish.
                },repaint);
                EditorGUILayout.Space(5);EditorGUILayout.LabelField("Custom Colors",EditorStyles.boldLabel);
                if(!l.Elements.Any(e=>c.IsSelected(e)&&Baked(e)&&(e.CustomFill||e.CustomBottom||e.CustomBorder)))
                    EditorGUILayout.LabelField("Turn on a color override below.",EditorStyles.wordWrappedMiniLabel);
                OverrideColorRow(l,c,"Fill",ref fill,e=>e.CustomFill,(e,v)=>e.Fill=v,repaint);
                OverrideColorRow(l,c,"Gradient",ref gradient,e=>e.CustomBottom,(e,v)=>e.Bottom=v,repaint);
                OverrideColorRow(l,c,"Border",ref border,e=>e.CustomBorder,(e,v)=>e.Border=v,repaint);
            }
            else if(shown==1)
            {
                textPreset=TextPresets[DesignerDropdown.Popup("Text Preset",Mathf.Max(0,Array.IndexOf(TextPresets,textPreset)),TextPresets.Select(ScreenDesignerInspector.TextPresetName).ToArray())];
                Row(l,c,"Text Preset",Text,e=>{e.TextPreset=textPreset;e.CustomTextColor=false;},repaint);
                ColorRow(l,c,"Text Color",ref text,Text,(e,v)=>{e.CustomTextColor=true;e.TextPreset=UIBakedText.TextPalette.Custom;e.TextColor=v;},repaint);
                EditorPaletteSelector.Draw("Icon Palette",ref iconPreset,ref iconCustomPalette,false);
                Row(l,c,"Icon Preset",Icon,e=>{e.IconPreset=iconPreset;e.IconCustomPalette=iconCustomPalette?.Copy();e.CustomIconColor=iconPreset==BakedPalette.Custom&&iconCustomPalette!=null;if(e.CustomIconColor)e.IconColor=iconCustomPalette.accent;},repaint);
                ColorRow(l,c,"Icon Color",ref icon,Icon,(e,v)=>{e.CustomIconColor=true;e.IconColor=v;},repaint);
            }
            else
            {
                shine=(BakedShinePreset)DesignerDropdown.EnumPopup("Shine Preset",shine);
                Row(l,c,"Shine",Baked,e=>{var fx=Effects(e);fx.Shine=ScreenEffectMode.Configure;fx.ShineSettings=new BakedShine();fx.ShineSettings.Apply(shine);fx.ShineSettings.enabled=true;},repaint);
                Row(l,c,"Disable Shine",Baked,e=>Effects(e).Shine=ScreenEffectMode.Disable,repaint);
                bevel=EditorGUILayout.Toggle("Bevel Lighting",bevel);
                Row(l,c,"Bevel",Baked,e=>{var fx=Effects(e);fx.OverrideBevel=true;fx.BevelEnabled=bevel;},repaint);
                strength=EditorGUILayout.Slider("Outline Strength",strength,.01f,1);
                Row(l,c,"Outline Strength",Baked,e=>{var fx=Effects(e);fx.BorderEnabled=!string.IsNullOrEmpty(e.EditId)&&!e.IconBackgroundOverride&&!fx.OverrideBorder?fx.BorderEnabled:ScreenAppearance.OutlineVisible(e,fallback);fx.OverrideBorder=true;fx.BorderStrength=strength;},repaint);
                EditorGUILayout.Space(5);EditorGUILayout.LabelField("Animation",EditorStyles.boldLabel);
                animation=(UIAnimationPreset)DesignerDropdown.EnumPopup("Preset",animation);
                duration=EditorGUILayout.Slider("Duration",duration,.01f,5);
                delay=EditorGUILayout.Slider("Delay",delay,0,5);
                ease=(UIAnimationEase)DesignerDropdown.EnumPopup("Easing",ease);
                loop=EditorGUILayout.Toggle("Loop",loop);
                if(loop)interval=EditorGUILayout.Slider("Interval",interval,0,5);
                Row(l,c,"Animation",e=>true,e=>{
                    var fx=Effects(e);fx.Animation=ScreenEffectMode.Configure;fx.AnimationPreset=animation;fx.Trigger=UIAnimationTrigger.OnEnable;
                    fx.Duration=duration;fx.Delay=delay;fx.Ease=ease;fx.Loop=loop;fx.LoopInterval=interval;
                },repaint);
                Row(l,c,"Disable Animation",e=>true,e=>Effects(e).Animation=ScreenEffectMode.Disable,repaint);
                var presets=ScreenDesignerEffects.ParticleNames();
                if(presets.Length>0)
                {
                    int selected=DesignerDropdown.Popup("Particle Preset",Mathf.Max(0,Array.IndexOf(presets,particlePreset)),presets.Select(ScreenLayout.Nice).ToArray());
                    particlePreset=presets[Mathf.Clamp(selected,0,presets.Length-1)];
                    Row(l,c,"Particles",Particle,e=>{var fx=Effects(e);fx.Particles=ScreenEffectMode.Configure;fx.Particle=ParticleSettings.Load(particlePreset);fx.ParticlePlayOnEnable=true;},repaint);
                }
                Row(l,c,"Disable Particles",Particle,e=>Effects(e).Particles=ScreenEffectMode.Disable,repaint);
            }
            if(!string.IsNullOrEmpty(note))EditorGUILayout.LabelField(note,EditorStyles.wordWrappedMiniLabel);
        }
    }
}
