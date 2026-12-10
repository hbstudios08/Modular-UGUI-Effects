using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ModularUIEffects;

namespace ModularUISprites
{
    internal static class SharedSpritePresets
    {
        [Serializable] sealed class Probe
        {
            public string shape, id;
            public int width, height;
            public int version;
            public List<EffectPresetEntry> modules;
        }
        internal sealed class Entry
        {
            public string label, path;
            public int builtin = -1;
        }
        public static Entry[] Discover()
        {
            var entries = SpritePresets.Names.Select((name,i) => new Entry { label = "Generator / " + name, builtin = i }).ToList();
            foreach (string path in AssetDatabase.GetAllAssetPaths().Where(p => p.EndsWith(".json", StringComparison.OrdinalIgnoreCase)).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                string category = path.IndexOf("/Resources/ModularUI/Presets/",StringComparison.OrdinalIgnoreCase)>=0 ? "Effects" :
                    path.IndexOf("/Resources/ModularUI/Particles/",StringComparison.OrdinalIgnoreCase)>=0 ? "Particles" :
                    path.IndexOf("/UISpriteGenerator/Presets/",StringComparison.OrdinalIgnoreCase)>=0 || path.IndexOf("/Resources/ModularUI/GeneratorPresets/",StringComparison.OrdinalIgnoreCase)>=0 ? "Generator" : null;
                if(category!=null) entries.Add(new Entry { label=category+" / "+Path.GetFileNameWithoutExtension(path),path=path });
            }
            foreach(string guid in AssetDatabase.FindAssets("t:SpriteEffectPreset"))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                entries.Add(new Entry { label="Effect Asset / "+Path.GetFileNameWithoutExtension(path),path=path });
            }
            foreach(var group in entries.GroupBy(e=>e.label).Where(g=>g.Count()>1))
                foreach(var e in group) e.label += e.path==null?" (built-in)":" ("+e.path+")";
            return entries.ToArray();
        }
        static bool IsShape(Entry e)
        {
            if(e.builtin>=0)return e.builtin==11||e.builtin==14||e.builtin==15;
            if(!e.label.StartsWith("Generator / ",StringComparison.Ordinal))return false;
            string file=Path.GetFileNameWithoutExtension(e.path);
            if(string.Equals(file,"White_Circle",StringComparison.OrdinalIgnoreCase)||string.Equals(file,"White_Pill",StringComparison.OrdinalIgnoreCase))return false;
            try
            {
                var a=AssetDatabase.LoadAssetAtPath<TextAsset>(e.path);
                if(a==null)return false;
                var probe=JsonUtility.FromJson<Probe>(a.text);
                if(probe==null||string.IsNullOrEmpty(probe.shape)||probe.width<=0||probe.height<=0||(probe.version==1&&probe.modules!=null))return false;
                var r=new SpriteRecipe{neutralEffectBase=false};JsonUtility.FromJsonOverwrite(a.text,r);
                return string.IsNullOrWhiteSpace(r.effectJson)&&string.IsNullOrEmpty(r.sourceSpriteGuid)&&
                    (r.neutralEffectBase||(!r.glowEnabled&&!r.shadowEnabled&&r.Get("bevel.enabled")==0&&
                    (!r.fillEnabled||(r.fill=="Solid"&&r.color==Color.white))&&
                    (r.borderWidth<=0||(r.borderFill=="Solid"&&r.borderColor==Color.white))));
            }
            catch(Exception){return false;}
        }
        public static Entry[] Shapes(Entry[] all) => all.Where(IsShape).ToArray();
        public static Entry[] Effects(Entry[] all) => all.Where(e=>e.label.StartsWith("Effects / ",StringComparison.Ordinal)||e.label.StartsWith("Particles / ",StringComparison.Ordinal)||e.label.StartsWith("Effect Asset / ",StringComparison.Ordinal)).ToArray();
        public static SpriteRecipe LoadShape(Entry e, SpriteRecipe current)
        {
            if(!IsShape(e))throw new ArgumentException("Choose a basic white shape preset.");
            var shape=Load(e,current);var r=Clone(current);
            r.name=shape.name;r.width=shape.width;r.height=shape.height;r.shape=shape.shape;
            r.padding=shape.padding;r.cornerRadius=shape.cornerRadius;r.feather=shape.feather;r.shapeParameter=shape.shapeParameter;
            r.fillEnabled=shape.fillEnabled;r.borderWidth=shape.fillEnabled?0:shape.borderWidth;
            r.nineSlice=shape.nineSlice;r.slice=shape.slice;r.pixelsPerUnit=shape.pixelsPerUnit;
            r.moduleValues=shape.moduleValues;r.neutralEffectBase=true;r.sourceSpriteGuid="";r.sourceSpriteId=0;r.sourceTint=Color.white;
            return r;
        }
        public static SpriteRecipe LoadEffect(Entry e, SpriteRecipe current)
        {
            if(!Effects(new[]{e}).Any())throw new ArgumentException("Choose a runtime effect preset.");
            var loaded=Load(e,current);
            if(string.IsNullOrWhiteSpace(loaded.effectJson))throw new ArgumentException("Choose a runtime effect preset.");
            var r=Clone(current);r.effectJson=loaded.effectJson;return r;
        }
        public static SpriteRecipe LoadEffectJson(string json, SpriteRecipe current)
        {
            var probe=JsonUtility.FromJson<Probe>(json);
            if(probe==null||!((probe.version==1&&probe.modules!=null)||(!string.IsNullOrEmpty(probe.id)&&!string.IsNullOrEmpty(probe.shape))))
                throw new ArgumentException("Choose a runtime effect or particle JSON, not a generator recipe.");
            var loaded=LoadJson(json,"Effects",current);var r=Clone(current);r.effectJson=loaded.effectJson;return r;
        }
        public static SpriteRecipe Load(Entry e, SpriteRecipe current)
        {
            if(e.builtin>=0)return SpritePresets.Create(e.builtin);
            if(e.path.EndsWith(".asset",StringComparison.OrdinalIgnoreCase))
            {
                var preset=AssetDatabase.LoadAssetAtPath<SpriteEffectPreset>(e.path);
                if(preset==null)throw new InvalidOperationException("Preset asset missing: "+e.path);
                return LoadJson(preset.json,preset.name,current);
            }
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(e.path);
            if(asset==null)throw new InvalidOperationException("Preset asset missing: "+e.path);
            return LoadJson(asset.text,Path.GetFileNameWithoutExtension(e.path),current);
        }
        public static SpriteRecipe LoadJson(string json,string name,SpriteRecipe current)
        {
            var probe=JsonUtility.FromJson<Probe>(json);
            if(probe==null)throw new ArgumentException("Invalid preset JSON.");
            if(probe.version==1 && probe.modules!=null)
            {
                EffectPresetData.Read(json);
                var r=Clone(current);r.name=name;r.effectJson=json;r.neutralEffectBase=true;r.useLegacyBake=false;return r;
            }
            if(!string.IsNullOrEmpty(probe.id) && !string.IsNullOrEmpty(probe.shape))
            {
                var p=new ParticleSettings();JsonUtility.FromJsonOverwrite(json,p);
                var r=Clone(current);r.name=name;r.effectJson=EffectPresetData.Write(new SpriteEffectModule[]{new ParticleEffect{settings=p}});return r;
            }
            if(!string.IsNullOrEmpty(probe.shape) && probe.width>0 && probe.height>0)
            {
                var r=new SpriteRecipe{neutralEffectBase=false};JsonUtility.FromJsonOverwrite(json,r);
                if(!string.IsNullOrWhiteSpace(r.effectJson))EffectPresetData.Read(r.effectJson);
                return r;
            }
            throw new ArgumentException("Not a generator, effect or particle preset.");
        }
        static SpriteRecipe Clone(SpriteRecipe r) => JsonUtility.FromJson<SpriteRecipe>(JsonUtility.ToJson(r??new SpriteRecipe()));
    }
}
