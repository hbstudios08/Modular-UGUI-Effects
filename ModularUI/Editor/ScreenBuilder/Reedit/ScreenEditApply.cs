using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    internal sealed partial class ModularUICreateMenu
    {
        static bool SameRect(Rect a,Rect b)=>Mathf.Abs(a.x-b.x)<.00005f&&Mathf.Abs(a.y-b.y)<.00005f&&Mathf.Abs(a.width-b.width)<.00005f&&Mathf.Abs(a.height-b.height)<.00005f;
        static bool IconChanged(ScreenElement e,ScreenElement before)
            => e.IconEnabled!=before.IconEnabled || e.Icon!=before.Icon || ScreenAppearance.EffectiveIconPosition(e)!=ScreenAppearance.EffectiveIconPosition(before) ||
               Mathf.Abs(e.IconScale-before.IconScale)>.0001f || e.EditIconStyle!=before.EditIconStyle || e.EditIconFilled!=before.EditIconFilled||
               e.IconOffset!=before.IconOffset||e.IconPreset!=before.IconPreset||e.CustomIconColor;
        static bool TypographyChanged(ScreenElement e)=>e.CustomFont||e.CustomTextSize||e.CustomTextColor||ScreenElementDetails.HasTextPreset(e);
        static bool AppearanceChanged(ScreenElement e,ScreenElement before)
            => (e.Shape!=ScreenShape.Default&&e.Shape!=before.Shape)||(e.Finish!=ScreenFinish.Default&&e.Finish!=before.Finish);
        // Existing elements keep their original appearance until a palette is explicitly selected.
        static bool PaletteChanged(ScreenElement e)=>e.PaletteAssigned;
        static void ApplyExistingPalette(ScreenEditBinding binding,ScreenElement e,ModularUIColorPalette project,Dictionary<Sprite,bool> cache)
        {
            var owner=binding.Target.GetComponent<ModularUIImage>();
            var image=binding.Target.GetComponent<Image>();
            if(!owner||!owner.Initialized||!owner.Baked||owner.ActiveMode!=ModularImageMode.Baked||!image)
                throw new InvalidOperationException("Baked appearance is no longer available: "+binding.Target.name);
            var baked=owner.Baked;
            Undo.RecordObjects(new UnityEngine.Object[]{owner,baked,image},"Edit Element Palette");
            if(e.UseProjectPalette)
            {
                if(project==null)throw new InvalidOperationException("Save a default project palette first.");
                ModularUIThemeGenerator.Apply(owner,project,ModularUIThemeGenerator.GuessRole(owner));
            }
            else if(e.Palette==BakedPalette.Custom&&e.CustomPalette!=null)
            {
                var role=ModularUIThemeGenerator.GuessRole(owner);
                ModularUIThemeGenerator.Apply(owner,e.CustomPalette,role);
                foreach(var label in binding.Target.GetComponentsInChildren<TMP_Text>(true)){Undo.RecordObject(label,"Apply Palette Text");label.color=e.CustomPalette.TextColor(role);RecordPrefab(label);}
            }
            else baked.ApplyPalette(e.Palette);
            if(baked.OutlineOnly)SlicedOutlineOptimizer.TryOptimize(baked,cache);
            owner.Refresh();
            if(!string.IsNullOrEmpty(owner.Status))throw new InvalidOperationException(owner.Status);
            RecordPrefab(owner,baked,image);
        }
        static void RecordPrefab(params UnityEngine.Object[] objects)
        {
            foreach(var o in objects)if(o){EditorUtility.SetDirty(o);PrefabUtility.RecordPrefabInstancePropertyModifications(o);}
        }
        static void ApplyExistingBounds(RectTransform root,RectTransform target,Rect normalized)
        {
            var parent=target.parent as RectTransform;
            if(!parent)throw new InvalidOperationException("Missing UI parent.");
            var rr=root.rect;
            // Convert root-normalized corners into the original parent's space.
            Vector3 a=parent.InverseTransformPoint(root.TransformPoint(new Vector3(rr.xMin+normalized.xMin*rr.width,rr.yMax-normalized.yMax*rr.height,0)));
            Vector3 b=parent.InverseTransformPoint(root.TransformPoint(new Vector3(rr.xMin+normalized.xMax*rr.width,rr.yMax-normalized.yMin*rr.height,0)));
            var size=new Vector2((b.x-a.x)/target.localScale.x,(b.y-a.y)/target.localScale.y);
            if(size.x<=0||size.y<=0)throw new InvalidOperationException("Unsupported mirrored layout.");
            Undo.RecordObject(target,"Edit Screen Rect");
            // Keep anchors, pivot, parent, rotation, scale and Z; change only
            // dimensions and the position of the existing pivot.
            target.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,size.x);
            target.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,size.y);
            var pos=target.localPosition;
            pos.x=Mathf.Lerp(a.x,b.x,target.pivot.x);pos.y=Mathf.Lerp(a.y,b.y,target.pivot.y);target.localPosition=pos;
            RecordPrefab(target);
        }
        static void SetExistingText(Graphic graphic,string text)
        {
            if(!graphic)throw new InvalidOperationException("The original text component no longer exists.");
            Undo.RecordObject(graphic,"Edit Screen Text");
            if(graphic is TMP_Text tmp)tmp.text=text;
            else if(graphic is Text legacy)legacy.text=text;
            RecordPrefab(graphic);
        }
        static void ApplyExistingAppearance(ScreenEditBinding binding,ScreenElement e,Assets assets,Dictionary<Sprite,bool> cache)
        {
            var go=binding.Target;var image=go.GetComponent<Image>();var owner=go.GetComponent<ModularUIImage>();
            if(!owner||!owner.Initialized||!owner.Baked||owner.ActiveMode!=ModularImageMode.Baked||!image)throw new InvalidOperationException("Baked appearance is no longer available: "+go.name);
            var shape=e.Shape==ScreenShape.Default?binding.Original.Shape:e.Shape;
            var mask=assets.Mask(ScreenAppearance.Mask(shape));
            if(!mask)throw new InvalidOperationException("Required shape mask is missing: "+shape+". Create default atlases first.");
            Undo.RecordObjects(new UnityEngine.Object[]{owner,owner.Baked,image},"Edit Existing Appearance");
            owner.normalSprite=assets.Normal(ScreenAppearance.Normal(shape));owner.bakedSprite=mask;owner.Refresh();
            if(e.Finish!=ScreenFinish.Default && e.Finish!=binding.Original.Finish)
            {
                if(e.Finish==ScreenFinish.Outline)owner.Baked.SetOutlineStyle(true);
                else if(Enum.TryParse<BakedAppearanceStyle>(e.Finish.ToString(),out var style))owner.Baked.ApplyAppearanceStyle(style);
            }
            if(owner.Baked.OutlineOnly)SlicedOutlineOptimizer.TryOptimize(owner.Baked,cache);
            image.preserveAspect=shape==ScreenShape.Circle;owner.Refresh();
            if(!string.IsNullOrEmpty(owner.Status))throw new InvalidOperationException(owner.Status);
            RecordPrefab(owner,owner.Baked,image);
        }
        static void ApplyExistingIcon(ScreenEditBinding binding,ScreenElement e)
        {
            var button=binding.Target.GetComponent<Button>();
            if(!button)throw new InvalidOperationException("The original Button no longer exists.");
            var image=binding.Icon;
            if(!e.IconEnabled)
            {
                if(image){Undo.RecordObject(image,"Hide Screen Icon");image.enabled=false;RecordPrefab(image);}
                // An icon-only button must not become invisible when its icon is hidden.
                if(binding.Original.IconPosition==MaterialSymbolPosition.IconOnly&&binding.Text)
                {Undo.RecordObject(binding.Text,"Show Button Label");binding.Text.enabled=true;RecordPrefab(binding.Text);}
                return;
            }
            var sprite=MaterialSymbolAssets.GetOrCreate(ScreenAppearance.IconName(e),e.EditIconStyle,e.EditIconFilled,binding.IconResolution,false,e.IconPreset);
            Color labelColor=binding.Text?binding.Text.color:Color.white;
            var tint=e.CustomIconColor?e.IconColor:e.IconPreset!=binding.Original.IconPreset?ScreenElementDetails.IconTint(e,labelColor):image?image.color:ScreenElementDetails.IconTint(e,labelColor);
            bool geometryChanged=!image||ScreenAppearance.EffectiveIconPosition(e)!=ScreenAppearance.EffectiveIconPosition(binding.Original)||Mathf.Abs(e.IconScale-binding.Original.IconScale)>.0001f;
            bool arrange=geometryChanged&&binding.Text is TMP_Text && binding.Text.transform.parent==button.transform && !button.GetComponent<LayoutGroup>();
            var result=geometryChanged?MaterialSymbolPlacement.AddToButton(button,sprite,tint,ScreenAppearance.EffectiveIconPosition(e),e.IconScale,arrange):image;
            Undo.RecordObject(result,"Edit Icon Appearance");result.sprite=sprite;result.color=tint;
            if(geometryChanged||e.IconOffset!=binding.Original.IconOffset)ScreenElementDetails.OffsetIcon(result,e.IconOffset);
            Undo.RecordObject(result,"Show Screen Icon");result.enabled=true;
            if(!result.gameObject.activeSelf){Undo.RecordObject(result.gameObject,"Show Screen Icon");result.gameObject.SetActive(true);}
            RecordPrefab(result,result.rectTransform,result.gameObject);
            if(arrange)RecordPrefab(binding.Text,binding.Text.rectTransform);
        }
        internal static bool ApplyScreenEdits(ScreenEditSession session,BakedPalette palette,bool projectPalette,bool useIcons,MaterialSymbolStyle iconStyle,bool filled,ScreenShape shape,ScreenFinish finish,out string message)
        {
            message="";
            if(session==null||!ScreenEditSession.CanLoad(session.Root)||session.Draft==null)
            {message="Load an active screen first.";return false;}
            var root=session.Root;var rect=(RectTransform)root.transform;
            // Compare by stable session IDs and object references, never by name.
            var existing=session.Draft.Elements.Where(e=>!string.IsNullOrEmpty(e.EditId)).ToArray();
            var known=new HashSet<string>(session.Bindings.Select(b=>b.Id));
            if(existing.Any(e=>!known.Contains(e.EditId))||existing.Select(e=>e.EditId).Distinct().Count()!=existing.Length)
            {message="Draft references are invalid. Reload the screen.";return false;}
            var mapped=existing.ToDictionary(e=>e.EditId);
            var additions=session.Draft.Elements.Where(e=>string.IsNullOrEmpty(e.EditId)).ToList();
            var removed=session.Bindings.Where(b=>!mapped.ContainsKey(b.Id)).ToList();
            Assets assets=null;
            ModularUIColorPalette project=null;
            try
            {
                Canvas.ForceUpdateCanvases();
                if(existing.Any(e=>PaletteChanged(e)&&e.UseProjectPalette))
                {
                    project=ModularUIThemeGenerator.DefaultPalette();
                    if(project==null)throw new InvalidOperationException("Save a default project palette in Palette Generator first.");
                }
                if(root.name!=session.RootName&&session.Draft.Name!=session.RootName)throw new InvalidOperationException("The root name changed outside the designer. Reload first.");
                foreach(var b in session.Bindings)
                {
                    if(!b.Target||!b.Target.activeSelf||b.Target.transform.parent!=b.Parent||!b.Target.transform.IsChildOf(root.transform))
                        throw new InvalidOperationException("The original hierarchy changed. Reload the screen before applying.");
                    if(!mapped.TryGetValue(b.Id,out var e))continue;
                    if(ModularUIComposite.Supports(e.Kind))
                    {
                        if(ScreenChildImages.ButtonEnabled(e)!=ScreenChildImages.ButtonEnabled(b.Original)&&ModularUIComposite.ButtonEnabled(b.Target)!=ScreenChildImages.ButtonEnabled(b.Original))
                            throw new InvalidOperationException("Button interaction changed outside the designer. Reload first.");
                        if(!ScreenChildImages.Same(e.ChildImages,b.Original.ChildImages))
                        {
                            if(!e.EditChildImagesAllowed||!ScreenChildImages.CanEdit(b.Target)||!ScreenChildImages.Same(ScreenChildImages.Capture(b.Target),b.Original.ChildImages))
                                throw new InvalidOperationException("Child image layout changed outside the designer. Reload first.");
                            ScreenChildImages.Validate(e);
                        }
                    }
                    if(e.Effects!=null&&e.Effects.Changed)e.Effects.Validate(b.Target);
                    if(!SameRect(e.Bounds,b.Original.Bounds)||(e.Shape==ScreenShape.Circle&&e.Shape!=b.Original.Shape))
                    {
                        if(b.Target.transform.parent.GetComponent<LayoutGroup>()||b.Target.GetComponent<ContentSizeFitter>()||b.Target.GetComponent<AspectRatioFitter>()||
                           !ScreenEditSession.TryBounds(rect,(RectTransform)b.Target.transform,out var current)||!SameRect(current,b.Original.Bounds))
                            throw new InvalidOperationException("Layout changed outside the designer: "+b.Target.name+". Reload first.");
                    }
                    if(e.Name!=b.Original.Name&&b.Target.name!=b.Original.Name)throw new InvalidOperationException("Name changed outside the designer: "+b.Target.name+". Reload first.");
                    if(e.Text!=b.Original.Text&&(!e.EditTextAllowed||!b.Text||ScreenEditSession.ReadText(b.Text)!=b.Original.Text))
                        throw new InvalidOperationException("Text changed outside the designer: "+b.Target.name+". Reload first.");
                    if(ScreenAppearance.ButtonTextVisibilityChanged(e,b.Original)&&(!b.Text||b.Text.enabled!=b.Original.ButtonTextEnabled))
                        throw new InvalidOperationException("Button text visibility changed outside the designer: "+b.Target.name+". Reload first.");
                    if(TypographyChanged(e)&&(!e.EditTypographyAllowed||!(b.Text is TMP_Text)||!b.Text))
                        throw new InvalidOperationException("Text styling is not editable: "+b.Target.name);
                    if(ScreenElementDetails.HasColors(e))
                    {
                        var owner=b.Target.GetComponent<ModularUIImage>();var image=b.Target.GetComponent<Image>();
                        if(!e.EditStyleAllowed||!owner||!owner.Initialized||!owner.Baked||owner.ActiveMode!=ModularImageMode.Baked||!image||image.sprite!=b.Mask)
                            throw new InvalidOperationException("Custom colors are not editable or appearance changed: "+b.Target.name);
                    }
                    if(PaletteChanged(e))
                    {
                        var owner=b.Target.GetComponent<ModularUIImage>();
                        var image=b.Target.GetComponent<Image>();
                        if(!e.EditStyleAllowed||!owner||!owner.Initialized||!owner.Baked||owner.ActiveMode!=ModularImageMode.Baked||!image||image.sprite!=b.Mask)
                            throw new InvalidOperationException("Palette is not editable or appearance changed: "+b.Target.name);
                        if(!e.UseProjectPalette&&(!Enum.IsDefined(typeof(BakedPalette),e.Palette)||e.Palette==BakedPalette.Custom&&e.CustomPalette==null))
                            throw new InvalidOperationException("Choose a built-in or project palette for "+b.Target.name);
                    }
                    if(AppearanceChanged(e,b.Original))
                    {
                        if(!e.EditStyleAllowed)throw new InvalidOperationException("Appearance is not editable: "+b.Target.name);
                        var image=b.Target.GetComponent<Image>();
                        if(!image||image.sprite!=b.Mask)throw new InvalidOperationException("Shape changed outside the designer: "+b.Target.name+". Reload first.");
                        assets=assets??new Assets();
                        var resolved=e.Shape==ScreenShape.Default?b.Original.Shape:e.Shape;
                        if(!assets.Mask(ScreenAppearance.Mask(resolved)))throw new InvalidOperationException("Missing mask for "+resolved+". Create default atlases first.");
                    }
                    if(ScreenAppearance.IconBackgroundChanged(e,b.Original))
                    {
                        var owner=b.Target.GetComponent<ModularUIImage>();var image=b.Target.GetComponent<Image>();
                        if(!e.EditStyleAllowed||!owner||!owner.Initialized||!owner.Baked||owner.ActiveMode!=ModularImageMode.Baked||!image||image.sprite!=b.Mask)
                            throw new InvalidOperationException("Button background is not editable or appearance changed: "+b.Target.name);
                    }
                    if(IconChanged(e,b.Original))
                    {
                        if(!e.EditIconAllowed)throw new InvalidOperationException("Icon is not editable: "+b.Target.name);
                        var child=b.Target.transform.Find("Material Symbol");
                        if((b.Icon && (!child||child.GetComponent<Image>()!=b.Icon))||(!b.Icon&&child))
                            throw new InvalidOperationException("Icon changed outside the designer: "+b.Target.name+". Reload first.");
                        if(e.IconEnabled&&!MaterialSymbolCatalog.Load(e.EditIconStyle,e.EditIconFilled).Has(ScreenAppearance.IconName(e)))
                            throw new InvalidOperationException("Unknown icon: "+ScreenAppearance.IconName(e));
                    }
                }
            }
            catch(Exception ex){message=ex.Message;return false;}
            bool anyChange=additions.Count>0||removed.Count>0||session.Draft.Name!=session.RootName||
                session.Bindings.Any(b=>mapped.TryGetValue(b.Id,out var e)&&
                    (e.Name!=b.Original.Name||e.Text!=b.Original.Text||!SameRect(e.Bounds,b.Original.Bounds)||AppearanceChanged(e,b.Original)||PaletteChanged(e)||TypographyChanged(e)||ScreenElementDetails.HasColors(e)||(e.Effects!=null&&e.Effects.Changed)||IconChanged(e,b.Original)||ScreenAppearance.ButtonTextVisibilityChanged(e,b.Original)||ScreenAppearance.IconBackgroundChanged(e,b.Original)||ScreenChildImages.ButtonEnabled(e)!=ScreenChildImages.ButtonEnabled(b.Original)||!ScreenChildImages.Same(e.ChildImages,b.Original.ChildImages)));
            if(!anyChange){message="No changes to apply.";return true;}
            if(removed.Count>0&&!EditorUtility.DisplayDialog("Remove existing controls",
                "Disable "+removed.Count+" existing control(s)? They stay in the hierarchy, preserving scripts, references and events. You can re-enable them or Undo this change.","Disable controls","Cancel"))
            {message="No changes applied.";return false;}
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Edit Existing Modular UI Screen");
            try
            {
                if(additions.Count>0)
                {
                    var extra=new ScreenLayout{Name="Screen Builder Additions",Size=session.Draft.Size,IsScreen=true,Elements=additions};
                    var generated=GenerateScreen(extra,root,palette,projectPalette,false,UIAnimationPreset.Fade,useIcons,iconStyle,filled,shape,finish);
                    if(!generated)throw new InvalidOperationException("New controls could not be generated.");
                }
                var cache=new Dictionary<Sprite,bool>();
                foreach(var b in session.Bindings)
                {
                    if(!mapped.TryGetValue(b.Id,out var e))
                    {Undo.RecordObject(b.Target,"Disable Existing Control");b.Target.SetActive(false);RecordPrefab(b.Target);continue;}
                    if(e.Name!=b.Original.Name){Undo.RecordObject(b.Target,"Rename Existing Control");b.Target.name=e.Name;RecordPrefab(b.Target);}
                    if(!SameRect(e.Bounds,b.Original.Bounds)||(e.Shape==ScreenShape.Circle&&e.Shape!=b.Original.Shape))
                    {
                        var bounds=ScreenAppearance.Clamp(e.Bounds);
                        var targetShape=e.Shape==ScreenShape.Default?b.Original.Shape:e.Shape;
                        if(targetShape==ScreenShape.Circle)bounds=ScreenAppearance.FitCircle(bounds,session.Draft.Size);
                        ApplyExistingBounds(rect,(RectTransform)b.Target.transform,bounds);
                    }
                    if(e.Text!=b.Original.Text)SetExistingText(b.Text,e.Text);
                    if(PaletteChanged(e))ApplyExistingPalette(b,e,project,cache);
                    if(AppearanceChanged(e,b.Original))ApplyExistingAppearance(b,e,assets,cache);
                    if(ScreenElementDetails.HasColors(e))ScreenElementDetails.ApplyColors(b.Target,e);
                    if(TypographyChanged(e))ScreenElementDetails.ApplyText(b.Text as TMP_Text,e);
                    if(IconChanged(e,b.Original))ApplyExistingIcon(b,e);
                    ScreenAppearance.ApplyButtonTextVisibility(b.Text,e);
                    if(ScreenChildImages.ButtonEnabled(e)!=ScreenChildImages.ButtonEnabled(b.Original))ScreenChildImages.ApplyButton(b.Target,e);
                    if(!ScreenChildImages.Same(e.ChildImages,b.Original.ChildImages))ScreenChildImages.Apply(b.Target,e);
                    e.Effects?.Apply(b.Target);
                    if(ScreenAppearance.IconBackgroundChanged(e,b.Original)||AppearanceChanged(e,b.Original)||PaletteChanged(e)||(e.Effects!=null&&e.Effects.OverrideBorder))
                        ScreenAppearance.ApplyIconBackground(b.Target,e,cache);
                }
                if(session.Draft.Name!=session.RootName){Undo.RecordObject(root,"Rename Screen");root.name=session.Draft.Name;RecordPrefab(root);}
                if(existing.Any(e=>e.IconEnabled&&IconChanged(e,session.Bindings.First(b=>b.Id==e.EditId).Original)||e.ChildImages!=null&&e.ChildImages.Exists(c=>!c.UseSprite)))MaterialSymbolAssets.EnsureAtlas();
                if(session.Bindings.Any(b=>mapped.TryGetValue(b.Id,out var e)&&ScreenChildImages.ButtonEnabled(e)&&!ScreenChildImages.ButtonEnabled(b.Original)))EnsureEventSystem(root.scene);
                Selection.activeGameObject=root;EditorSceneManager.MarkSceneDirty(root.scene);Undo.CollapseUndoOperations(undo);
                message="Applied changes to "+root.name+". Existing controls retained.";return true;
            }
            catch(Exception ex)
            {
                Undo.RevertAllDownToGroup(undo);Debug.LogException(ex);message="No scene changes applied: "+ex.Message;return false;
            }
        }
    }
}
