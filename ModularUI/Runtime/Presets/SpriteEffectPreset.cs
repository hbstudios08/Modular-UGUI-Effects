using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    [Serializable]
    public sealed class EffectPresetEntry
    {
        public string id;
        public string json;
    }

    [Serializable]
    public sealed class EffectPresetData
    {
        public int version = 1;
        public List<EffectPresetEntry> modules = new List<EffectPresetEntry>();

        public static string Write(IEnumerable<SpriteEffectModule> modules, bool pretty = true)
        {
            var result = new EffectPresetData();
            foreach (var module in modules)
                if (module != null) result.modules.Add(new EffectPresetEntry { id = module.Id, json = JsonUtility.ToJson(module) });
            return JsonUtility.ToJson(result, pretty);
        }

        public static List<SpriteEffectModule> Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Preset is empty.");
            var data = JsonUtility.FromJson<EffectPresetData>(json);
            if (data == null || data.version != 1 || data.modules == null) throw new ArgumentException("Invalid or unsupported preset format.");
            var result = new List<SpriteEffectModule>();
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in data.modules)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.id) || !ids.Add(entry.id)) throw new ArgumentException("Missing or duplicate effect ID.");
                var module = SpriteEffectRegistry.Create(entry.id);
                if (module == null) throw new ArgumentException("Unregistered effect: " + entry.id);
                if (!string.IsNullOrWhiteSpace(entry.json)) JsonUtility.FromJsonOverwrite(entry.json,module);
                result.Add(module);
            }
            return result;
        }
    }

    [CreateAssetMenu(menuName = "Modular UI/Effects Preset", fileName = "SpriteEffectPreset")]
    public sealed class SpriteEffectPreset : ScriptableObject
    {
        [TextArea(5,20)] public string json;
        public void Capture(UISpriteEffects source) { json = source.ExportJson(); }
    }
}
