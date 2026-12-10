using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ModularUIEffects
{
    internal static class SharedEffectMaterialCache
    {
        internal sealed class Key : IEquatable<Key>
        {
            readonly object[] values;
            readonly int hash;
            internal Key(List<object> source)
            {
                values = source.ToArray();
                unchecked { hash = 17; foreach (var v in values) hash = hash * 31 + (v == null ? 0 : v.GetHashCode()); }
            }
            public bool Equals(Key other)
            {
                if (ReferenceEquals(other, null) || hash != other.hash || values.Length != other.values.Length) return false;
                for (int i = 0; i < values.Length; i++) if (!object.Equals(values[i], other.values[i])) return false;
                return true;
            }
            public override bool Equals(object other) => Equals(other as Key);
            public override int GetHashCode() => hash;
        }
        internal sealed class Entry
        {
            internal Key key;
            internal Material material;
            internal int users;
        }
        static readonly Dictionary<Key, Entry> entries = new Dictionary<Key, Entry>();
        internal static Key CreateKey(Material m)
        {
            var shader = m.shader;
            bool image = shader.name == "ModularUI/SpriteEffects";
            bool mesh = image && m.GetFloat("_FxMeshCoords") > .5f;
            bool lite = image && m.IsKeywordEnabled("MODULAR_FX_LITE");
            bool glassInactive = m.HasProperty("_GlassParams") && m.GetVector("_GlassParams").x <= 0;
            bool gpuShine = m.HasProperty("_FxShineClock") && m.GetVector("_FxShineClock").x > .5f;
            var values = new List<object>(shader.GetPropertyCount() + 12) { shader, m.renderQueue, m.enableInstancing, m.doubleSidedGI, m.globalIlluminationFlags };
            var keywords = m.shaderKeywords;
            Array.Sort(keywords, StringComparer.Ordinal);
            values.Add(keywords.Length);
            foreach (var k in keywords) values.Add(k);
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                string n = shader.GetPropertyName(i);
                if (mesh && n == "_LocalRect") continue;
                if (mesh && lite && (n == "_SpriteBounds" || n == "_SpatialAllowed" || n == "_FxLayoutMapping" || n == "_FxScalingMode" || n == "_FxLayoutSize" || n == "_FxInnerLayout" || n == "_FxInnerUV" || n == "_FxOuterUV" || n == "_FxEdgeField" || n == "_FxEdgeFieldUV" || n == "_FxEdgeFieldRange")) continue;
                values.Add(n);
                switch (shader.GetPropertyType(i))
                {
                    case ShaderPropertyType.Color: values.Add(m.GetColor(n)); break;
                    case ShaderPropertyType.Vector:
                        var v = m.GetVector(n);
                        if (gpuShine && n == "_ShineParams") v.w = 0;
                        if (glassInactive && n == "_GlassMotion") v.y = 0;
                        values.Add(v); break;
                    case ShaderPropertyType.Texture:
                        values.Add(m.GetTexture(n)); values.Add(m.GetTextureScale(n)); values.Add(m.GetTextureOffset(n)); break;
                    default: values.Add(m.GetFloat(n)); break;
                }
            }
            return new Key(values);
        }
        internal static Entry Acquire(Key key, Material source)
        {
            if (!entries.TryGetValue(key, out var entry) || entry.material == null)
            {
                entry = new Entry { key = key, material = new Material(source) { name = "Modular UI Effects (shared)", hideFlags = HideFlags.HideAndDontSave } };
                entries[key] = entry;
            }
            entry.users++;
            return entry;
        }
        internal static void Release(Entry entry)
        {
            if (entry == null || --entry.users > 0) return;
            if (entries.TryGetValue(entry.key, out var current) && ReferenceEquals(current, entry)) entries.Remove(entry.key);
            if (entry.material != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(entry.material);
                else UnityEngine.Object.DestroyImmediate(entry.material);
            }
        }
    }
}
