using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    internal sealed class UIEffectsRuntimeDriver : MonoBehaviour
    {
        static UIEffectsRuntimeDriver instance;
        static readonly HashSet<UISpriteEffects> registered = new HashSet<UISpriteEffects>();
        readonly List<UISpriteEffects> snapshot = new List<UISpriteEffects>();
        UIEffectsQualityLevel lastQuality;
        bool changed = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            registered.Clear();
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void RegisterExisting()
        {
            foreach (var effect in Resources.FindObjectsOfTypeAll<UISpriteEffects>())
                if (effect.isActiveAndEnabled && effect.gameObject.scene.IsValid() && effect.gameObject.scene.isLoaded) Register(effect);
        }

        internal static void Register(UISpriteEffects effect)
        {
            if (!Application.isPlaying || effect == null) return;
            if (instance == null)
            {
                var go = new GameObject("Modular UI Runtime Driver");
                go.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(go);
                instance = go.AddComponent<UIEffectsRuntimeDriver>();
            }
            if (registered.Add(effect))
            {
                effect.ScheduleFirstPoll(Time.realtimeSinceStartupAsDouble, registered.Count);
                instance.changed = true;
            }
        }

        internal static void Unregister(UISpriteEffects effect)
        {
            if (registered.Remove(effect) && instance != null) instance.changed = true;
        }

        void Update()
        {
            UISpriteEffects.TickSharedClock();
            if (changed)
            {
                snapshot.Clear();
                snapshot.AddRange(registered);
                changed = false;
            }
            var quality = UIEffectsQuality.Current;
            bool qualityChanged = quality != lastQuality;
            lastQuality = quality;
            double now = Time.realtimeSinceStartupAsDouble;
            foreach (var effect in snapshot)
                if (effect != null && effect.RuntimeNeedsTick(now, qualityChanged)) effect.RuntimeTick(now, qualityChanged);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
