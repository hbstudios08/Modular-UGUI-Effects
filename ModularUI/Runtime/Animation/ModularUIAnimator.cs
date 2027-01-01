using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ModularUIEffects
{
    public enum UIAnimationPreset { Fade, Scale, Slide, Pop, Bounce, Pulse, Shake, Rotate }
    public enum UIAnimationTrigger { Manual, OnEnable, OnButtonClick }
    public enum UIAnimationEase { Linear, EaseIn, EaseOut, EaseInOut }

    /// <summary>Animates a UI object's own transform and optional CanvasGroup. No Update loop.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("UI/Modular UI Animator")]
    public sealed class ModularUIAnimator : MonoBehaviour
    {
        [SerializeField] UIAnimationPreset preset = UIAnimationPreset.Pop;
        [SerializeField] UIAnimationTrigger trigger = UIAnimationTrigger.Manual;
        [SerializeField] UIAnimationEase easing = UIAnimationEase.EaseOut;
        [SerializeField, Min(.01f)] float duration = .3f;
        [SerializeField, Min(0)] float delay;
        [SerializeField] bool unscaledTime = true;
        [SerializeField] bool loop;
        [SerializeField, Min(0)] float loopInterval = .3f;
        [SerializeField, Range(0, 2)] float startScale = .8f;
        [SerializeField, Range(0, .8f)] float pulseAmount = .1f;
        [SerializeField] Vector2 slideOffset = new Vector2(0, -80);
        [SerializeField, Min(0)] float shakeAmount = 12;
        [SerializeField, Range(1, 10)] int shakeCycles = 3;
        [SerializeField] float rotationAngle = -20;
        [SerializeField] bool fadeWithMotion;
        [SerializeField] UnityEvent onCompleted = new UnityEvent();

        RectTransform rect;
        CanvasGroup group;
        Button button;
        Coroutine routine;
        bool hasBaseline, changesScale, changesPosition, changesRotation, changesAlpha;
        Vector3 originalScale;
        Vector2 originalPosition;
        Quaternion originalRotation;
        float originalAlpha;
        bool originalBlocksRaycasts, originalInteractable;
        bool interactionChanged;

        public bool IsPlaying => routine != null;
        public UnityEvent OnCompleted => onCompleted;
        public UIAnimationPreset Preset { get => preset; set => preset = value; }
        public UIAnimationTrigger Trigger { get => trigger; set => trigger = value; }
        // Optional runtime designer API; existing serialized settings and Play behavior unchanged.
        public void ConfigureTiming(float seconds,float wait,UIAnimationEase ease,bool repeat,float interval)
        {
            Stop();
            duration=Mathf.Max(.01f,seconds);delay=Mathf.Max(0,wait);easing=ease;loop=repeat;loopInterval=Mathf.Max(0,interval);
        }


        void OnEnable()
        {
            rect = (RectTransform)transform;
            button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(HandleButtonClick);
            if (trigger == UIAnimationTrigger.OnEnable) Play();
        }

        void OnDisable()
        {
            if (button != null) button.onClick.RemoveListener(HandleButtonClick);
            button = null;
            Stop();
        }

        void HandleButtonClick()
        {
            if (trigger == UIAnimationTrigger.OnButtonClick) Play();
        }

        /// <summary>Play an entrance or feedback animation using the configured preset.</summary>
        public void Play() => Begin(false, false);
        public void PlayIn() => Begin(false, false);
        /// <summary>Play a reversed entrance and retain its end pose until Stop or PlayIn.</summary>
        public void PlayOut() => Begin(true, false);
        /// <summary>Animate first, then deactivate the GameObject. Its baseline is restored on disable.</summary>
        public void PlayOutAndHide() => Begin(true, true);

        public void Stop()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            RestoreBaseline();
        }

        void Begin(bool reverse, bool hide)
        {
            if (!isActiveAndEnabled) return;
            Stop();
            if (rect == null) rect = (RectTransform)transform;
            // Snapshot settings controlling channels, so editing a preset mid-play cannot
            // accidentally write or restore values for an unrelated channel.
            var mode = preset;
            bool feedback = mode == UIAnimationPreset.Pulse || mode == UIAnimationPreset.Shake;
            changesScale = mode == UIAnimationPreset.Scale || mode == UIAnimationPreset.Pop ||
                           mode == UIAnimationPreset.Bounce || mode == UIAnimationPreset.Pulse;
            changesPosition = mode == UIAnimationPreset.Slide || mode == UIAnimationPreset.Shake;
            changesRotation = mode == UIAnimationPreset.Rotate;
            changesAlpha = mode == UIAnimationPreset.Fade || (fadeWithMotion && !feedback) || (reverse && feedback);
            group = GetComponent<CanvasGroup>();
            if (changesAlpha && group == null) group = gameObject.AddComponent<CanvasGroup>();
            originalScale = rect.localScale;
            originalPosition = rect.anchoredPosition;
            originalRotation = rect.localRotation;
            if (group != null)
            {
                originalAlpha = group.alpha;
                originalBlocksRaycasts = group.blocksRaycasts;
                originalInteractable = group.interactable;
            }
            hasBaseline = true;
            routine = StartCoroutine(Animate(mode, reverse, hide, reverse ? false : loop));
        }

        IEnumerator Animate(UIAnimationPreset mode, bool reverse, bool hide, bool repeat)
        {
            float time = Mathf.Max(.01f, duration);
            float wait = Mathf.Max(0, delay);
            Apply(mode, 0, reverse);
            // Always yield before completion: Begin must have assigned the coroutine handle.
            yield return null;
            while (wait > 0)
            {
                wait -= Delta();
                if (wait > 0) yield return null;
            }

            do
            {
                float elapsed = 0;
                while (elapsed < time)
                {
                    elapsed = Mathf.Min(time, elapsed + Delta());
                    Apply(mode, elapsed / time, reverse);
                    if (elapsed < time) yield return null;
                }
                if (!repeat) break;
                float rest = Mathf.Max(0, loopInterval);
                // At least one frame per cycle even with a zero interval.
                yield return null;
                while (rest > 0)
                {
                    rest -= Delta();
                    if (rest > 0) yield return null;
                }
                Apply(mode, 0, reverse);
            } while (repeat);

            routine = null;
            if (reverse)
            {
                // A fully transparent group otherwise still intercepts UI input.
                if (changesAlpha && group != null)
                {
                    group.blocksRaycasts = false;
                    group.interactable = false;
                    interactionChanged = true;
                }
                if (hide) gameObject.SetActive(false);
            }
            else RestoreBaseline();
            onCompleted?.Invoke();
        }

        float Delta() => unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

        void Apply(UIAnimationPreset mode, float t, bool reverse)
        {
            float p = reverse ? 1 - t : t;
            float e = EvaluateEase(easing, p);
            if (changesScale)
            {
                float f = 1;
                switch (mode)
                {
                    case UIAnimationPreset.Pulse: f = 1 + pulseAmount * Mathf.Sin(Mathf.PI * t); break;
                    case UIAnimationPreset.Pop: f = Mathf.LerpUnclamped(startScale, 1, BackOut(p)); break;
                    case UIAnimationPreset.Bounce: f = Mathf.Lerp(startScale, 1, BounceOut(p)); break;
                    default: f = Mathf.Lerp(startScale, 1, e); break;
                }
                rect.localScale = originalScale * f;
            }
            if (changesPosition)
            {
                Vector2 offset = mode == UIAnimationPreset.Shake
                    ? Vector2.right * (shakeAmount * Mathf.Sin(t * shakeCycles * 2 * Mathf.PI) * Mathf.Sin(t * Mathf.PI))
                    : slideOffset * (1 - e);
                rect.anchoredPosition = originalPosition + offset;
            }
            if (changesRotation)
                rect.localRotation = originalRotation * Quaternion.Euler(0, 0, rotationAngle * (1 - e));
            if (changesAlpha && group != null)
                group.alpha = originalAlpha * (reverse && (mode == UIAnimationPreset.Pulse || mode == UIAnimationPreset.Shake) ? 1 - t : e);
        }

        void RestoreBaseline()
        {
            if (!hasBaseline) return;
            if (rect != null)
            {
                if (changesScale) rect.localScale = originalScale;
                if (changesPosition) rect.anchoredPosition = originalPosition;
                if (changesRotation) rect.localRotation = originalRotation;
            }
            if (group != null)
            {
                if (changesAlpha) group.alpha = originalAlpha;
                if (interactionChanged)
                {
                    group.blocksRaycasts = originalBlocksRaycasts;
                    group.interactable = originalInteractable;
                }
            }
            interactionChanged = false;
            hasBaseline = false;
        }

        public static float EvaluateEase(UIAnimationEase style, float value)
        {
            float t = Mathf.Clamp01(value);
            switch (style)
            {
                case UIAnimationEase.EaseIn: return t * t;
                case UIAnimationEase.EaseOut: return 1 - (1 - t) * (1 - t);
                case UIAnimationEase.EaseInOut: return t * t * (3 - 2 * t);
                default: return t;
            }
        }

        static float BackOut(float t)
        {
            if (t <= 0 || t >= 1) return Mathf.Clamp01(t);
            float x = t - 1;
            return 1 + 2.70158f * x * x * x + 1.70158f * x * x;
        }

        static float BounceOut(float t)
        {
            const float n = 7.5625f, d = 2.75f;
            if (t < 1/d) return n*t*t;
            if (t < 2/d) { t -= 1.5f/d; return n*t*t+.75f; }
            if (t < 2.5f/d) { t -= 2.25f/d; return n*t*t+.9375f; }
            t -= 2.625f/d; return n*t*t+.984375f;
        }
    }
}
