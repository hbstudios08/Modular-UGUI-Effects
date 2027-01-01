using System;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    // Bridge to the existing controls: no new runtime renderer or shared-material path.
    internal sealed partial class ModularUICreateMenu
    {
        static Control ScreenControl(ScreenElementKind kind)
        {
            switch(kind)
            {
                case ScreenElementKind.Background:
                case ScreenElementKind.Image: return Control.Image;
                case ScreenElementKind.Panel: return Control.Panel;
                case ScreenElementKind.Button: return Control.Button;
                case ScreenElementKind.Input:
                case ScreenElementKind.Password: return Control.InputField;
                case ScreenElementKind.Slider: return Control.Slider;
                case ScreenElementKind.Toggle: return Control.Toggle;
                case ScreenElementKind.Dropdown: return Control.Dropdown;
                case ScreenElementKind.ProgressBar: return Control.ProgressBar;
                case ScreenElementKind.ScrollView: return Control.ScrollView;
                default: return Control.Text;
            }
        }
        static bool ValidScreenParent(GameObject context)
            => !context || (!EditorUtility.IsPersistent(context) && context.scene.IsValid() && context.scene.isLoaded && context.activeInHierarchy && context.GetComponent<RectTransform>() && context.GetComponentInParent<Canvas>());
        static void ScreenBounds(RectTransform r, Rect b)
        {
            Undo.RecordObject(r,"Set Screen Layout");
            r.anchorMin=new Vector2(b.xMin,1-b.yMax);
            r.anchorMax=new Vector2(b.xMax,1-b.yMin);
            r.offsetMin=r.offsetMax=Vector2.zero;
            r.pivot=new Vector2(.5f,.5f);
        }
        internal static GameObject GenerateScreen(ScreenLayout layout, GameObject context, BakedPalette palette, bool projectPalette, bool animate, UIAnimationPreset animation, bool useIcons=false, MaterialSymbolStyle iconStyle=MaterialSymbolStyle.Rounded, bool filledIcons=false, ScreenShape screenShape=ScreenShape.Default, ScreenFinish screenFinish=ScreenFinish.Default)
        {
            if(!ScreenBuildAllowed || !ValidScreenParent(context)) { EditorUtility.DisplayDialog("Screen Builder","Select an active UI parent in a loaded scene (or leave Parent empty). Exit Play or Prefab Mode first.","OK");return null; }
            if(!TMP_Settings.defaultFontAsset) { EditorUtility.DisplayDialog("TextMeshPro Setup","Import TMP Essential Resources before building a screen.","OK");return null; }
            var background=layout.Background??new ScreenBackgroundSettings();
            if(!background.Valid||background.Mode==ScreenBackgroundMode.CustomSprite&&!layout.BackgroundSprite){EditorUtility.DisplayDialog("Screen Background","Choose valid background settings and a sprite.","OK");return null;}
            var buildElements=layout.Elements.Where(e=>layout.DrawLegacyBackground||e.Kind!=ScreenElementKind.Background).ToList();
            bool requiresProject=buildElements.Any(e=>ScreenAppearance.UsesProjectPalette(e,projectPalette));
            var custom=requiresProject?ModularUIThemeGenerator.DefaultPalette():null;
            if(requiresProject && custom==null){EditorUtility.DisplayDialog("Screen Builder","Save a default project palette in Palette Generator first.","OK");return null;}
            var needed=buildElements.Select(e=>ScreenControl(e.Kind)).Where(c=>c!=Control.Text).Distinct().ToArray();
            var assets=new Assets();
            bool Ready(Assets a) => needed.All(a.Complete) && buildElements.Where(e=>ScreenAppearance.NeedsMask(e,screenShape,screenFinish)).All(e=>a.Mask(ScreenAppearance.Mask(ScreenAppearance.ResolvedShape(e,screenShape))));
            if(!Ready(assets))
            {
                if(!EditorUtility.DisplayDialog("Screen Builder","Required starter shapes are missing. Generate missing default atlases?","Create Atlases","Cancel"))return null;
                var previous=Selection.objects;var active=Selection.activeObject;
                try{ModularUISprites.DefaultUIAtlasCreator.Create();}
                finally{Selection.objects=previous;if(active)Selection.activeObject=active;}
                assets=new Assets();
                if(!Ready(assets)){EditorUtility.DisplayDialog("Missing UI Shapes","Required shapes are still missing. Check the Console.","OK");return null;}
            }
            foreach(var elementPalette in buildElements.Select(e=>ScreenAppearance.PaletteFor(e,palette)).Distinct())
                foreach(var role in new[]{"Panel","Button","Input"})
                    if(!ModularPresetLibrary.LoadTintStyle(elementPalette+role)){EditorUtility.DisplayDialog("Missing Tint Style",elementPalette+role+" could not be loaded.","OK");return null;}
            if(buildElements.Any(e=>ScreenAppearance.ShowIcon(e,useIcons)))
            {
                try
                {
                    var invalid=buildElements.Where(e=>ScreenAppearance.ShowIcon(e,useIcons))
                        .FirstOrDefault(e=>!MaterialSymbolCatalog.Load(ScreenAppearance.IconStyleFor(e,iconStyle),ScreenAppearance.IconFilledFor(e,filledIcons)).Has(ScreenAppearance.IconName(e)));
                    if(invalid!=null){EditorUtility.DisplayDialog("Unknown icon","Choose a valid Material Symbol for "+invalid.Name+".","OK");return null;}
                }
                catch(Exception ex){EditorUtility.DisplayDialog("Icon catalog",ex.Message,"OK");return null;}
            }
            try
            {
                var containers=layout.Containers??new List<ScreenContainer>();
                if(containers.Count>ScreenContainerLayout.MaxContainers||containers.Any(c=>!ScreenContainerLayout.Valid(c))||containers.Select(c=>c.Id).Distinct().Count()!=containers.Count)
                    throw new InvalidOperationException("Invalid layout containers.");
                foreach(var e in buildElements)
                {
                    ScreenChildImages.Validate(e);
                    if(!string.IsNullOrEmpty(e.ContainerId)&&(e.Kind==ScreenElementKind.Background||!containers.Any(c=>c.Id==e.ContainerId)||!ScreenContainerLayout.ValidRect(e.ContainerLocalBounds)))
                        throw new InvalidOperationException("Invalid container membership.");
                }
            }
            catch(Exception ex){EditorUtility.DisplayDialog("Child Images",ex.Message,"OK");return null;}
            Undo.IncrementCurrentGroup(); int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Build "+layout.Name);
            try
            {
                var target=Parent(context);
                var root=Attach(new GameObject(layout.Name,typeof(RectTransform)),target,layout.Size);
                if(layout.IsScreen) ScreenBounds((RectTransform)root.transform,new Rect(0,0,1,1));
                else
                {
                    var rect=(RectTransform)root.transform;
                    var p=(RectTransform)target;
                    float scale=Mathf.Min(1f,Mathf.Max(1f,p.rect.width)*.9f/layout.Size.x,Mathf.Max(1f,p.rect.height)*.9f/layout.Size.y);
                    // A just-created canvas may not have a valid measured rect yet.
                    if(p.rect.width>1 && p.rect.height>1)rect.sizeDelta=layout.Size*scale;
                }
                var backgroundMarker=ModularUIScreenBackground.Create((RectTransform)root.transform,background,layout.BackgroundSprite);
                if(backgroundMarker)
                {
                    Undo.RegisterCreatedObjectUndo(backgroundMarker,"Create Screen Background Settings");
                    if(backgroundMarker.OwnedVisual)Undo.RegisterCreatedObjectUndo(backgroundMarker.OwnedVisual,"Create Screen Background");
                    EditorUtility.SetDirty(backgroundMarker);
                }
                var groups=new Dictionary<string,Transform>();
                var layoutContainers=new Dictionary<string,ModularUILayoutContainer>();
                ModularUILayoutContainer Container(string id)
                {
                    if(layoutContainers.TryGetValue(id,out var found))return found;
                    var data=layout.Containers.Find(c=>c.Id==id);
                    var node=new GameObject(data.Name,typeof(RectTransform));node.layer=root.layer;
                    node.transform.SetParent(root.transform,false);ScreenBounds((RectTransform)node.transform,data.Bounds);
                    var controller=node.AddComponent<ModularUILayoutContainer>();controller.Setup(data);
                    Undo.RegisterCreatedObjectUndo(node,"Create Layout Container");layoutContainers.Add(id,controller);return controller;
                }
                var built=new List<KeyValuePair<ScreenElement,GameObject>>();
                // Source order is layer order: background, header, content, navigation.
                foreach(var e in buildElements)
                {
                    Transform parent;
                    bool grouped=!string.IsNullOrEmpty(e.ContainerId);
                    if(grouped)
                    {
                        var slot=Container(e.ContainerId).CreateSlot(e.ContainerLocalBounds);
                        Undo.RegisterCreatedObjectUndo(slot.gameObject,"Create Layout Slot");parent=slot;
                    }
                    else if(!groups.TryGetValue(e.Group,out parent))
                    {
                        parent=Child(e.Group,root.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
                        groups.Add(e.Group,parent);
                    }
                    var kind=ScreenControl(e.Kind);
                    var elementPalette=ScreenAppearance.PaletteFor(e,palette);
                    GameObject go;
                    if(kind==Control.Text)
                    {
                        var label=Label(parent,e.Text,TextColor(elementPalette),Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
                        go=label.gameObject;
                    }
                    else go=Build(kind,parent,assets,elementPalette);
                    Undo.RecordObject(go,"Name Screen Element");go.name=e.Name;GameObjectUtility.EnsureUniqueNameForSibling(go);
                    if(e.Reference?.Enabled==true||!string.IsNullOrEmpty(e.ReferenceId))
                    {
                        var tag=Undo.AddComponent<ModularUIReferenceTag>(go);
                        tag.ElementId=string.IsNullOrEmpty(e.ReferenceId)?System.Guid.NewGuid().ToString("N"):e.ReferenceId;
                        tag.Reference=e.Reference?.Copy();EditorUtility.SetDirty(tag);
                    }
                    var bounds=ScreenAppearance.Clamp(e.Bounds);
                    if(ScreenAppearance.Supports(e.Kind)&&ScreenAppearance.ResolvedShape(e,screenShape)==ScreenShape.Circle)bounds=ScreenAppearance.FitCircle(bounds,layout.Size);
                    ScreenBounds((RectTransform)go.transform,grouped?new Rect(0,0,1,1):bounds);
                    built.Add(new KeyValuePair<ScreenElement,GameObject>(e,go));
                    if(kind==Control.Button || kind==Control.Toggle)
                    {
                        var label=go.GetComponentInChildren<TMP_Text>(true);
                        if(label){Undo.RecordObject(label,"Set Label");label.text=e.Text;}
                    }
                    if(kind==Control.InputField)
                    {
                        var input=go.GetComponent<TMP_InputField>();
                        Undo.RecordObject(input,"Set Input Type");
                        if(input.placeholder is TMP_Text placeholder){Undo.RecordObject(placeholder,"Set Placeholder");placeholder.text=e.Text;placeholder.color=TextColor(elementPalette);}
                        if(e.Kind==ScreenElementKind.Password) input.contentType=TMP_InputField.ContentType.Password;
                    }
                    foreach(var label in go.GetComponentsInChildren<TMP_Text>(true))
                    {
                        Undo.RecordObject(label,"Set Responsive Text");
                        label.enableAutoSizing=true;label.fontSizeMin=10;
                        label.fontSizeMax=e.Kind==ScreenElementKind.Title?52:30;
                    }
                }
                if(layout.Containers!=null)foreach(var data in layout.Containers)Container(data.Id);
                // Each control (including its own graphic children) gets only its own palette.
                foreach(var item in built)
                {
                    var elementPalette=ScreenAppearance.PaletteFor(item.Key,palette);
                    EnsureGraphicControllers(item.Value,assets,elementPalette);
                    var chosen=ScreenAppearance.GeneratedFor(item.Key,custom);
                    if(chosen==null&&ScreenAppearance.UsesProjectPalette(item.Key,projectPalette))chosen=custom;
                    if(chosen!=null)ApplyGeneratedPalette(item.Value,chosen,false,elementPalette);
                }
                // Apply appearance after palette; apply icons after the modular graphic pass.
                var outlineCache=new Dictionary<Sprite,bool>();
                foreach(var item in built)
                {
                    var e=item.Key;var go=item.Value;
                    if(ScreenAppearance.NeedsMask(e,screenShape,screenFinish))
                    {
                        var owner=go.GetComponent<ModularUIImage>();var image=go.GetComponent<Image>();
                        if(owner && image && owner.Baked)
                        {
                            var shape=ScreenAppearance.ResolvedShape(e,screenShape);
                            var finish=ScreenAppearance.ResolvedFinish(e,screenFinish);
                            Undo.RecordObjects(new UnityEngine.Object[]{owner,owner.Baked,image},"Screen Appearance");
                            owner.normalSprite=assets.Normal(ScreenAppearance.Normal(shape));owner.bakedSprite=assets.Mask(ScreenAppearance.Mask(shape));
                            owner.Refresh();
                            if(finish==ScreenFinish.Outline){owner.Baked.SetOutlineStyle(true);SlicedOutlineOptimizer.TryOptimize(owner.Baked,outlineCache);}
                            else if(finish!=ScreenFinish.Default && Enum.TryParse<BakedAppearanceStyle>(finish.ToString(),out var appearance))owner.Baked.ApplyAppearanceStyle(appearance);
                            image.preserveAspect=shape==ScreenShape.Circle;
                            owner.Refresh();EditorUtility.SetDirty(owner);EditorUtility.SetDirty(owner.Baked);EditorUtility.SetDirty(image);
                        }
                    }
                    ScreenElementDetails.ApplyColors(go,e);
                    ScreenChildImages.ApplyButton(go,e);
                    if(e.Kind==ScreenElementKind.ScrollView&&e.ScrollList!=null&&e.ScrollList.Enabled)
                    {
                        var list=Undo.AddComponent<ModularUIScrollList>(go);list.Configure(e.ScrollList);EditorUtility.SetDirty(list);
                    }
                    if(e.Navigation!=null&&e.Navigation.Action!=AppNavigationAction.None||e.DataBindings!=null&&e.DataBindings.Count>0)
                    {
                        if(e.Navigation!=null&&e.Navigation.Action!=AppNavigationAction.None&&!go.GetComponent<Button>()&&!ScrollListSettings.Clicks(e.ScrollList))throw new InvalidOperationException("Navigation requires an enabled Button: "+e.Name);
                        var link=Undo.AddComponent<ModularUINavigationBinding>(go);Undo.RecordObject(link,"Set Navigation");link.Navigation=e.Navigation?.Copy()??new AppNavigation();link.DataBindings=AppDataBinding.CopyList(e.DataBindings);EditorUtility.SetDirty(link);
                    }
                    e.Effects?.Apply(go);
                    ScreenAppearance.ApplyIconBackground(go,e,outlineCache);
                    foreach(var label in go.GetComponentsInChildren<TMP_Text>(true))ScreenElementDetails.ApplyText(label,e);
                    if(ScreenAppearance.ShowIcon(e,useIcons))
                    {
                        var button=go.GetComponent<Button>();var label=go.GetComponentInChildren<TMP_Text>(true);
                        if(!button)continue;
                        var sprite=MaterialSymbolAssets.GetOrCreate(ScreenAppearance.IconName(e),ScreenAppearance.IconStyleFor(e,iconStyle),ScreenAppearance.IconFilledFor(e,filledIcons),64,false,e.IconPreset);
                        var icon=MaterialSymbolPlacement.AddToButton(button,sprite,ScreenElementDetails.IconTint(e,label?label.color:Color.white),ScreenAppearance.EffectiveIconPosition(e),e.IconScale,true);
                        ScreenElementDetails.OffsetIcon(icon,e.IconOffset);
                    }
                    if(e.Kind==ScreenElementKind.Button)ScreenAppearance.ApplyButtonTextVisibility(go.GetComponentInChildren<TMP_Text>(true),e);
                    ScreenChildImages.Apply(go,e);
                }
                if(built.Any(p=>ScreenAppearance.ShowIcon(p.Key,useIcons)||p.Key.ChildImages!=null&&p.Key.ChildImages.Exists(c=>!c.UseSprite)))MaterialSymbolAssets.EnsureAtlas();
                if(animate)
                {
                    var animator=Undo.AddComponent<ModularUIAnimator>(root);
                    Undo.RecordObject(animator,"Set Entrance Animation");animator.Preset=animation;animator.Trigger=UIAnimationTrigger.OnEnable;
                    EditorUtility.SetDirty(animator);
                }
                if(built.Any(p=>ScreenChildImages.ButtonEnabled(p.Key))||needed.Any(c=>c==Control.Button || c==Control.InputField || c==Control.Slider || c==Control.Toggle || c==Control.Dropdown || c==Control.ScrollView))EnsureEventSystem(root.scene);
                Canvas.ForceUpdateCanvases();
                foreach(var container in layoutContainers.Values){container.Refresh();LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)container.transform);}
                Selection.activeGameObject=root;
                EditorSceneManager.MarkSceneDirty(root.scene);Undo.CollapseUndoOperations(undo);
                return root;
            }
            catch(Exception e)
            {
                Undo.RevertAllDownToGroup(undo);Debug.LogException(e);EditorUtility.DisplayDialog("Screen Builder Failed",e.Message,"OK");return null;
            }
        }
        internal static GameObject InstantiateScreenTemplate(GameObject prefab,GameObject context)
        {
            if(!ScreenBuildAllowed || !ValidScreenParent(context) || !prefab || !EditorUtility.IsPersistent(prefab))return null;
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Instantiate UI Template");
            try
            {
                var target=Parent(context);
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,target);
                if(!instance)throw new InvalidOperationException("Could not instantiate template.");
                Undo.RegisterCreatedObjectUndo(instance,"Instantiate UI Template");
                GameObjectUtility.EnsureUniqueNameForSibling(instance);
                if(instance.GetComponentsInChildren<Selectable>(true).Length>0)EnsureEventSystem(instance.scene);
                Selection.activeGameObject=instance;EditorSceneManager.MarkSceneDirty(instance.scene);Undo.CollapseUndoOperations(undo);return instance;
            }
            catch(Exception e){Undo.RevertAllDownToGroup(undo);Debug.LogException(e);return null;}
        }
    }
}
