using UnityEngine;

namespace ModularUIEffects
{
    public sealed class UIParticleEngine
    {
        UIParticleGraphic renderer;
        ParticleEffect current;
        ParticleSettings currentSettings;
        bool paused;
        float pending;
        public void Sync(UISpriteEffects owner)
        {
            var module=owner.Get<ParticleEffect>();
            if(!owner.ShouldRender || module==null || !module.enabled || module.settings==null || !owner.gameObject.scene.IsValid()) { Release(); return; }
            bool reset=current!=module || currentSettings!=module.settings;
            if(renderer==null)
            {
                var go=new GameObject("[generated] UI Particles",typeof(RectTransform),typeof(CanvasRenderer),typeof(UIParticleGraphic));
                go.hideFlags=HideFlags.HideAndDontSave;
                var rect=(RectTransform)go.transform;rect.SetParent(owner.transform,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.pivot=owner.TargetRect.pivot;rect.offsetMin=rect.offsetMax=Vector2.zero;rect.SetAsLastSibling();
                renderer=go.GetComponent<UIParticleGraphic>();reset=true;
            }
            current=module;currentSettings=module.settings;
            renderer.Configure(currentSettings, owner.particleTextureOverride);
            if(reset){renderer.simulation.Reset(currentSettings,renderer.rectTransform.rect);paused=false;renderer.SetVerticesDirty();}
        }
        public void Tick(UISpriteEffects owner,float editorDelta)
        {
            if(renderer==null || paused || currentSettings==null)return;
            if(!Application.isPlaying && !owner.animateInEditor)return;
            float dt=Application.isPlaying?(currentSettings.unscaledTime?Time.unscaledDeltaTime:Time.deltaTime):editorDelta;
            pending+=dt;
            if(pending<UIEffectsQuality.Interval)return;
            dt=pending;pending=0;
            renderer.simulation.Step(currentSettings,renderer.rectTransform.rect,dt);renderer.SetVerticesDirty();
        }
        public void StopEmission(){if(renderer!=null){renderer.simulation.emitting=false;renderer.SetVerticesDirty();}}
        public void Clear(){if(renderer!=null){renderer.simulation.emitting=false;renderer.simulation.particles.Clear();renderer.SetVerticesDirty();}}
        public void Pause(){paused=true;}
        public void Resume(){paused=false;}
        public void Restart(){if(renderer!=null && currentSettings!=null){renderer.simulation.Reset(currentSettings,renderer.rectTransform.rect);paused=false;renderer.SetVerticesDirty();}}
        public void Release()
        {
            if(renderer!=null){var go=renderer.gameObject;go.SetActive(false);if(Application.isPlaying)Object.Destroy(go);else Object.DestroyImmediate(go);}
            pending=0;renderer=null;current=null;currentSettings=null;paused=false;
        }
    }
}
