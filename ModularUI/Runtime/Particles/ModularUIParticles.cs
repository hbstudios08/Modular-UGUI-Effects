using System;
using UnityEngine;

namespace ModularUIEffects
{
    /// <summary>Standalone, atlas- and shader-independent uGUI particle overlay.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("UI/Effects/Modular UI Particles")]
    public sealed class ModularUIParticles : MonoBehaviour
    {
        public ParticleSettings settings = new ParticleSettings();
        public bool playOnEnable = true;
        public bool previewInEditor;
        public Texture2D textureOverride;

        readonly UIParticleEngine engine = new UIParticleEngine();
        bool requested, refreshPending;
        double lastEditorTick;

        public int ParticleCount => engine.ParticleCount;
        public bool IsPlaying => engine.HasWork && !engine.IsPaused;
        public bool IsPaused => engine.IsPaused;
        public string CurrentPreset => settings?.id ?? "";
        bool CanRender => isActiveAndEnabled && gameObject.scene.IsValid() &&
                          (Application.IsPlaying(gameObject) || previewInEditor);

        void OnEnable()
        {
            lastEditorTick=Time.realtimeSinceStartupAsDouble;
            requested=playOnEnable;
            // Suppress an old embedded emitter immediately if one exists.
            if(TryGetComponent<UISpriteEffects>(out var legacy) && legacy.Get<ParticleEffect>()!=null)legacy.Refresh();
            Refresh();
        }
        void OnDisable(){requested=false;engine.Release();}
        void OnDestroy()=>engine.Release();
#if UNITY_EDITOR
        void OnValidate(){refreshPending=true;}
#endif
        void Update()
        {
            if(refreshPending)Refresh();
            double now=Time.realtimeSinceStartupAsDouble;
            float editorDelta=(float)Math.Min(.1,Math.Max(0,now-lastEditorTick));
            lastEditorTick=now;
            if(settings==null || !engine.HasWork || engine.IsPaused || !engine.IsVisible || !CanRender)return;
            engine.Tick(Application.IsPlaying(gameObject) ? (settings.unscaledTime?Time.unscaledDeltaTime:Time.deltaTime) : editorDelta);
        }

        /// <summary>Apply changed settings without resetting the simulation unless the settings object changed.</summary>
        public void Refresh()
        {
            refreshPending=false;
            if(!requested || !CanRender || settings==null){engine.Release();return;}
            engine.Sync((RectTransform)transform,settings,textureOverride,this);
        }

        public void Play()
        {
            requested=true;
            lastEditorTick=Time.realtimeSinceStartupAsDouble;
            Refresh();
            engine.Restart();
        }
        public void Restart()=>Play();
        public void StopEmission()=>engine.StopEmission();
        public void Clear(){requested=false;engine.Release();}
        public void Pause()=>engine.Pause();
        public void Resume(){lastEditorTick=Time.realtimeSinceStartupAsDouble;engine.Resume();}
        public void SetTexture(Texture2D texture){textureOverride=texture;Refresh();}

        public bool PlayPreset(string id)
        {
            var preset=ParticleSettings.Load(id);
            if(preset==null){Debug.LogWarning("Particle preset not found: "+id,this);return false;}
            settings=preset;Play();return true;
        }

        /// <summary>Load a standalone particle JSON preset; reject sprite-effect/shape recipes.</summary>
        public bool LoadPresetJson(string json)
        {
            if(!TryReadPreset(json,out var preset))return false;
            settings=preset;Play();return true;
        }
        public string ExportPresetJson()=>JsonUtility.ToJson(settings,true);
        public static bool TryReadPreset(string json,out ParticleSettings preset)
        {
            preset=null;
            if(string.IsNullOrWhiteSpace(json))return false;
            try
            {
                var probe=JsonUtility.FromJson<PresetProbe>(json);
                if(probe==null || string.IsNullOrWhiteSpace(probe.id) || string.IsNullOrWhiteSpace(probe.shape) ||
                   Array.IndexOf(new[]{"top","bottom","box","circle","ring","rectangle","point"},probe.shape)<0)return false;
                var parsed=new ParticleSettings();
                JsonUtility.FromJsonOverwrite(json,parsed);
                preset=parsed;return true;
            }
            catch(ArgumentException){return false;}
        }
        [Serializable] sealed class PresetProbe{public string id,shape;}
    }
}
