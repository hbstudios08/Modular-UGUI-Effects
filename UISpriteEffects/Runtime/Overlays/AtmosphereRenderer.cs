using UnityEngine;

namespace ModularUIEffects
{
    public sealed class AtmosphereRenderer
    {
        AtmosphereGraphic graphic;
        float pending;
        VolumetricLightEffect lastRays;
        LightningEffect lastLightning;
        public void Sync(UISpriteEffects owner)
        {
            var rays=owner.Get<VolumetricLightEffect>();var lightning=owner.Get<LightningEffect>();
            if(!owner.ShouldRender || !owner.gameObject.scene.IsValid() || ((rays==null||!rays.enabled)&&(lightning==null||!lightning.enabled))){Release();return;}
            if(graphic==null)
            {
                var go=new GameObject("[generated] UI Atmosphere",typeof(RectTransform),typeof(CanvasRenderer),typeof(AtmosphereGraphic));
                go.hideFlags=HideFlags.HideAndDontSave;
                var rect=(RectTransform)go.transform;rect.SetParent(owner.transform,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.pivot=owner.TargetRect.pivot;rect.offsetMin=rect.offsetMax=Vector2.zero;
                graphic=go.GetComponent<AtmosphereGraphic>();graphic.raycastTarget=false;
            }
            if(lastRays!=rays||lastLightning!=lightning)graphic.elapsed=0;
            lastRays=rays;lastLightning=lightning;graphic.rays=rays;graphic.lightning=lightning;graphic.SetVerticesDirty();
        }
        public void Tick(UISpriteEffects owner,float dt)
        {
            if(graphic==null||!owner.ShouldRender||(!Application.isPlaying&&!owner.animateInEditor))return;
            pending+=dt; if(pending<UIEffectsQuality.Interval)return;
            graphic.elapsed+=Mathf.Clamp(pending,0,.1f);pending=0;graphic.SetVerticesDirty();
        }
        public void Restart(){if(graphic!=null){graphic.elapsed=0;graphic.SetVerticesDirty();}}
        public void Release()
        {
            if(graphic!=null){var go=graphic.gameObject;go.SetActive(false);if(Application.isPlaying)Object.Destroy(go);else Object.DestroyImmediate(go);}
            pending=0;graphic=null;lastRays=null;lastLightning=null;
        }
    }
}
