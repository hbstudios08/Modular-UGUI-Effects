using System;
using UnityEngine;

namespace ModularUIEffects
{
    [Serializable]
    public class ParticleSettings
    {
        public string id = "snow";
        public bool loop = true, unscaledTime = true, rainbow;
        public float duration = 10, emission = 30;
        public int maxParticles = 350, burst;
        public float lifetimeMin = 8, lifetimeMax = 12, sizeMin = 3, sizeMax = 10;
        public Vector2 velocityMin = new Vector2(-15,-150), velocityMax = new Vector2(15,-80);
        public Vector2 acceleration, emitterOffset;
        public float noise = 15, noiseFrequency = .4f;
        public float rotationMin = -20, rotationMax = 20;
        public float opacity = .9f, fadeIn = .1f, fadeOut = .85f, endSize = 1;
        public Color color = Color.white;
        public string shape = "top", texture = "soft", textureResource = "";
        public float width = 20, height = 20, radius = 10;
        public float pathSpeed = 400, borderOffset, cornerRadius, headSize = 42, startPosition;
        public bool clockwise = true;
        public static ParticleSettings Load(string id)
        {
            var asset = Resources.Load<TextAsset>("ModularUI/Particles/" + id);
            if (asset == null) return null;
            var result = new ParticleSettings();
            JsonUtility.FromJsonOverwrite(asset.text, result);
            return result;
        }
    }

    public struct UIParticleData
    {
        public Vector2 position, velocity;
        public float age, lifetime, size, angle, spin, phase;
        public Color color;
    }
}
