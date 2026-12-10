using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    internal static class VertexGradientMaterialCache
    {
        internal sealed class Entry
        {
            internal Material key;
            internal int users;
            internal Material material;
        }

        static readonly Dictionary<Material, Entry> entries = new Dictionary<Material, Entry>();
        static Shader shader;
        internal static Shader GradientShader => shader != null ? shader : (shader = Resources.Load<Shader>("ModularUI/VertexGradient"));
        internal static bool Supported => GradientShader != null && GradientShader.isSupported;

        internal static Entry Acquire(Material source, Action<Material, Material> copyState)
        {
            Material key = source;
            if (!entries.TryGetValue(key, out var entry) || entry.material == null)
            {
                entry = new Entry { key = key, material = new Material(GradientShader) { name = "Modular UI Vertex Gradient (shared)", hideFlags = HideFlags.HideAndDontSave } };
                entries[key] = entry;
            }
            entry.users++;
            copyState(source, entry.material);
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
