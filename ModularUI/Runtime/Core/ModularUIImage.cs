using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ModularUIEffects
{
    public enum ModularImageMode { Baked = 1, LiveEffects = 2, Hybrid = 3 }

    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("UI/Effects/Modular UI Image")]
    public sealed class ModularUIImage : MonoBehaviour
    {
        public ModularImageMode mode = ModularImageMode.LiveEffects;
        public Sprite normalSprite;
        [UnityEngine.Serialization.FormerlySerializedAs("tintableSprite")] public Sprite bakedSprite;
        public PulseEffect pulse = new PulseEffect { enabled = false };
        public DissolveEffect dissolve = new DissolveEffect { enabled = false };
        [SerializeField, HideInInspector] UIBakedSprite tintBackend;
        [SerializeField, HideInInspector] UISpriteEffects liveBackend;
        [SerializeField, HideInInspector] bool initialized;
        public UIBakedSprite Baked => tintBackend;
        public UISpriteEffects LiveEffects => liveBackend;
        [SerializeField, HideInInspector] UIBakedText textBackend;
        public UIBakedText BakedText => textBackend;
        public bool IsText => !GetComponent<Image>() && GetComponent<TextMeshProUGUI>();
        public bool Initialized => initialized && liveBackend && (IsText ? (bool)textBackend : (bool)tintBackend);
        public string Status { get; private set; }
        public ModularImageMode ActiveMode { get; private set; }
        public static bool LooksLikeMask(Sprite sprite) => sprite && sprite.name.EndsWith("_TintMask", System.StringComparison.OrdinalIgnoreCase);
        public ModularImageMode ResolveMode()
        {
            if (mode == ModularImageMode.Baked || mode == ModularImageMode.LiveEffects || mode == ModularImageMode.Hybrid) return mode;
            if (IsText) return textBackend && textBackend.enabled ? ModularImageMode.Baked : ModularImageMode.LiveEffects;
            var image = GetComponent<Image>();
            return image && image.sprite && (image.sprite==bakedSprite || LooksLikeMask(image.sprite)) ? ((pulse!=null && pulse.enabled)||(dissolve!=null && dissolve.enabled)?ModularImageMode.Hybrid:ModularImageMode.Baked) : ModularImageMode.LiveEffects;
        }
        public void BindTextBackends(UIBakedText baked, UISpriteEffects live, bool preferBaked)
        {
            textBackend = baked; liveBackend = live; initialized = baked && live;
            mode = preferBaked ? ModularImageMode.Baked : ModularImageMode.LiveEffects;
            Refresh();
        }
        public void BindBackends(UIBakedSprite tint, UISpriteEffects live, bool preferTint)
        {
            tintBackend = tint; liveBackend = live;
            var image = GetComponent<Image>();
            if (preferTint || LooksLikeMask(image.sprite)) bakedSprite = image.sprite;
            else normalSprite = image.sprite;
            initialized = tint && live;
            mode = preferTint ? ModularImageMode.Baked : ModularImageMode.LiveEffects;
            Refresh();
        }
        void OnEnable() { if (Initialized) Refresh(); }
        void OnDestroy()
        {
            if(textBackend) textBackend.hideFlags &= ~HideFlags.HideInInspector;
            if(tintBackend) tintBackend.hideFlags &= ~HideFlags.HideInInspector;
            if(liveBackend) liveBackend.hideFlags &= ~HideFlags.HideInInspector;
        }
        void OnDisable()
        {
            if (!Initialized) return;
            if(textBackend) textBackend.enabled = false;
            if(tintBackend) { tintBackend.ClearHybrid(); tintBackend.enabled = false; }
            liveBackend.enabled = false;
        }
        public static bool ValidateSources(ModularImageMode value, Sprite normal, Sprite mask, out string reason)
        {
            reason=null;
            if(value!=ModularImageMode.Baked && value!=ModularImageMode.LiveEffects && value!=ModularImageMode.Hybrid) { reason="Invalid mode."; return false; }
            if(value==ModularImageMode.LiveEffects)
            {
                if(!normal || LooksLikeMask(normal))reason="Assign a normal source sprite.";
            }
            else if(!mask || (normal && mask==normal))reason="Assign a separate baked RGB mask.";
            else
            {
                var baked=Resources.Load<Shader>("ModularUI/BakedSprite");
                if(!baked || !baked.isSupported)reason="Baked shader unavailable.";
                if(value==ModularImageMode.Hybrid)
                {
                    var hybrid=Resources.Load<Shader>("ModularUI/HybridSprite");
                    if(!hybrid || !hybrid.isSupported)reason="Hybrid shader unavailable.";
                }
            }
            return reason==null;
        }
        public bool CanUseBakedText()
        {
            var shader=Resources.Load<Shader>("ModularUI/BakedTextSDF");
            var text=GetComponent<TextMeshProUGUI>();
            return shader && shader.isSupported && text && text.fontSharedMaterial && text.fontSharedMaterial.HasProperty("_GradientScale");
        }
        public void SetMode(ModularImageMode value)
        {
            if(!Initialized) { Status="Initialize the controller first."; return; }
            if(IsText)
            {
                if(value!=ModularImageMode.Baked && value!=ModularImageMode.LiveEffects) { Status="Text supports Baked and Live Effects."; return; }
                if(value==ModularImageMode.Baked && !CanUseBakedText()) { Status="Baked text shader unavailable."; return; }
                mode=value; Refresh(); return;
            }
            if(!ValidateSources(value,normalSprite,bakedSprite,out var reason)) { Status=reason; return; }
            if(liveBackend && liveBackend.IsBaked) { Status="Restore the baked live effects before switching modes."; return; }
            mode=value; Refresh();
        }
        public void SetSource(Sprite value, bool mask)
        {
            if(mask) bakedSprite=value; else normalSprite=value;
            Refresh();
        }
        public void CaptureCurrentSource()
        {
            if (!Initialized || IsText) return;
            var sprite = GetComponent<Image>().sprite;
            if (ActiveMode == ModularImageMode.LiveEffects) normalSprite = sprite;
            else bakedSprite = sprite;
        }
        public void Refresh()
        {
            if (!Initialized || !enabled) return;
            mode = ResolveMode();
            if(IsText)
            {
                if(mode==ModularImageMode.Hybrid) mode=ModularImageMode.Baked;
                if(mode==ModularImageMode.Baked && !CanUseBakedText()) { Status="Baked text requires a supported SDF shader and font material."; return; }
                bool useLive=mode==ModularImageMode.LiveEffects;
                if(useLive) { textBackend.enabled=false; liveBackend.enabled=gameObject.activeInHierarchy; if(liveBackend.enabled)liveBackend.Refresh(); }
                else { liveBackend.enabled=false; textBackend.enabled=gameObject.activeInHierarchy; if(textBackend.enabled)textBackend.Refresh(); }
                ActiveMode=mode; Status=null; return;
            }
            var image = GetComponent<Image>();
            var next = ResolveMode();
            bool live = next == ModularImageMode.LiveEffects;
            var source = live ? normalSprite : bakedSprite;
            if (!source && !live)
            {
                Status = live ? "Assign a normal source sprite." : "Assign a baked RGB mask.";
                return;
            }
            if (live && LooksLikeMask(source)) { Status = "An RGB mask cannot be used as a normal sprite."; return; }
            if (!live && source == normalSprite && normalSprite) { Status = "Assign a separate RGB mask for baked rendering."; return; }
            if (liveBackend.IsBaked) { Status = "Restore the baked live effects before switching modes."; return; }
            if (!live && !ValidateSources(next,normalSprite,bakedSprite,out var reason)) { Status=reason; return; }
            Status = null;
            if (live)
            {
                tintBackend.RestoreOptimizedOutlineCenter();
                tintBackend.ClearHybrid(); tintBackend.enabled = false;
            }
            else liveBackend.enabled = false;
            if (image.sprite != source)
            {
                bool circularBefore=ModularUIRangeControl.IsRadialShape(image.sprite);
                image.overrideSprite = null; image.sprite = source;
                if (image.type == Image.Type.Simple || image.type == Image.Type.Sliced)
                    image.type = source && source.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
                if(!live && (circularBefore || ModularUIRangeControl.IsRadialShape(source)))image.preserveAspect=ModularUIRangeControl.IsRadialShape(source);
                if(!live)tintBackend.RestoreOutlineCenterIfIncompatible();
            }
            if(!live && TryGetComponent<ModularUIRangeControl>(out var range))range.SynchronizeBakedShape(source);
            if (!gameObject.activeInHierarchy) { tintBackend.enabled=false; liveBackend.enabled=false; ActiveMode=next; return; }
            if (live) { liveBackend.enabled = true; liveBackend.Refresh(); }
            else
            {
                tintBackend.enabled = true;
                if (next == ModularImageMode.Hybrid) tintBackend.ConfigureHybrid(pulse, dissolve);
                else tintBackend.ClearHybrid();
                tintBackend.Refresh();
            }
            if(live) normalSprite=source; else bakedSprite=source;
            ActiveMode = next;
            image.SetAllDirty();
        }
    }
}
