using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    internal static class ScreenDesignerEffects
    {
        static string[] particleNames;
        static ScreenDesignerEffects(){EditorApplication.projectChanged+=()=>particleNames=null;}
        internal static string[] ParticleNames()
        {
            if(particleNames==null)particleNames=Resources.LoadAll<TextAsset>("ModularUI/Particles")
                .Where(a=>ModularUIParticles.TryReadPreset(a.text,out _)).Select(a=>a.name).OrderBy(n=>n).ToArray();
            return particleNames;
        }
        static ScreenEffectMode Mode(string label,ScreenEffectMode value,bool bound)
        {
            var names=new[]{bound?"Keep Existing":"Default","Configure / Enable","Disable"};
            return (ScreenEffectMode)ModularUIEffects.DesignerDropdown.Popup(label,(int)value,names);
        }
        internal static void Draw(ScreenElement e,bool bound,ScreenLayout layout,ScreenDesignerAnimationPreview preview,Action repaint)
        {
            if(e.Effects==null)e.Effects=new ScreenElementEffects();
            var fx=e.Effects;
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Effects & Animation",EditorStyles.boldLabel);
            if(ScreenAppearance.Supports(e.Kind)&&(!bound||e.EditStyleAllowed))
            {
                if(!ScreenAppearance.CanEditIconBackground(e))
                {
                    fx.OverrideBorder=EditorGUILayout.Toggle("Override Border",fx.OverrideBorder);
                    if(fx.OverrideBorder){fx.BorderEnabled=EditorGUILayout.Toggle("Border Enabled",fx.BorderEnabled);fx.BorderStrength=EditorGUILayout.Slider("Border Strength",fx.BorderStrength,0,1);}
                }
                else if(!e.IconBackgroundOverride||e.IconOutline)
                {
                    // The two background toggles own visibility; retain the existing strength control.
                    EditorGUI.BeginChangeCheck();
                    var strength=EditorGUILayout.Slider("Outline Strength",fx.BorderStrength,.01f,1);
                    if(EditorGUI.EndChangeCheck())
                    {
                        fx.OverrideBorder=true;fx.BorderStrength=strength;
                        fx.BorderEnabled=e.IconBackgroundOverride?e.IconOutline:true;
                    }
                }
                fx.OverrideBevel=EditorGUILayout.Toggle("Override Bevel",fx.OverrideBevel);
                if(fx.OverrideBevel)fx.BevelEnabled=EditorGUILayout.Toggle("Bevel Lighting",fx.BevelEnabled);
                fx.Shine=Mode("Shine Effect",fx.Shine,bound);
                if(fx.Shine==ScreenEffectMode.Configure)
                {
                    var shine=fx.ShineSettings??(fx.ShineSettings=new BakedShine());
                    var preset=(BakedShinePreset)ModularUIEffects.DesignerDropdown.EnumPopup("Shine Preset",shine.preset);
                    if(preset!=shine.preset)shine.Apply(preset);
                    shine.region=(BakedShineRegion)ModularUIEffects.DesignerDropdown.EnumPopup("Region",shine.region);
                    shine.intensity=EditorGUILayout.Slider("Intensity",shine.intensity,0,1);
                    shine.width=EditorGUILayout.Slider("Width",shine.width,.03f,.5f);
                    shine.angle=EditorGUILayout.Slider("Angle",shine.angle,0,360);
                    shine.duration=EditorGUILayout.Slider("Sweep Duration",shine.duration,.25f,4);
                    shine.interval=EditorGUILayout.Slider("Interval",shine.interval,.5f,12);
                }
            }
            fx.Animation=Mode("Animation",fx.Animation,bound);
            if(bound&&fx.HadAnimator&&fx.Animation==ScreenEffectMode.Keep)EditorGUILayout.LabelField(fx.AnimatorEnabled?"Existing animator enabled":"Existing animator disabled",EditorStyles.miniLabel);
            if(fx.Animation==ScreenEffectMode.Configure)
            {
                fx.AnimationPreset=(UIAnimationPreset)ModularUIEffects.DesignerDropdown.EnumPopup("Animation Preset",fx.AnimationPreset);
                fx.Trigger=(UIAnimationTrigger)ModularUIEffects.DesignerDropdown.EnumPopup("Trigger",fx.Trigger);
                if(e.Kind!=ScreenElementKind.Button&&fx.Trigger==UIAnimationTrigger.OnButtonClick)
                    EditorGUILayout.HelpBox("Button Click requires a button. Choose Manual or On Enable.",MessageType.Warning);
                fx.Duration=Mathf.Max(.01f,EditorGUILayout.FloatField("Duration",fx.Duration));fx.Delay=Mathf.Max(0,EditorGUILayout.FloatField("Delay",fx.Delay));
                fx.Ease=(UIAnimationEase)ModularUIEffects.DesignerDropdown.EnumPopup("Easing",fx.Ease);
                fx.Unscaled=EditorGUILayout.Toggle("Unscaled Time",fx.Unscaled);fx.Loop=EditorGUILayout.Toggle("Loop Animation",fx.Loop);
                if(fx.Loop)fx.LoopInterval=Mathf.Max(0,EditorGUILayout.FloatField("Loop Interval",fx.LoopInterval));
                switch(fx.AnimationPreset)
                {
                    case UIAnimationPreset.Scale:case UIAnimationPreset.Pop:case UIAnimationPreset.Bounce:fx.StartScale=EditorGUILayout.Slider("Start Scale",fx.StartScale,0,2);break;
                    case UIAnimationPreset.Slide:fx.SlideOffset=EditorGUILayout.Vector2Field("Slide Offset",fx.SlideOffset);break;
                    case UIAnimationPreset.Pulse:fx.PulseAmount=EditorGUILayout.Slider("Pulse Amount",fx.PulseAmount,0,.8f);break;
                    case UIAnimationPreset.Shake:fx.ShakeAmount=Mathf.Max(0,EditorGUILayout.FloatField("Shake Amount",fx.ShakeAmount));fx.ShakeCycles=EditorGUILayout.IntSlider("Shake Cycles",fx.ShakeCycles,1,10);break;
                    case UIAnimationPreset.Rotate:fx.RotationAngle=EditorGUILayout.FloatField("Rotation Angle",fx.RotationAngle);break;
                }
                if(fx.AnimationPreset!=UIAnimationPreset.Fade&&fx.AnimationPreset!=UIAnimationPreset.Pulse&&fx.AnimationPreset!=UIAnimationPreset.Shake)
                    fx.FadeWithMotion=EditorGUILayout.Toggle("Fade With Motion",fx.FadeWithMotion);
            }
            if(fx.Animation==ScreenEffectMode.Configure||(bound&&fx.Animation==ScreenEffectMode.Keep&&fx.HadAnimator&&fx.AnimatorEnabled))
                preview.DrawControls(layout,e,fx,repaint);
            if(fx.LegacyParticles)
            {
                EditorGUILayout.HelpBox("Legacy particle effect detected. Use the existing particle migration tool before configuring standalone particles.",MessageType.Info);return;
            }
            fx.Particles=Mode("Particle Effects",fx.Particles,bound);
            if(bound&&fx.HadParticles&&fx.Particles==ScreenEffectMode.Keep)EditorGUILayout.LabelField(fx.ParticlesEnabled?"Existing particles enabled":"Existing particles disabled",EditorStyles.miniLabel);
            if(fx.Particles!=ScreenEffectMode.Configure)return;
            var settings=fx.Particle??(fx.Particle=ParticleSettings.Load("sparks")??new ParticleSettings());
            var presets=ParticleNames();
            var options=new[]{"Current / Custom"}.Concat(presets.Select(ScreenLayout.Nice)).ToArray();
            int index=Array.IndexOf(presets,settings.id)+1;
            int next=ModularUIEffects.DesignerDropdown.Popup("Particle Preset",index,options);
            if(next!=index&&next>0){settings=ParticleSettings.Load(presets[next-1])??settings;fx.Particle=settings;}
            fx.ParticlePlayOnEnable=EditorGUILayout.Toggle("Play On Enable",fx.ParticlePlayOnEnable);
            settings.loop=EditorGUILayout.Toggle("Loop Particles",settings.loop);
            settings.duration=Mathf.Max(.01f,EditorGUILayout.FloatField("Duration",settings.duration));
            settings.emission=Mathf.Max(0,EditorGUILayout.FloatField("Emission / sec",settings.emission));
            settings.burst=Mathf.Max(0,EditorGUILayout.IntField("Burst",settings.burst));
            settings.maxParticles=Mathf.Max(1,EditorGUILayout.IntField("Max Particles",settings.maxParticles));
            settings.color=EditorGUILayout.ColorField("Particle Color",settings.color);
            settings.opacity=EditorGUILayout.Slider("Opacity",settings.opacity,0,1);
            settings.sizeMin=Mathf.Max(0,EditorGUILayout.FloatField("Min Size",settings.sizeMin));
            settings.sizeMax=Mathf.Max(settings.sizeMin,EditorGUILayout.FloatField("Max Size",settings.sizeMax));
            settings.emitterOffset=EditorGUILayout.Vector2Field("Emitter Offset",settings.emitterOffset);
            EditorGUILayout.LabelField("Particle effects preview in Play Mode.",EditorStyles.wordWrappedMiniLabel);
        }
    }
}
