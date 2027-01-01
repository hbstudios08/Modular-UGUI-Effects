using System;
using UnityEngine;
using TMPro;

namespace ModularUIEffects
{
    public sealed partial class ModularUIRuntimeDesigner
    {
        int groupAppearanceTab;
        static readonly string[] GroupAppearanceTabs={"Style","Text","Effects"};
        BakedPalette groupPalette=BakedPalette.Amethyst;
        ModularUIColorPalette groupCustomPalette;
        BakedAppearanceStyle groupStyle=BakedAppearanceStyle.SoftBevel;
        UIBakedText.TextPalette groupTextPreset=UIBakedText.TextPalette.CoinGold;
        Color groupFill=Color.white,groupGradient=Color.gray,groupBorder=Color.white,groupText=Color.white;
        BakedShinePreset groupShine=BakedShinePreset.Soft;
        UIAnimationPreset groupAnimation=UIAnimationPreset.Pop;
        UIAnimationEase groupEase=UIAnimationEase.EaseOut;
        float groupDuration=.3f,groupDelay,groupInterval=.3f,groupStrength=1;
        bool groupLoop,groupBevel=true;
        int groupParticleIndex;
        string[] groupParticleNames;
        GameObject GroupSource(RuntimeScreenElement e)=>Prototype(e.TemplateId)?.Prefab;
        bool GroupBaked(RuntimeScreenElement e)=>RuntimeElementEffects.SupportsBaked(GroupSource(e));
        bool GroupPaletteSupported(RuntimeScreenElement e)
        {
            var go=GroupSource(e);
            if(!go)return false;
            foreach(var owner in go.GetComponentsInChildren<ModularUIImage>(true))
                if(owner&&owner.Baked&&owner.ResolveMode()==ModularImageMode.Baked)return true;
            return false;
        }
        bool GroupTextSupported(RuntimeScreenElement e){var go=GroupSource(e);return go&&go.GetComponentInChildren<TMP_Text>(true);}
        bool GroupParticlesSupported(RuntimeScreenElement e)=>RuntimeElementEffects.SupportsParticles(GroupSource(e));
        static RuntimeElementEffects GroupEffects(RuntimeScreenElement e)=>e.Effects??(e.Effects=new RuntimeElementEffects());
        void ApplyGroupAppearance(string label,Func<RuntimeScreenElement,bool> supports,Action<RuntimeScreenElement> change)
        {
            var next=Clone(draft);int count=0;
            foreach(var item in next.Elements)
            {
                if(!selectedIds.Contains(item.Id)||!supports(item))continue;
                change(item);count++;
            }
            if(count>0){Commit(next);SyncAppScreen();}
            status=label+": "+count+" updated, "+(selectedIds.Count-count)+" skipped.";
        }
        void GroupApply(string label,Func<RuntimeScreenElement,bool> supports,Action<RuntimeScreenElement> change)
        {
            bool before=GUI.enabled;GUI.enabled=before&&draft.Elements.Exists(e=>selectedIds.Contains(e.Id)&&supports(e));
            if(GUILayout.Button(label.StartsWith("Disable ")?label:"Apply "+label))Queue(()=>ApplyGroupAppearance(label,supports,change));
            GUI.enabled=before;
        }
        void GroupColor(string label,ref Color color,Func<RuntimeScreenElement,bool> supports,Action<RuntimeScreenElement,Color> change)
        {
            GUILayout.Label(label);color=ColorSliders(color);Color chosen=color;
            GroupApply(label,supports,e=>change(e,chosen));
        }
        void GroupOverrideColor(string label,ref Color color,Func<RuntimeScreenElement,bool> enabled,Action<RuntimeScreenElement,Color> setter)
        {
            bool Eligible(RuntimeScreenElement e)=>GroupBaked(e)&&enabled(e);
            if(!draft.Elements.Exists(e=>selectedIds.Contains(e.Id)&&Eligible(e)))return;
            GroupColor(label,ref color,Eligible,setter);
        }
        void DrawGroupColorOverrides()
        {
            int total=draft.Elements.FindAll(e=>selectedIds.Contains(e.Id)&&GroupBaked(e)).Count;
            if(total==0)return;
            GUILayout.Space(6);GUILayout.Label("Custom Color Overrides");
            DrawGroupColorToggle("Fill",total,e=>e.OverrideFill,(e,v)=>e.OverrideFill=v);
            DrawGroupColorToggle("Gradient",total,e=>e.OverrideGradient,(e,v)=>e.OverrideGradient=v);
            DrawGroupColorToggle("Border",total,e=>e.OverrideBorder,(e,v)=>e.OverrideBorder=v);
        }
        void DrawGroupColorToggle(string label,int total,Func<RuntimeScreenElement,bool> enabled,Action<RuntimeScreenElement,bool> set)
        {
            int active=draft.Elements.FindAll(e=>selectedIds.Contains(e.Id)&&GroupBaked(e)&&enabled(e)).Count;
            GUILayout.BeginHorizontal();
            GUILayout.Label(label+" ("+active+"/"+total+")",GUILayout.Width(100));
            bool before=GUI.enabled;
            GUI.enabled=before&&active<total;
            if(GUILayout.Button("On"))Queue(()=>ApplyGroupAppearance("Enable custom "+label,e=>GroupBaked(e)&&!enabled(e),e=>set(e,true)));
            GUI.enabled=before&&active>0;
            if(GUILayout.Button("Off"))Queue(()=>ApplyGroupAppearance("Disable custom "+label,e=>GroupBaked(e)&&enabled(e),e=>set(e,false)));
            GUI.enabled=before;
            GUILayout.EndHorizontal();
        }
        void DrawSingleRuntimeEffects(RuntimeScreenPrototype proto)
        {
            if(proto==null||!proto.Prefab)return;
            var fx=edit.Effects??new RuntimeElementEffects();
            if(RuntimeElementEffects.SupportsBaked(proto.Prefab))
            {
                GUILayout.Label("Baked effects");
                fx.OverrideShine=GUILayout.Toggle(fx.OverrideShine,"Override shine");
                if(fx.OverrideShine)
                {
                    fx.ShineEnabled=GUILayout.Toggle(fx.ShineEnabled,"Enable shine");
                    if(fx.ShineEnabled)fx.ShinePreset=Cycle("Shine preset",fx.ShinePreset);
                }
                fx.OverrideBevel=GUILayout.Toggle(fx.OverrideBevel,"Override bevel");
                if(fx.OverrideBevel)fx.BevelEnabled=GUILayout.Toggle(fx.BevelEnabled,"Enable bevel");
                fx.OverrideOutlineStrength=GUILayout.Toggle(fx.OverrideOutlineStrength,"Override outline strength");
                if(fx.OverrideOutlineStrength)fx.OutlineStrength=Slider("Outline strength",fx.OutlineStrength,0,1);
            }
            if(RuntimeElementEffects.SupportsParticles(proto.Prefab))
            {
                if(groupParticleNames==null)groupParticleNames=RuntimeElementEffects.ParticleNames();
                fx.OverrideParticles=GUILayout.Toggle(fx.OverrideParticles,"Override particles");
                if(fx.OverrideParticles)
                {
                    fx.ParticlesEnabled=GUILayout.Toggle(fx.ParticlesEnabled,"Enable particles");
                    if(fx.ParticlesEnabled)
                    {
                        if(groupParticleNames.Length==0){GUILayout.Label("No installed particle presets.");fx.ParticlesEnabled=false;}
                        else
                        {
                            int n=Array.IndexOf(groupParticleNames,fx.ParticlePreset);if(n<0)n=0;
                            GUILayout.BeginHorizontal();
                            if(GUILayout.Button("‹",GUILayout.Width(28)))n=(n+groupParticleNames.Length-1)%groupParticleNames.Length;
                            GUILayout.Label(groupParticleNames[n]);
                            if(GUILayout.Button("›",GUILayout.Width(28)))n=(n+1)%groupParticleNames.Length;
                            GUILayout.EndHorizontal();fx.ParticlePreset=groupParticleNames[n];
                        }
                    }
                }
            }
            if(edit.Effects!=null||fx.OverrideShine||fx.OverrideBevel||fx.OverrideOutlineStrength||fx.OverrideParticles)edit.Effects=fx;
        }
        void DrawGroupAppearance()
        {
            int shown=Mathf.Clamp(groupAppearanceTab,0,2);
            groupAppearanceTab=GUILayout.Toolbar(shown,GroupAppearanceTabs);
            if(shown==0)
            {
                DesignerPaletteSelector.Runtime("Palette",ref groupPalette,ref groupCustomPalette);
                GroupApply("Palette",GroupPaletteSupported,e=>{e.OverridePalette=true;e.Palette=groupPalette;e.CustomPalette=groupCustomPalette?.Copy();});
                groupStyle=Cycle("Style",groupStyle);
                if(groupStyle!=BakedAppearanceStyle.Custom)GroupApply("Style",GroupBaked,e=>{e.OverrideStyle=true;e.Style=groupStyle;});
                GUILayout.Label("Custom Colors");
                if(!draft.Elements.Exists(e=>selectedIds.Contains(e.Id)&&GroupBaked(e)&&(e.OverrideFill||e.OverrideGradient||e.OverrideBorder)))
                    GUILayout.Label("Turn on a color override below.");
                GroupOverrideColor("Fill",ref groupFill,e=>e.OverrideFill,(e,v)=>e.Fill=v);
                GroupOverrideColor("Gradient",ref groupGradient,e=>e.OverrideGradient,(e,v)=>e.Gradient=v);
                GroupOverrideColor("Border",ref groupBorder,e=>e.OverrideBorder,(e,v)=>e.Border=v);
            }
            else if(shown==1)
            {
                groupTextPreset=Cycle("Text preset",groupTextPreset);
                if(groupTextPreset!=UIBakedText.TextPalette.Custom)
                    GroupApply("Text Preset",GroupTextSupported,e=>{e.OverrideTextPreset=true;e.TextPreset=groupTextPreset;e.OverrideTextColor=false;});
                GroupColor("Text Color",ref groupText,GroupTextSupported,(e,v)=>{e.OverrideTextColor=true;e.OverrideTextPreset=false;e.TextColor=v;});
                GUILayout.Label("Existing icon artwork remains unchanged.");
            }
            else
            {
                groupShine=Cycle("Shine",groupShine);
                GroupApply("Shine",GroupBaked,e=>{var fx=GroupEffects(e);fx.OverrideShine=true;fx.ShineEnabled=true;fx.ShinePreset=groupShine;});
                GroupApply("Disable Shine",GroupBaked,e=>{var fx=GroupEffects(e);fx.OverrideShine=true;fx.ShineEnabled=false;});
                groupBevel=GUILayout.Toggle(groupBevel,"Bevel lighting");
                GroupApply("Bevel",GroupBaked,e=>{var fx=GroupEffects(e);fx.OverrideBevel=true;fx.BevelEnabled=groupBevel;});
                groupStrength=Slider("Outline",groupStrength,.01f,1);
                GroupApply("Outline Strength",GroupBaked,e=>{var fx=GroupEffects(e);fx.OverrideOutlineStrength=true;fx.OutlineStrength=groupStrength;});
                GUILayout.Label("Animation");
                groupAnimation=Cycle("Preset",groupAnimation);groupDuration=Slider("Duration",groupDuration,.01f,5);
                groupDelay=Slider("Delay",groupDelay,0,5);groupEase=Cycle("Easing",groupEase);
                groupLoop=GUILayout.Toggle(groupLoop,"Loop");
                if(groupLoop)groupInterval=Slider("Interval",groupInterval,0,5);
                GroupApply("Animation",e=>true,e=>{
                    e.OverrideAnimation=true;e.AnimationEnabled=true;e.AnimationPreset=groupAnimation;
                    e.OverrideAnimationTiming=true;e.AnimationDuration=groupDuration;e.AnimationDelay=groupDelay;
                    e.AnimationEase=groupEase;e.AnimationLoop=groupLoop;e.AnimationLoopInterval=groupInterval;
                });
                GroupApply("Disable Animation",e=>true,e=>{e.OverrideAnimation=true;e.AnimationEnabled=false;});
                if(groupParticleNames==null)groupParticleNames=RuntimeElementEffects.ParticleNames();
                if(groupParticleNames.Length>0)
                {
                    GUILayout.Label("Particle preset");
                    GUILayout.BeginHorizontal();
                    if(GUILayout.Button("‹",GUILayout.Width(28)))groupParticleIndex=(groupParticleIndex+groupParticleNames.Length-1)%groupParticleNames.Length;
                    GUILayout.Label(groupParticleNames[groupParticleIndex]);
                    if(GUILayout.Button("›",GUILayout.Width(28)))groupParticleIndex=(groupParticleIndex+1)%groupParticleNames.Length;
                    GUILayout.EndHorizontal();
                    string preset=groupParticleNames[groupParticleIndex];
                    GroupApply("Particles",GroupParticlesSupported,e=>{var fx=GroupEffects(e);fx.OverrideParticles=true;fx.ParticlesEnabled=true;fx.ParticlePreset=preset;});
                }
                GroupApply("Disable Particles",GroupParticlesSupported,e=>{var fx=GroupEffects(e);fx.OverrideParticles=true;fx.ParticlesEnabled=false;});
                GUILayout.Label("Particles and animation run in live preview.");
            }
        }
    }
}
