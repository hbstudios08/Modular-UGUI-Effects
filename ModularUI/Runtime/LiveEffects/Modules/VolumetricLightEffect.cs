using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace ModularUIEffects
{
    [Serializable, Preserve]
    public sealed class VolumetricLightEffect : SpriteEffectModule
    {
        public override string Id => "volumetric_light";
        public Color color = new Color(1f,.8f,.25f,1f);
        [Range(0,4)] public float intensity = 1.5f;
        [Range(1,64)] public int rayCount = 24;
        [Min(0)] public float rayLength = 300;
        [Range(.1f,45)] public float rayWidth = 9;
        [Range(0,360)] public float spreadAngle = 360;
        public float angle, rotationSpeed = 10;
        [Range(0,1)] public float softness = .8f, noiseStrength = .2f;
        public Vector2 origin = new Vector2(.5f,.5f);
        public override void Apply(Material material,float time,bool active) { }
    }
}
