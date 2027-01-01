using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ModularUIEffects
{
    internal static class ParticleValidation
    {
        internal static void Validate()
        {
            if(Application.isPlaying){Debug.LogWarning("Run particle validation in Edit Mode.");return;}
            GameObject canvas=null;
            try
            {
                foreach(string id in new[]{"bubbles","confetti","energy_aura","golden_border_trail","golden_mist","magic","purple_smoke","rain","snow","sparks","twinkling_stars","white_smoke"})
                {
                    var asset=Resources.Load<TextAsset>("ModularUI/Particles/"+id);
                    if(asset==null || !ModularUIParticles.TryReadPreset(asset.text,out var parsed) || parsed.id!=id)
                        throw new InvalidOperationException("Invalid particle preset: "+id);
                    if(!ModularUIParticles.TryReadPreset(JsonUtility.ToJson(parsed),out var copy) || JsonUtility.ToJson(parsed)!=JsonUtility.ToJson(copy))
                        throw new InvalidOperationException("Particle preset round trip failed: "+id);
                }
                if(ModularUIParticles.TryReadPreset("{\"version\":1,\"modules\":[]}",out _))
                    throw new InvalidOperationException("Effect JSON accepted as a particle preset.");
                var legacyData=EffectPresetData.Read(EffectPresetData.Write(new SpriteEffectModule[]{new ParticleEffect()}));
                if(!(legacyData.Single() is ParticleEffect))
                    throw new InvalidOperationException("Legacy serialized module ID was lost.");
                canvas=new GameObject("Particle Validation (temporary)",typeof(RectTransform),typeof(Canvas));
                canvas.hideFlags=HideFlags.HideAndDontSave;
                var go=new GameObject("Independent Emitter",typeof(RectTransform));
                go.transform.SetParent(canvas.transform,false);
                ((RectTransform)go.transform).sizeDelta=new Vector2(200,100);
                var component=go.AddComponent<ModularUIParticles>();
                component.previewInEditor=true;
                if(!component.PlayPreset("confetti") || go.GetComponent<UISpriteEffects>()!=null || go.GetComponent<Image>()!=null)
                    throw new InvalidOperationException("Standalone component unexpectedly requires an image.");
                var graphic=go.GetComponentInChildren<UIParticleGraphic>();
                if(graphic==null || graphic.raycastTarget || !graphic.GetComponent<LayoutElement>().ignoreLayout)
                    throw new InvalidOperationException("Emitter should not intercept input or affect parent layouts.");
                component.Pause();
                if(!component.IsPaused)throw new InvalidOperationException("Pause failed.");
                component.Resume();
                if(component.IsPaused)throw new InvalidOperationException("Resume failed.");
                component.Clear();
                if(go.GetComponentInChildren<UIParticleGraphic>(true)!=null)
                    throw new InvalidOperationException("Clear failed to release the renderer.");
                component.Play();
                component.enabled=false;
                if(go.GetComponentInChildren<UIParticleGraphic>(true)!=null)
                    throw new InvalidOperationException("Disable failed to release the renderer.");
                Debug.Log("Modular UI Particles: 12 preset round trips, legacy JSON and standalone lifecycle checks passed. Visual playback still requires a Canvas test.");
            }
            catch(Exception e){Debug.LogException(e);}
            finally{if(canvas!=null)Object.DestroyImmediate(canvas);}
        }
    }
}
