using UnityEngine;

namespace ModularUIEffects
{
    public sealed class UIParticleEngine
    {
        UIParticleGraphic renderer;
        object current;
        ParticleSettings currentSettings;
        bool paused;
        float pending;
        public void Sync(UISpriteEffects owner)
        {
            var module=owner.Get<ParticleEffect>();
            if(!owner.ShouldRender || module==null || !module.enabled || module.settings==null || owner.GetComponent<ModularUIParticles>()!=null) { Release(); return; }
            Sync(owner.TargetRect,module.settings,owner.particleTextureOverride,module);
        }
        public void Sync(RectTransform target,ParticleSettings settings,Texture2D textureOverride,object identity)
        {
            if(target==null || settings==null || !target.gameObject.scene.IsValid()) { Release(); return; }
            bool reset=current!=identity || currentSettings!=settings;
            if(renderer==null)
            {
                var go=new GameObject("[generated] UI Particles",typeof(RectTransform),typeof(CanvasRenderer),typeof(UIParticleGraphic));
                go.hideFlags=HideFlags.HideAndDontSave;
                var rect=(RectTransform)go.transform;rect.SetParent(target,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.pivot=target.pivot;rect.offsetMin=rect.offsetMax=Vector2.zero;rect.SetAsLastSibling();
                if(identity is ModularUIParticles)go.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout=true;
                renderer=go.GetComponent<UIParticleGraphic>();reset=true;
            }
            current=identity;currentSettings=settings;
            renderer.Configure(currentSettings, textureOverride);
            if(reset){pending=0;renderer.simulation.Reset(currentSettings,renderer.rectTransform.rect);paused=false;renderer.SetVerticesDirty();}
        }
        public void Tick(UISpriteEffects owner,float editorDelta)
        {
            if(renderer==null)return;
            if(owner.GetComponent<ModularUIParticles>()!=null){Release();return;}
            if(!Application.isPlaying && !owner.animateInEditor)return;
            Tick(Application.isPlaying?(currentSettings.unscaledTime?Time.unscaledDeltaTime:Time.deltaTime):editorDelta);
        }
        public bool HasWork => renderer!=null && currentSettings!=null &&
            (renderer.simulation.particles.Count>0 || (renderer.simulation.emitting &&
              (currentSettings.loop || renderer.simulation.elapsed<Mathf.Max(.01f,currentSettings.duration))));
        public bool IsPaused => paused;
        public bool IsVisible => renderer!=null && renderer.canvas!=null && renderer.canvas.isActiveAndEnabled && !renderer.canvasRenderer.cull;
        public int ParticleCount => renderer==null?0:renderer.simulation.particles.Count;
        public void Tick(float dt)
        {
            if(paused || !HasWork || dt<=0)return;
            pending+=dt;
            if(pending<UIEffectsQuality.Interval)return;
            dt=pending;pending=0;
            renderer.simulation.Step(currentSettings,renderer.rectTransform.rect,dt);renderer.SetVerticesDirty();
        }
        public void StopEmission(){if(renderer!=null){renderer.simulation.emitting=false;renderer.SetVerticesDirty();}}
        public void Clear(){if(renderer!=null){renderer.simulation.emitting=false;renderer.simulation.particles.Clear();renderer.SetVerticesDirty();}}
        public void Pause(){paused=true;}
        public void Resume(){paused=false;}
        public void Restart(){if(renderer!=null && currentSettings!=null){renderer.simulation.Reset(currentSettings,renderer.rectTransform.rect);pending=0;paused=false;renderer.SetVerticesDirty();}}
        public void Release()
        {
            if(renderer!=null){var go=renderer.gameObject;go.SetActive(false);if(Application.isPlaying)Object.Destroy(go);else Object.DestroyImmediate(go);}
            pending=0;renderer=null;current=null;currentSettings=null;paused=false;
        }
    }
}
