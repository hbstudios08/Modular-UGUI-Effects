using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ModularUIEffects;
using Object = UnityEngine.Object;

namespace ModularUISprites
{
    internal static class AnimatorValidation
    {
        internal static void Validate()
        {
            foreach (UIAnimationEase ease in Enum.GetValues(typeof(UIAnimationEase)))
            {
                Require(Mathf.Approximately(ModularUIAnimator.EvaluateEase(ease, 0), 0), "Ease start");
                Require(Mathf.Approximately(ModularUIAnimator.EvaluateEase(ease, 1), 1), "Ease end");
                float previous = 0;
                for (int i = 1; i <= 100; i++)
                {
                    float next = ModularUIAnimator.EvaluateEase(ease, i/100f);
                    Require(next >= previous && next <= 1, "Ease monotonic");
                    previous = next;
                }
            }
            Debug.Log("Modular UI Animator: easing checks passed.");
            if (!Application.isPlaying)
                Debug.Log("Enter Play Mode and run validation again to check lifecycle, callbacks and baseline restoration.");
            else new PlayCheck().Start();
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Animator validation: " + message);
        }

        sealed class PlayCheck
        {
            GameObject go;
            ModularUIAnimator animator;
            RectTransform rect;
            CanvasGroup group;
            Button button;
            int step, completed;
            double deadline;
            readonly Vector3 scale = new Vector3(1.2f, .9f, 1);
            readonly Vector2 position = new Vector2(35, -12);

            public void Start()
            {
                try
                {
                    go = new GameObject("Temporary Animator Validation", typeof(RectTransform), typeof(CanvasGroup), typeof(Button));
                    go.hideFlags = HideFlags.HideAndDontSave;
                    rect = go.GetComponent<RectTransform>();
                    group = go.GetComponent<CanvasGroup>();
                    button = go.GetComponent<Button>();
                    rect.localScale = scale;
                    rect.anchoredPosition = position;
                    group.alpha = .65f;
                    animator = go.AddComponent<ModularUIAnimator>();
                    var settings = new SerializedObject(animator);
                    settings.FindProperty("duration").floatValue = .05f;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    animator.OnCompleted.AddListener(() => completed++);
                    animator.Preset = UIAnimationPreset.Fade;
                    animator.PlayIn();
                    Require(animator.IsPlaying && group.alpha < .01f, "Fade begins immediately");
                    deadline = EditorApplication.timeSinceStartup + 8;
                    EditorApplication.update += Tick;
                }
                catch (Exception e) { Finish(e); }
            }

            void Tick()
            {
                try
                {
                    if (!Application.isPlaying) { Finish(null, false); return; }
                    Require(go != null && EditorApplication.timeSinceStartup < deadline, "Play test timed out");
                    if (animator.IsPlaying) return;
                    switch (step++)
                    {
                        case 0:
                            Require(completed == 1 && Mathf.Approximately(group.alpha, .65f), "Fade restores authored alpha");
                            animator.PlayOut();
                            break;
                        case 1:
                            Require(completed == 2 && group.alpha < .001f && !group.blocksRaycasts, "Exit pose and raycast state");
                            animator.Stop();
                            Require(Mathf.Approximately(group.alpha, .65f) && group.blocksRaycasts, "Reset restores exit state");
                            animator.Preset = UIAnimationPreset.Slide;
                            animator.Play();
                            Require(rect.anchoredPosition != position, "Slide applied");
                            animator.Stop();
                            Require(rect.anchoredPosition == position && completed == 2, "Stop restores position without callback");
                            animator.Preset = UIAnimationPreset.Pop;
                            animator.Trigger = UIAnimationTrigger.OnButtonClick;
                            button.onClick.Invoke();
                            Require(animator.IsPlaying, "Button trigger started");
                            break;
                        case 2:
                            Require(completed == 3 && rect.localScale == scale, "Button feedback completed once");
                            animator.PlayOutAndHide();
                            break;
                        case 3:
                            Require(!go.activeSelf && completed == 4 && rect.localScale == scale, "Exit deactivated and restored");
                            go.SetActive(true);
                            button.onClick.Invoke();
                            Require(animator.IsPlaying, "Button subscription restored after enable");
                            break;
                        case 4:
                            Require(completed == 5 && rect.localScale == scale, "No duplicate callbacks after enable");
                            Finish(null);
                            break;
                    }
                }
                catch (Exception e) { Finish(e); }
            }

            void Finish(Exception failure, bool report = true)
            {
                EditorApplication.update -= Tick;
                if (go != null) Object.DestroyImmediate(go);
                if (failure != null) Debug.LogException(failure);
                else if (report) Debug.Log("Modular UI Animator: Play Mode lifecycle checks passed.");
            }
        }
    }
}
