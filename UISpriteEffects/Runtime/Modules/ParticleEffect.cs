using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace ModularUIEffects
{
    [Serializable, Preserve]
    public sealed class ParticleEffect : SpriteEffectModule
    {
        public ParticleSettings settings = new ParticleSettings();
        public override string Id => "particles";
        public override void Apply(Material material,float time,bool active) { }
    }
}
