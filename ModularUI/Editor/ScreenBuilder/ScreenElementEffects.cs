using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    internal enum ScreenEffectMode { Keep, Configure, Disable }

    // Pending per-element settings. Keep is a strict no-op for loaded scenes.
    [Serializable]
    internal sealed class ScreenElementEffects
    {
        public ScreenEffectMode Animation,Particles,Shine;
        public bool HadAnimator,HadParticles,AnimatorEnabled,ParticlesEnabled,LegacyParticles;
        public UIAnimationPreset AnimationPreset=UIAnimationPreset.Pop;
        public UIAnimationTrigger Trigger=UIAnimationTrigger.OnEnable;
        public UIAnimationEase Ease=UIAnimationEase.EaseOut;
        public float Duration=.3f,Delay,LoopInterval=.3f,StartScale=.8f,PulseAmount=.1f,ShakeAmount=12,RotationAngle=-20;
        public int ShakeCycles=3;
        public Vector2 SlideOffset=new Vector2(0,-80);
        public bool Loop,Unscaled=true,FadeWithMotion;
        public ParticleSettings Particle;
        public bool ParticlePlayOnEnable=true;
        public BakedShine ShineSettings=new BakedShine();
        public bool OverrideBorder,BorderEnabled=true,OverrideBevel,BevelEnabled=true;
        public float BorderStrength=1;
        public bool Changed=>Animation!=ScreenEffectMode.Keep||Particles!=ScreenEffectMode.Keep||Shine!=ScreenEffectMode.Keep||OverrideBorder||OverrideBevel;
        public ScreenElementEffects Copy()=>JsonUtility.FromJson<ScreenElementEffects>(JsonUtility.ToJson(this));
        static T Clone<T>(T value) where T:class =>value==null?null:JsonUtility.FromJson<T>(JsonUtility.ToJson(value));
        internal void Capture(GameObject go)
        {
            var animator=go.GetComponent<ModularUIAnimator>();
            if(animator)
            {
                HadAnimator=true;AnimatorEnabled=animator.enabled;
                var p=new SerializedObject(animator);
                AnimationPreset=animator.Preset;Trigger=animator.Trigger;Ease=(UIAnimationEase)p.FindProperty("easing").enumValueIndex;
                Duration=p.FindProperty("duration").floatValue;Delay=p.FindProperty("delay").floatValue;
                Loop=p.FindProperty("loop").boolValue;Unscaled=p.FindProperty("unscaledTime").boolValue;LoopInterval=p.FindProperty("loopInterval").floatValue;
                StartScale=p.FindProperty("startScale").floatValue;PulseAmount=p.FindProperty("pulseAmount").floatValue;SlideOffset=p.FindProperty("slideOffset").vector2Value;
                ShakeAmount=p.FindProperty("shakeAmount").floatValue;ShakeCycles=p.FindProperty("shakeCycles").intValue;RotationAngle=p.FindProperty("rotationAngle").floatValue;
                FadeWithMotion=p.FindProperty("fadeWithMotion").boolValue;
            }
            var particle=go.GetComponent<ModularUIParticles>();
            if(particle){HadParticles=true;ParticlesEnabled=particle.enabled;Particle=Clone(particle.settings)??new ParticleSettings();ParticlePlayOnEnable=particle.playOnEnable;}
            else Particle=ParticleSettings.Load("sparks")??new ParticleSettings();
            var live=go.GetComponent<UISpriteEffects>();LegacyParticles=live&&live.Get<ParticleEffect>()!=null&&!particle;
            var owner=go.GetComponent<ModularUIImage>();
            if(owner&&owner.Baked)
            {
                var baked=owner.Baked;ShineSettings=Clone(baked.shine)??new BakedShine();BorderEnabled=baked.BorderEnabled;BorderStrength=baked.BorderStrength;BevelEnabled=baked.BevelLightingEnabled;
            }
        }
        internal void Validate(GameObject go)
        {
            if(Animation==ScreenEffectMode.Configure&&Trigger==UIAnimationTrigger.OnButtonClick&&!go.GetComponent<Button>())
                throw new InvalidOperationException("Button Click animation requires a Button: "+go.name);
            if(Particles==ScreenEffectMode.Configure&&!go.GetComponent<ModularUIParticles>())
            {
                var live=go.GetComponent<UISpriteEffects>();
                if(live&&live.Get<ParticleEffect>()!=null)throw new InvalidOperationException("Migrate the legacy particle effect before adding standalone particles: "+go.name);
            }
            if(Shine!=ScreenEffectMode.Keep||OverrideBorder||OverrideBevel)
            {
                var owner=go.GetComponent<ModularUIImage>();
                if(!owner||!owner.Baked||owner.ActiveMode!=ModularImageMode.Baked)
                    throw new InvalidOperationException("Baked effects require a baked image: "+go.name);
            }
        }
        internal void Apply(GameObject go)
        {
            if(!Changed)return;
            Validate(go);
            if(Animation!=ScreenEffectMode.Keep)
            {
                var animator=go.GetComponent<ModularUIAnimator>();
                if(Animation==ScreenEffectMode.Configure)
                {
                    if(!animator)animator=Undo.AddComponent<ModularUIAnimator>(go);
                    Undo.RecordObject(animator,"Configure Element Animation");
                    var p=new SerializedObject(animator);
                    p.FindProperty("preset").enumValueIndex=(int)AnimationPreset;
                    p.FindProperty("trigger").enumValueIndex=(int)Trigger;
                    p.FindProperty("easing").enumValueIndex=(int)Ease;
                    p.FindProperty("duration").floatValue=Mathf.Max(.01f,Duration);p.FindProperty("delay").floatValue=Mathf.Max(0,Delay);
                    p.FindProperty("loop").boolValue=Loop;p.FindProperty("unscaledTime").boolValue=Unscaled;p.FindProperty("loopInterval").floatValue=Mathf.Max(0,LoopInterval);
                    p.FindProperty("startScale").floatValue=StartScale;p.FindProperty("pulseAmount").floatValue=PulseAmount;p.FindProperty("slideOffset").vector2Value=SlideOffset;
                    p.FindProperty("shakeAmount").floatValue=ShakeAmount;p.FindProperty("shakeCycles").intValue=ShakeCycles;p.FindProperty("rotationAngle").floatValue=RotationAngle;p.FindProperty("fadeWithMotion").boolValue=FadeWithMotion;
                    p.ApplyModifiedProperties();animator.enabled=true;Record(animator);
                }
                else if(animator){Undo.RecordObject(animator,"Disable Element Animation");animator.enabled=false;Record(animator);}
            }
            if(Particles!=ScreenEffectMode.Keep)
            {
                var component=go.GetComponent<ModularUIParticles>();
                if(Particles==ScreenEffectMode.Configure)
                {
                    if(!component)component=Undo.AddComponent<ModularUIParticles>(go);
                    Undo.RecordObject(component,"Configure Element Particles");
                    component.settings=Clone(Particle)??new ParticleSettings();
                    component.playOnEnable=ParticlePlayOnEnable;component.enabled=true;
                    // No automatic editor preview / Play; runtime uses the configured trigger.
                    component.Refresh();Record(component);
                }
                else if(component){Undo.RecordObject(component,"Disable Element Particles");component.enabled=false;Record(component);}
            }
            if(Shine!=ScreenEffectMode.Keep||OverrideBorder||OverrideBevel)
            {
                var owner=go.GetComponent<ModularUIImage>();var baked=owner.Baked;
                Undo.RecordObject(baked,"Configure Baked Element Effects");
                if(Shine==ScreenEffectMode.Configure){baked.shine=Clone(ShineSettings)??new BakedShine();baked.shine.enabled=true;}
                else if(Shine==ScreenEffectMode.Disable)baked.shine.enabled=false;
                if(OverrideBorder){baked.BorderEnabled=BorderEnabled;baked.BorderStrength=BorderStrength;}
                if(OverrideBevel)baked.BevelLightingEnabled=BevelEnabled;
                baked.Refresh();Record(baked);
            }
        }
        static void Record(UnityEngine.Object obj){EditorUtility.SetDirty(obj);PrefabUtility.RecordPrefabInstancePropertyModifications(obj);}
    }
}
