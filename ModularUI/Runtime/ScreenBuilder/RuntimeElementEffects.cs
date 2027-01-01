using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    // Optional additive data. Older layouts without this object retain their baked prototype.
    [Serializable]
    public sealed class RuntimeElementEffects
    {
        public bool OverrideShine,ShineEnabled,OverrideBevel,BevelEnabled=true,OverrideOutlineStrength;
        public BakedShinePreset ShinePreset=BakedShinePreset.Soft;
        public float OutlineStrength=1;
        public bool OverrideParticles,ParticlesEnabled;
        public string ParticlePreset;
        static Dictionary<string,TextAsset> presets;
        static void Discover()
        {
            if(presets!=null)return;
            presets=new Dictionary<string,TextAsset>(StringComparer.Ordinal);
            foreach(var asset in Resources.LoadAll<TextAsset>("ModularUI/Particles"))
                if(asset&&ModularUIParticles.TryReadPreset(asset.text,out _))presets[asset.name]=asset;
        }
        public static string[] ParticleNames()
        {
            Discover();var names=new List<string>(presets.Keys);names.Sort(StringComparer.Ordinal);return names.ToArray();
        }
        static bool TryPreset(string name,out ParticleSettings data)
        {
            data=null;if(string.IsNullOrEmpty(name)||name.Length>128)return false;
            Discover();return presets.TryGetValue(name,out var asset)&&asset&&ModularUIParticles.TryReadPreset(asset.text,out data);
        }
        public static bool SupportsParticles(GameObject go)
        {
            if(!go)return false;
            var legacy=go.GetComponent<UISpriteEffects>();
            return !legacy||legacy.Get<ParticleEffect>()==null||go.GetComponent<ModularUIParticles>();
        }
        public static bool SupportsBaked(GameObject go)
        {
            var owner=go?go.GetComponent<ModularUIImage>():null;
            return owner&&owner.Baked&&owner.ResolveMode()==ModularImageMode.Baked;
        }
        internal void Validate(GameObject prototype)
        {
            if(OverrideShine&&ShineEnabled&&!Enum.IsDefined(typeof(BakedShinePreset),ShinePreset))throw new ArgumentException("Invalid shine preset.");
            if(OverrideOutlineStrength&&(float.IsNaN(OutlineStrength)||float.IsInfinity(OutlineStrength)||OutlineStrength<0||OutlineStrength>1))throw new ArgumentException("Invalid outline strength.");
            if((OverrideShine||OverrideBevel||OverrideOutlineStrength)&&!SupportsBaked(prototype))throw new ArgumentException("Baked effects require a baked image.");
            if(OverrideParticles&&(!SupportsParticles(prototype)||(ParticlesEnabled&&!TryPreset(ParticlePreset,out _))))throw new ArgumentException("Invalid particle preset or legacy particle emitter.");
        }
        internal void Apply(GameObject go,bool designMode)
        {
            if(OverrideShine||OverrideBevel||OverrideOutlineStrength)
            {
                var owner=go.GetComponent<ModularUIImage>();var baked=owner.Baked;
                if(OverrideShine)
                {
                    if(baked.shine==null)baked.shine=new BakedShine();
                    if(ShineEnabled){baked.shine.Apply(ShinePreset);baked.shine.enabled=true;}
                    else baked.shine.enabled=false;
                }
                if(OverrideBevel)baked.BevelLightingEnabled=BevelEnabled;
                if(OverrideOutlineStrength)baked.BorderStrength=OutlineStrength;
                baked.Refresh();
            }
            if(OverrideParticles)
            {
                var particle=go.GetComponent<ModularUIParticles>();
                if(ParticlesEnabled&&TryPreset(ParticlePreset,out var settings))
                {
                    if(!particle)particle=go.AddComponent<ModularUIParticles>();
                    particle.settings=settings;particle.playOnEnable=true;particle.previewInEditor=false;
                    particle.enabled=!designMode;
                }
                else if(particle)particle.enabled=false;
            }
        }
    }
}
