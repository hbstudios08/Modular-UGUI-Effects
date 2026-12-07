using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace ModularUIEffects
{
    [Serializable]
    public abstract class SpriteEffectModule
    {
        public bool enabled = true;
        public abstract string Id { get; }
        public virtual bool Animated => false;
        public virtual float Padding => 0f;
        public abstract void Apply(Material material, float time, bool active);
    }

    public static class SpriteEffectRegistry
    {
        static readonly Dictionary<string, Func<SpriteEffectModule>> factories = new Dictionary<string, Func<SpriteEffectModule>>(StringComparer.OrdinalIgnoreCase);
        static SpriteEffectRegistry()
        {
            Register<ColorEffect>(); Register<GradientEffect>(); Register<GlowEffect>(); Register<BlurEffect>();
            Register<OutlineEffect>(); Register<ShadowEffect>(); Register<ShineEffect>(); Register<DissolveEffect>(); Register<PulseEffect>(); Register<ParticleEffect>(); Register<VolumetricLightEffect>(); Register<LightningEffect>(); Register<BevelEffect>(); Register<BezelEffect>(); Register<ExtrusionEffect>(); Register<LiquidGlassEffect>();
        }
        public static void Register<T>() where T : SpriteEffectModule, new() => Register(() => new T());
        public static void Register(Func<SpriteEffectModule> factory)
        {
            var sample = factory();
            if (sample == null || string.IsNullOrWhiteSpace(sample.Id)) throw new ArgumentException("A module must have a stable ID.");
            if(factories.TryGetValue(sample.Id,out var existing) && existing().GetType()!=sample.GetType())
                throw new ArgumentException("Duplicate effect ID: "+sample.Id);
            factories[sample.Id] = factory;
        }
        public static SpriteEffectModule Create(string id) => id != null && factories.TryGetValue(id, out var factory) ? factory() : null;
        public static List<SpriteEffectModule> Defaults() => new List<SpriteEffectModule> {
            new ColorEffect(), new GradientEffect { enabled = false }, new GlowEffect { enabled = false },
            new BlurEffect { enabled = false }, new OutlineEffect { enabled = false }, new ShadowEffect { enabled = false },
            new ShineEffect { enabled = false }, new DissolveEffect { enabled = false }, new PulseEffect { enabled = false }
        };
    }
}
