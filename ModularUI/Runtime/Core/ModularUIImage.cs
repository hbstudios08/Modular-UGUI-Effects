using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    public enum ModularImageMode { Auto, Baked, LiveEffects, Hybrid }

    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Image))]
    [AddComponentMenu("UI/Effects/Modular UI Image")]
    public sealed class ModularUIImage : MonoBehaviour
    {
        public ModularImageMode mode = ModularImageMode.Auto;
        public Sprite normalSprite;
        [UnityEngine.Serialization.FormerlySerializedAs("tintableSprite")] public Sprite bakedSprite;
        public PulseEffect pulse = new PulseEffect { enabled = false };
        public DissolveEffect dissolve = new DissolveEffect { enabled = false };
        [SerializeField, HideInInspector] UIBakedSprite tintBackend;
        [SerializeField, HideInInspector] UISpriteEffects liveBackend;
        [SerializeField, HideInInspector] bool initialized;
        public UIBakedSprite Baked => tintBackend;
        public UISpriteEffects LiveEffects => liveBackend;
        public bool Initialized => initialized && tintBackend && liveBackend;
        public string Status { get; private set; }
        public ModularImageMode ActiveMode { get; private set; }
        public static bool LooksLikeMask(Sprite sprite) => sprite && sprite.name.EndsWith("_TintMask", System.StringComparison.OrdinalIgnoreCase);
        public ModularImageMode ResolveMode()
        {
            if (mode != ModularImageMode.Auto) return mode;
            var image = GetComponent<Image>();
            bool mask = image.sprite && (image.sprite == bakedSprite || LooksLikeMask(image.sprite));
            if (!image.sprite) mask = bakedSprite && !normalSprite;
            return mask ? ((pulse != null && pulse.enabled) || (dissolve != null && dissolve.enabled) ? ModularImageMode.Hybrid : ModularImageMode.Baked) : ModularImageMode.LiveEffects;
        }
        public void BindBackends(UIBakedSprite tint, UISpriteEffects live, bool preferTint)
        {
            tintBackend = tint; liveBackend = live;
            var image = GetComponent<Image>();
            if (preferTint || LooksLikeMask(image.sprite)) bakedSprite = image.sprite;
            else normalSprite = image.sprite;
            initialized = tint && live;
            Refresh();
        }
        void OnEnable() { if (Initialized) Refresh(); }
        void OnDestroy()
        {
            if(tintBackend) tintBackend.hideFlags &= ~HideFlags.HideInInspector;
            if(liveBackend) liveBackend.hideFlags &= ~HideFlags.HideInInspector;
        }
        void OnDisable()
        {
            if (!Initialized) return;
            tintBackend.ClearHybrid();
            tintBackend.enabled = false; liveBackend.enabled = false;
        }
        public void SetMode(ModularImageMode value) { mode=value; Refresh(); }
        public void SetSource(Sprite value, bool mask)
        {
            if(mask) bakedSprite=value; else normalSprite=value;
            if(mode==ModularImageMode.Auto)
            {
                var image=GetComponent<Image>();
                image.overrideSprite=null; image.sprite=value;
            }
            Refresh();
        }
        public void CaptureCurrentSource()
        {
            if (!Initialized) return;
            var sprite = GetComponent<Image>().sprite;
            if (ActiveMode == ModularImageMode.LiveEffects) normalSprite = sprite;
            else bakedSprite = sprite;
        }
        public void Refresh()
        {
            if (!Initialized || !isActiveAndEnabled) return;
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
            Status = null;
            if (live)
            {
                tintBackend.ClearHybrid(); tintBackend.enabled = false;
            }
            else liveBackend.enabled = false;
            if (image.sprite != source)
            {
                image.overrideSprite = null; image.sprite = source;
                if (image.type == Image.Type.Simple || image.type == Image.Type.Sliced)
                    image.type = source && source.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            }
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
