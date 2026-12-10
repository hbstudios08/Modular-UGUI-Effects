using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    public static class UIEffectsOptimization
    {
        public static void BakeAll(UISpriteEffects[] effects)
        {
            if (!EditorUtility.DisplayDialog("Bake static UI", "Bake visible static Images at their current UI size. Outer effects are clipped to the Image rectangle; resizing changes the appearance. Original sprite and modules are retained. Continue?", "Bake", "Cancel")) return;
            if (!AssetDatabase.IsValidFolder("Assets/ModularUIBaked")) AssetDatabase.CreateFolder("Assets", "ModularUIBaked");
            foreach (var e in effects)
            {
                try { Bake(e); }
                catch (Exception ex) { Debug.LogWarning(e.name + ": " + ex.Message,e); }
            }
        }
        static void Bake(UISpriteEffects e)
        {
            var i=e.Target;
            if(i==null || e.IsBaked || !e.ShouldRender || !e.SpatialSupported || i.canvas==null || !i.isActiveAndEnabled || i.canvasRenderer.cull || e.shaderOverride!=null || i.overrideSprite!=i.sprite || i.GetComponent<Mask>()!=null || i.preserveAspect || i.useSpriteMesh || (i.type!=Image.Type.Simple && (i.type!=Image.Type.Sliced || !i.fillCenter)) || e.effectScalingMode!=EffectScalingMode.UILayoutUnits) throw new InvalidOperationException("Unsupported bake target: use a visible Simple or filled Sliced Image, UI Layout Units, no sprite override, preserve aspect, custom shader or Mask.");
            if (e.modules!=null && e.modules.Any(m=>m!=null && m.enabled && (m.Animated || m is ParticleEffect || m is VolumetricLightEffect || m is LightningEffect || m is LiquidGlassEffect))) throw new InvalidOperationException("Disable animated/overlay/glass modules before baking.");
            var selectable=i.GetComponentInParent<Selectable>();
            if(selectable!=null && selectable.targetGraphic==i && selectable.transition==Selectable.Transition.SpriteSwap) throw new InvalidOperationException("Sprite Swap transition cannot be baked safely.");
            e.Refresh(); Canvas.ForceUpdateCanvases();
            string name=string.Concat(e.name.Select(c=>char.IsLetterOrDigit(c)||c=='_'?c:'_'));
            string path=AssetDatabase.GenerateUniqueAssetPath("Assets/ModularUIBaked/"+name+".png");
            SpriteEffectsBaker.Bake(e,path,e.AnimationTime,true);
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(sprite==null) throw new InvalidOperationException("Baked sprite import failed.");
            Undo.RecordObjects(new UnityEngine.Object[]{e,i},"Bake and optimize UI");
            e.originalSprite=i.sprite;e.originalImageType=i.type;e.originalImageColor=i.color;e.originalMaterial=i.material;e.originalPreserveAspect=i.preserveAspect;e.originalUseSpriteMesh=i.useSpriteMesh;e.originalExpand=e.expandSimpleMesh;
            e.bakedSprite=sprite;i.sprite=sprite;i.type=Image.Type.Simple;i.color=Color.white;i.material=null;i.preserveAspect=false;i.useSpriteMesh=false;e.expandSimpleMesh=false;
            e.Refresh();Mark(e,i);
        }
        public static void RestoreAll(UISpriteEffects[] effects)
        {
            foreach(var e in effects)
            {
                var i=e.Target;if(i==null||!e.IsBaked)continue;
                Undo.RecordObjects(new UnityEngine.Object[]{e,i},"Restore dynamic UI");
                i.sprite=e.originalSprite;i.type=e.originalImageType;i.color=e.originalImageColor;i.material=e.originalMaterial;i.preserveAspect=e.originalPreserveAspect;i.useSpriteMesh=e.originalUseSpriteMesh;e.expandSimpleMesh=e.originalExpand;e.bakedSprite=null;e.Refresh();Mark(e,i);
            }
        }
        static void Mark(UISpriteEffects e, Image i)
        {
            EditorUtility.SetDirty(e);EditorUtility.SetDirty(i);PrefabUtility.RecordPrefabInstancePropertyModifications(e);PrefabUtility.RecordPrefabInstancePropertyModifications(i);
            if(e.gameObject.scene.IsValid())EditorSceneManager.MarkSceneDirty(e.gameObject.scene);
        }
        [MenuItem("Tools/Modular UI/Performance Analyzer")]
        static void Analyze()
        {
            var all=Resources.FindObjectsOfTypeAll<UISpriteEffects>().Where(e=>e.gameObject.scene.IsValid()).ToArray();
            var live=all.Where(e=>e.ShouldRender).ToArray();
            Debug.Log("V9 edge modes: " + live.Count(e=>e.edgeRenderingMode==EdgeRenderingMode.LegacyQuality) + " legacy; " + live.Count(e=>e.edgeRenderingMode==EdgeRenderingMode.Automatic) + " automatic; " + live.Count(e=>e.edgeRenderingMode==EdgeRenderingMode.OptimizedQuality) + " optimized.");
            var pooled = live.Where(e=>e.UsesSharedEffectMaterial).ToArray();
            var graphics = live.Select(e=>e.IsTextTarget ? (Graphic)e.TextTarget : e.Target).Where(g=>g!=null && g.canvasRenderer.materialCount>0).ToArray();
            var groups = graphics.GroupBy(g=>new { canvas=g.canvas, material=g.canvasRenderer.GetMaterial(0), texture=g.mainTexture }).ToArray();
            Debug.Log("V9: "+pooled.Length+" pooled effect components; "+pooled.Count(e=>e.SharedEffectMaterialUsers>1)+" using a material with multiple users; "+graphics.Length+" rendered effect graphics; "+groups.Length+" canvas/material/texture groups (not actual draw calls).");
            foreach(var group in groups.Where(g=>g.Count()>1)) Debug.Log("V9 compatible group ("+group.Count()+"): "+string.Join(", ",group.Select(g=>g.name)));
            Debug.Log("V9 render paths: "+live.Count(e=>e.UsesSharedGradient)+" shared vertex gradients; "+live.Count(e=>e.HasCachedEdgeField)+" cached outline/glow targets; "+live.Count(e=>e.UsesGpuShine)+" GPU-driven shine targets; "+live.Count(e=>e.CanUseEdgeOnly)+" edge-only compatible targets.");
            Debug.Log("Modular UI: "+all.Length+" components; "+all.Count(e=>e.IsBaked)+" baked; "+live.Count(e=>e.CanUseLite)+" live Lite Images; "+live.Count(e=>!e.CanUseLite)+" other live effects. Quality: "+UIEffectsQuality.Current);
            foreach(var e in live.Where(e=>e.modules!=null && e.modules.Any(m=>m!=null&&m.enabled&&(m is LiquidGlassEffect||m is BlurEffect||m is BezelEffect||m is ParticleEffect||m is GlowEffect)))) Debug.Log("Potential expensive effects: "+e.name,e);
        }
    }
}
