using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace ModularUIEffects
{
    [Serializable, Preserve]
    public sealed class LightningEffect : SpriteEffectModule
    {
        public override string Id => "lightning";
        public Color color = new Color(.55f,.3f,1f,1f);
        public Color coreColor = new Color(.95f,.9f,1f,1f);
        [Range(0,4)] public float intensity = 1.5f;
        [Range(0,8)] public int branches = 4;
        [Range(2,64)] public int segments = 24;
        [Min(0)] public float thickness = 2, randomness = 20, frequency = 12, glowRadius = 8;
        public Vector2 start = new Vector2(.08f,.5f), end = new Vector2(.92f,.5f);
        public bool loop = true;
        [Min(.01f)] public float duration = .5f;
        public int seed = 123;
        public override void Apply(Material material,float time,bool active) { }
    }
}
