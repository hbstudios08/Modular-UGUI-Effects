using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace ModularUIEffects
{
    // An explicit, one-time builder. No Update, texture generation, AssetDatabase or editor API.
    public sealed class RuntimeScreenInstance : IDisposable
    {
        public const int MaxElements=512;
        public RectTransform Root {get;private set;}
        readonly RuntimeScreenLayout layout;
        readonly bool designMode;
        readonly bool ownsHierarchy=true;
        readonly List<TMP_FontAsset> fonts;
        readonly List<Sprite> childSprites;
        readonly Dictionary<string,RuntimeScreenPrototype> catalog=new Dictionary<string,RuntimeScreenPrototype>(StringComparer.Ordinal);
        readonly Dictionary<string,GameObject> controls=new Dictionary<string,GameObject>(StringComparer.Ordinal);
        readonly Dictionary<string,ScreenContainer> containerDefinitions=new Dictionary<string,ScreenContainer>(StringComparer.Ordinal);
        readonly Dictionary<string,ModularUILayoutContainer> containers=new Dictionary<string,ModularUILayoutContainer>(StringComparer.Ordinal);
        readonly Dictionary<string,RectTransform> slots=new Dictionary<string,RectTransform>(StringComparer.Ordinal);
        public string ExportJson(bool pretty=true){if(Root)ScreenContainerLayout.Reflow(layout,Root.rect.height>Root.rect.width);return layout.ToJson(pretty);}
        public GameObject Find(string id)=>id!=null&&controls.TryGetValue(id,out var control)?control:null;
        public string ResolveReference(string key)
        {
            if(string.IsNullOrEmpty(key))return null;
            if(Find(key))return key;
            var entry=layout.Elements.Find(e=>e.Reference?.Matches(key)==true);
            return entry?.Id;
        }
        public GameObject FindReference(string key)=>Find(ResolveReference(key));
        public T GetReference<T>(string key) where T:Component
        {var go=FindReference(key);return go?go.GetComponent<T>():null;}
        public bool SetReferenceVisible(string key,bool visible)
        {var id=ResolveReference(key);if(id==null||!Find(id))return false;SetVisible(id,visible);return true;}

        static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        static bool ValidColor(Color c)=>Finite(c.r)&&Finite(c.g)&&Finite(c.b)&&Finite(c.a);
        static bool ValidBounds(Rect r)=>Finite(r.x)&&Finite(r.y)&&Finite(r.width)&&Finite(r.height)&&r.width>0&&r.height>0&&r.x>=0&&r.y>=0&&r.xMax<=1.0001f&&r.yMax<=1.0001f;
        void CheckEntry(RuntimeScreenElement item,Dictionary<string,RuntimeScreenPrototype> templates)
        {
            if(item==null||string.IsNullOrWhiteSpace(item.Id)||item.Id.Length>128||string.IsNullOrWhiteSpace(item.TemplateId)||
                !templates.ContainsKey(item.TemplateId)||(item.OverridePalette&&!Enum.IsDefined(typeof(BakedPalette),item.Palette))||!ValidBounds(item.Bounds)||(item.OverrideStyle&&!Enum.IsDefined(typeof(BakedAppearanceStyle),item.Style))||(item.OverrideAnimation&&!Enum.IsDefined(typeof(UIAnimationPreset),item.AnimationPreset))||(item.OverrideTextSize&&(!Finite(item.TextSize)||item.TextSize<1||item.TextSize>300))||(item.OverrideTextPreset&&!Enum.IsDefined(typeof(UIBakedText.TextPalette),item.TextPreset))||!ValidColor(item.Fill)||!ValidColor(item.Gradient)||!ValidColor(item.Border)||!ValidColor(item.TextColor)||(item.Name?.Length??0)>256||(item.Text?.Length??0)>4096)
                throw new ArgumentException("Invalid runtime screen element.");
            if(!string.IsNullOrEmpty(item.ContainerId)&&(!containerDefinitions.ContainsKey(item.ContainerId)||templates[item.TemplateId].Kind==ScreenElementKind.Background||!ScreenContainerLayout.ValidRect(item.ContainerLocalBounds)))
                throw new ArgumentException("Invalid layout container membership.");
            if(item.OverrideFont&&(fonts==null||item.FontIndex<0||item.FontIndex>=fonts.Count||!fonts[item.FontIndex]))
                throw new ArgumentException("Unknown font in runtime toolbox.");
            if(item.OverrideIcon&&item.IconEnabled)
            {
                if(string.IsNullOrEmpty(item.IconTemplateId)||!templates.TryGetValue(item.IconTemplateId,out var source)||!IconSource(source.Prefab)||
                    !Enum.IsDefined(typeof(RuntimeIconPosition),item.IconPosition)||!Finite(item.IconScale)||!Finite(item.IconOffset.x)||!Finite(item.IconOffset.y)||!ValidColor(item.IconTint))
                    throw new ArgumentException("Choose a baked icon from the runtime toolbox.");
            }
            if(item.OverrideChildImages)
            {
                if(!ModularUIComposite.Supports(templates[item.TemplateId].Kind)||item.ChildImages==null||item.ChildImages.Count>ModularUIComposite.MaxChildImages)
                    throw new ArgumentException("Invalid child image list.");
                foreach(var child in item.ChildImages)
                    if(child==null||!ValidBounds(child.Bounds)||!ValidColor(child.Tint)||!ResolveChildSprite(child,templates))
                        throw new ArgumentException("Choose valid child images from the baked toolbox.");
            }
            if(item.OverrideButtonInteraction&&!ModularUIComposite.Supports(templates[item.TemplateId].Kind))
                throw new ArgumentException("Button interaction requires an Image or Button.");
            if(item.OverrideAnimationTiming&&(!Finite(item.AnimationDuration)||!Finite(item.AnimationDelay)||!Finite(item.AnimationLoopInterval)||
                !Enum.IsDefined(typeof(UIAnimationEase),item.AnimationEase)))
                throw new ArgumentException("Invalid animation timing.");
            if(item.ScrollList!=null&&item.ScrollList.Enabled)
            {
                if(templates[item.TemplateId].Kind!=ScreenElementKind.ScrollView)throw new ArgumentException("Scroll list requires a Scroll View.");
                item.ScrollList.Validate();
            }
            if(!DesignerPaletteSelector.Valid(item.CustomPalette)||!DesignerPaletteSelector.Valid(item.IconCustomPalette))throw new ArgumentException("Invalid custom control palette.");
            item.Effects?.Validate(templates[item.TemplateId].Prefab);

        }
        Sprite ResolveChildSprite(RuntimeChildImage child,Dictionary<string,RuntimeScreenPrototype> templates)
        {
            if(child.SpriteIndex>=0)return childSprites!=null&&child.SpriteIndex<childSprites.Count?childSprites[child.SpriteIndex]:null;
            if(!string.IsNullOrEmpty(child.SourcePrototypeId)&&templates.TryGetValue(child.SourcePrototypeId,out var source))
            {var icon=IconSource(source.Prefab);if(icon)return icon.sprite;}
            return null;
        }
        void ApplyChildImages(GameObject go,RuntimeScreenElement item,ScreenElementKind kind)
        {
            var marker=go.GetComponent<ModularUIComposite>();if(!marker)marker=go.AddComponent<ModularUIComposite>();
            marker.ImageControl=kind==ScreenElementKind.Image;
            if(marker.ChildImages==null)marker.ChildImages=new List<Image>();
            var active=marker.ChildImages.FindAll(x=>x&&x.transform.parent==go.transform&&x.gameObject.activeSelf);
            for(int i=0;i<item.ChildImages.Count;i++)
            {
                var data=item.ChildImages[i];Image image=i<active.Count?active[i]:null;
                if(!image)
                {
                    var child=new GameObject("Child Image",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                    child.layer=go.layer;child.transform.SetParent(go.transform,false);image=child.GetComponent<Image>();marker.ChildImages.Add(image);
                }
                ModularUIComposite.ConfigureImage(image,ResolveChildSprite(data,catalog),data.Tint,data.Bounds);
            }
            for(int i=item.ChildImages.Count;i<active.Count;i++)active[i].gameObject.SetActive(false);
        }
        internal static void SetRect(RectTransform r,Rect b)
        {
            r.anchorMin=new Vector2(b.xMin,1-b.yMax);r.anchorMax=new Vector2(b.xMax,1-b.yMin);
            r.pivot=new Vector2(.5f,.5f);r.offsetMin=r.offsetMax=Vector2.zero;
        }
        public static RuntimeScreenInstance Build(ModularUIScreenDefinition definition,RectTransform parent,RuntimeScreenLayout source=null,bool designMode=false,bool forceFullScreen=false,bool suppressEntrance=false)
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Build runtime screens in Play Mode.");
            if(!definition||!parent||!parent.GetComponentInParent<Canvas>(true))throw new ArgumentException("Assign a definition and a parent below a Canvas.");
            if(!Finite(definition.DesignSize.x)||!Finite(definition.DesignSize.y)||definition.DesignSize.x<=0||definition.DesignSize.y<=0)
                throw new ArgumentException("Invalid screen design size.");
            return new RuntimeScreenInstance(definition,parent,source,designMode,forceFullScreen,suppressEntrance);
        }
        internal static RuntimeScreenInstance Adopt(ModularUIScreenDefinition definition,RuntimeScreenLayout layout,StaticAppScreen screen)
            =>new RuntimeScreenInstance(definition,layout,screen);
        RuntimeScreenInstance(ModularUIScreenDefinition definition,RuntimeScreenLayout source,StaticAppScreen screen)
        {
            if(!definition||screen==null||!screen.Root||source==null||source.DefinitionId!=definition.DefinitionId)
                throw new ArgumentException("Invalid authored screen binding.");
            ownsHierarchy=false;designMode=false;Root=screen.Root;fonts=definition.Fonts;childSprites=definition.ChildSprites;
            layout=RuntimeScreenLayout.FromJson(source.ToJson(false));
            foreach(var p in definition.Prototypes)if(p!=null&&!string.IsNullOrEmpty(p.Id)&&!catalog.ContainsKey(p.Id))catalog.Add(p.Id,p);
            if(layout.Containers!=null)foreach(var c in layout.Containers)if(c!=null&&!containerDefinitions.ContainsKey(c.Id))containerDefinitions.Add(c.Id,c);
            foreach(var group in Root.GetComponentsInChildren<ModularUILayoutContainer>(true))
                if(group&&group.Settings!=null&&containerDefinitions.ContainsKey(group.Settings.Id)&&!containers.ContainsKey(group.Settings.Id))containers.Add(group.Settings.Id,group);
            if(screen.Elements!=null)foreach(var link in screen.Elements)
            {
                if(link==null||!link.Target||!link.Target.transform.IsChildOf(Root)||string.IsNullOrEmpty(link.Id)||controls.ContainsKey(link.Id))continue;
                var entry=layout.Elements.Find(x=>x.Id==link.Id);
                if(entry==null||!catalog.ContainsKey(entry.TemplateId))continue;
                controls.Add(link.Id,link.Target);
                if(!string.IsNullOrEmpty(entry.ContainerId)&&containers.TryGetValue(entry.ContainerId,out var container)&&link.Target.transform.parent&&link.Target.transform.parent.parent==container.transform)
                    slots.Add(link.Id,(RectTransform)link.Target.transform.parent);
            }
        }
        RuntimeScreenInstance(ModularUIScreenDefinition definition,RectTransform parent,RuntimeScreenLayout source,bool designMode,bool forceFullScreen,bool suppressEntrance)
        {
            this.designMode=designMode;fonts=definition.Fonts;childSprites=definition.ChildSprites;
            layout=RuntimeScreenLayout.FromJson((source??definition.Layout).ToJson(false));
            if(string.IsNullOrEmpty(definition.DefinitionId)||layout.DefinitionId!=definition.DefinitionId||layout.Elements.Count>MaxElements||
                (layout.Name?.Length??0)>256)throw new ArgumentException("Layout is not compatible with this definition.");
            foreach(var t in definition.Prototypes)
            {
                if(t==null||string.IsNullOrWhiteSpace(t.Id)||!t.Prefab||!t.Prefab.GetComponent<RectTransform>()||catalog.ContainsKey(t.Id))
                    throw new ArgumentException("Invalid or duplicate control prototype.");
                catalog.Add(t.Id,t);
            }
            if(layout.Containers==null)layout.Containers=new List<ScreenContainer>();
            if(layout.Containers.Count>ScreenContainerLayout.MaxContainers)throw new ArgumentException("Too many layout containers.");
            foreach(var data in layout.Containers)
            {
                if(!ScreenContainerLayout.Valid(data)||containerDefinitions.ContainsKey(data.Id))throw new ArgumentException("Invalid or duplicate layout container.");
                containerDefinitions.Add(data.Id,data);
            }
            var background=layout.Background??new ScreenBackgroundSettings();
            var sprites=definition.BackgroundSprites;
            Sprite backgroundSprite=background.SpriteIndex>=0&&sprites!=null&&background.SpriteIndex<sprites.Count?sprites[background.SpriteIndex]:null;
            if(!background.Valid||background.Mode==ScreenBackgroundMode.CustomSprite&&!backgroundSprite)
                throw new ArgumentException("Choose valid screen background settings and an exported sprite.");
            UIReferenceNames.Validate(layout.Elements.ConvertAll(e=>e?.Reference));
            var used=new HashSet<string>(StringComparer.Ordinal);
            foreach(var item in layout.Elements){CheckEntry(item,catalog);if(!used.Add(item.Id))throw new ArgumentException("Duplicate element ID: "+item.Id);}
            GameObject root=null;
            try
            {
                root=new GameObject(string.IsNullOrEmpty(layout.Name)?"Runtime Screen":layout.Name,typeof(RectTransform));
                root.SetActive(false);root.layer=parent.gameObject.layer;
                Root=(RectTransform)root.transform;Root.SetParent(parent,false);
                if(definition.FullScreen||designMode||forceFullScreen)SetRect(Root,new Rect(0,0,1,1));
                else
                {
                    Root.anchorMin=Root.anchorMax=Root.pivot=new Vector2(.5f,.5f);Root.anchoredPosition=Vector2.zero;
                    float factor=Mathf.Min(1,Mathf.Max(1,parent.rect.width)*.9f/definition.DesignSize.x,Mathf.Max(1,parent.rect.height)*.9f/definition.DesignSize.y);
                    Root.sizeDelta=definition.DesignSize*factor;
                }
                if(definition.EntranceAnimation&&!designMode&&!suppressEntrance)
                {
                    var animator=root.AddComponent<ModularUIAnimator>();animator.Preset=definition.EntrancePreset;animator.Trigger=UIAnimationTrigger.OnEnable;
                }
                ModularUIScreenBackground.Create(Root,background,backgroundSprite);
                foreach(var item in layout.Elements)
                    if(!background.OverridesLegacy||catalog[item.TemplateId].Kind!=ScreenElementKind.Background)Create(item);
                foreach(var data in layout.Containers)Container(data.Id);
                root.SetActive(true);
                foreach(var group in containers.Values)group.Refresh();
            }
            catch{if(root){root.SetActive(false);Object.Destroy(root);}Root=null;throw;}
        }
        void RequireRoot(){if(!Root)throw new ObjectDisposedException(nameof(RuntimeScreenInstance));}
        ModularUILayoutContainer Container(string id)
        {
            if(containers.TryGetValue(id,out var existing))return existing;
            var data=containerDefinitions[id];var node=new GameObject(data.Name,typeof(RectTransform));
            node.layer=Root.gameObject.layer;node.transform.SetParent(Root,false);SetRect((RectTransform)node.transform,data.Bounds);
            var group=node.AddComponent<ModularUILayoutContainer>();group.Setup(data);containers.Add(id,group);return group;
        }
        GameObject Create(RuntimeScreenElement item)
        {
            var prototype=catalog[item.TemplateId];
            // Instantiate authored native uGUI/TMP control, including baked sprites, fonts and existing effects.
            // A temporary inactive parent prevents OnEnable capturing the wrong pose on dynamic additions.
            GameObject staging=null,go=null;RectTransform slot=null;
            try
            {
                if(Root.gameObject.activeInHierarchy)
                {
                    staging=new GameObject("Screen Control Staging",typeof(RectTransform));
                    staging.SetActive(false);staging.transform.SetParent(Root,false);
                }
                if(!string.IsNullOrEmpty(item.ContainerId))slot=Container(item.ContainerId).CreateSlot(item.ContainerLocalBounds,item.Visible);
                Transform destination=slot?slot:Root;
                go=Object.Instantiate(prototype.Prefab,staging?staging.transform:destination,false);
                go.SetActive(false);if(staging)go.transform.SetParent(destination,false);
                go.transform.localScale=Vector3.one;go.transform.localRotation=Quaternion.identity;
                go.name=string.IsNullOrEmpty(item.Name)?item.Id:item.Name;
                SetRect((RectTransform)go.transform,slot?new Rect(0,0,1,1):item.Bounds);
                if(item.OverrideText)SetControlText(go,prototype.Kind,item.Text??"");
                if(item.OverridePalette)ApplyControlPalette(go,item.Palette,item.CustomPalette);
                ApplyDesignerOverrides(go,item,prototype.Kind);
                if(prototype.Kind==ScreenElementKind.ScrollView&&item.ScrollList!=null)
                {
                    var list=go.GetComponent<ModularUIScrollList>();
                    if(!list&&item.ScrollList.Enabled)list=go.AddComponent<ModularUIScrollList>();
                    if(list)list.Configure(item.ScrollList);
                }
                go.SetActive(item.Visible);
                controls.Add(item.Id,go);if(slot)slots.Add(item.Id,slot);return go;
            }
            catch{if(go){go.SetActive(false);Object.Destroy(go);}if(slot){slot.gameObject.SetActive(false);Object.Destroy(slot.gameObject);Container(item.ContainerId).Refresh();}throw;}
            finally{if(staging)Object.Destroy(staging);}
        }
        void ApplyDesignerOverrides(GameObject go,RuntimeScreenElement item,ScreenElementKind kind)
        {
            var owner=go.GetComponent<ModularUIImage>();
            if(owner&&owner.Baked&&owner.ResolveMode()==ModularImageMode.Baked)
            {
                var baked=owner.Baked;
                if(item.OverrideStyle&&item.Style!=BakedAppearanceStyle.Custom)baked.ApplyAppearanceStyle(item.Style);
                if(item.OverrideFill)baked.FillColor=item.Fill;
                if(item.OverrideGradient){baked.fillGradient.bottom=item.Gradient;if(baked.fillGradient.mode==BakedGradientMode.Solid)baked.fillGradient.mode=BakedGradientMode.Vertical;}
                if(item.OverrideBorder)baked.BorderColor=item.Border;
                if(item.OverrideBackground)
                {
                    baked.SetOutlineStyle(!item.FillEnabled);
                    baked.BorderEnabled=item.OutlineEnabled;
                    if(item.OutlineEnabled&&baked.BorderStrength<=0)baked.BorderStrength=1;
                }
                baked.Refresh();
            }
            item.Effects?.Apply(go,designMode);
            if(item.OverrideTextSize||item.OverrideTextColor||item.OverrideFont||item.OverrideTextPreset)
                foreach(var label in go.GetComponentsInChildren<TMP_Text>(true))
                {
                    if(item.OverrideFont)
                    {
                        var bakedText=label.GetComponent<UIBakedText>();
                        if(bakedText&&label is TextMeshProUGUI)bakedText.SetFontAsset(fonts[item.FontIndex]);
                        else label.font=fonts[item.FontIndex];
                    }
                    if(item.OverrideTextSize){label.enableAutoSizing=false;label.fontSize=item.TextSize;}
                    if(item.OverrideTextPreset&&!item.OverrideTextColor&&item.TextPreset!=UIBakedText.TextPalette.Custom)
                    {
                        var textStyle=label.GetComponent<UIBakedText>();
                        if(textStyle&&textStyle.enabled)textStyle.ApplyPreset(item.TextPreset);
                        else label.color=UIBakedText.PresetFillColor(item.TextPreset,label.color);
                    }
                    if(item.OverrideTextColor)
                    {
                        // Custom tint replaces the named preset, preserving the existing material effects.
                        var textStyle=label.GetComponent<UIBakedText>();
                        if(textStyle&&textStyle.enabled)textStyle.ApplyPreset(UIBakedText.TextPalette.Custom);
                        label.color=item.TextColor;
                    }
                }
            if(kind==ScreenElementKind.Button&&item.OverrideIcon)ApplyIcon(go,item);
            if(kind==ScreenElementKind.Button&&item.OverrideButtonTextVisibility)ApplyButtonTextVisibility(go,item.ButtonTextEnabled);
            if(item.OverrideButtonInteraction)
            {
                var button=go.GetComponent<Button>();bool created=!button;
                if(created&&item.ButtonInteractionEnabled)button=go.AddComponent<Button>();
                if(button)ModularUIComposite.ConfigureButton(button,go.GetComponent<Image>(),item.ButtonInteractionEnabled,created,kind==ScreenElementKind.Image);
            }
            if(item.OverrideChildImages)ApplyChildImages(go,item,kind);
            var animator=go.GetComponent<ModularUIAnimator>();
            if(item.OverrideAnimation)
            {
                if(item.AnimationEnabled)
                {
                    if(!animator)animator=go.AddComponent<ModularUIAnimator>();
                    animator.Preset=item.AnimationPreset;animator.Trigger=UIAnimationTrigger.OnEnable;
                    if(item.OverrideAnimationTiming)animator.ConfigureTiming(Mathf.Clamp(item.AnimationDuration,.01f,60),Mathf.Clamp(item.AnimationDelay,0,60),item.AnimationEase,item.AnimationLoop,Mathf.Clamp(item.AnimationLoopInterval,0,60));
                    animator.enabled=!designMode;
                }
                else if(animator)animator.enabled=false;
            }
            if(designMode)
                foreach(var a in go.GetComponentsInChildren<ModularUIAnimator>(true)){a.Stop();a.enabled=false;}
        }
        internal static Image IconSource(GameObject go)
        {
            var child=go?go.transform.Find("Material Symbol"):null;
            var image=child?child.GetComponent<Image>():null;
            return image&&image.sprite?image:null;
        }
        internal static Graphic ButtonLabel(GameObject go)
        {
            if(!go)return null;
            foreach(var label in go.GetComponentsInChildren<TMP_Text>(true))
                if(label.transform.parent==go.transform)return label;
            foreach(var label in go.GetComponentsInChildren<Text>(true))
                if(label.transform.parent==go.transform)return label;
            return null;
        }
        static void ApplyButtonTextVisibility(GameObject go,bool visible)
        {
            var label=ButtonLabel(go);if(!label)return;
            label.enabled=visible;
            // If an inherited icon-only prototype is switched to text + icon,
            // make space beside its recognized symbol instead of overlapping it.
            var image=IconSource(go);
            if(!visible||!image||!image.enabled||!image.gameObject.activeSelf)return;
            var rt=image.rectTransform;var center=(rt.anchorMin+rt.anchorMax)*.5f;
            if(center.x<.35f||center.x>.65f||center.y>.6f)return;
            var half=(rt.anchorMax-rt.anchorMin)*.5f;half.x=Mathf.Min(.13f,half.x);
            var offset=rt.anchoredPosition;center=new Vector2(.14f,.5f);
            rt.anchorMin=center-half;rt.anchorMax=center+half;rt.offsetMin=rt.offsetMax=Vector2.zero;rt.anchoredPosition=offset;
            var r=label.rectTransform;r.anchorMin=new Vector2(.28f,0);r.anchorMax=Vector2.one;r.offsetMin=new Vector2(3,2);r.offsetMax=new Vector2(-3,-2);
        }
        void ApplyIcon(GameObject go,RuntimeScreenElement item)
        {
            var image=IconSource(go);
            if(!item.IconEnabled){if(image)image.gameObject.SetActive(false);}
            else
            {
                var source=IconSource(catalog[item.IconTemplateId].Prefab);
                if(!image)
                {
                    var child=new GameObject("Material Symbol",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                    child.layer=go.layer;child.transform.SetParent(go.transform,false);image=child.GetComponent<Image>();
                }
                image.sprite=source.sprite;image.color=item.IconTint;image.preserveAspect=true;image.raycastTarget=false;image.gameObject.SetActive(true);
                float half=Mathf.Clamp(item.IconScale,.2f,.85f)*.5f;
                Vector2 center=item.IconPosition==RuntimeIconPosition.Left?new Vector2(.14f,.5f):item.IconPosition==RuntimeIconPosition.Right?new Vector2(.86f,.5f):item.IconPosition==RuntimeIconPosition.Top?new Vector2(.5f,.73f):new Vector2(.5f,.5f);
                float x=item.IconPosition==RuntimeIconPosition.Left||item.IconPosition==RuntimeIconPosition.Right?Mathf.Min(.13f,half):half;
                float y=item.IconPosition==RuntimeIconPosition.Top?Mathf.Min(.23f,half):half;
                var rt=image.rectTransform;rt.anchorMin=center-new Vector2(x,y);rt.anchorMax=center+new Vector2(x,y);rt.offsetMin=rt.offsetMax=Vector2.zero;rt.anchoredPosition=item.IconOffset;
            }
            foreach(var label in go.GetComponentsInChildren<TMP_Text>(true))
            {
                if(label.transform.parent!=go.transform)continue;
                label.enabled=!item.IconEnabled||item.IconPosition!=RuntimeIconPosition.IconOnly;
                var r=label.rectTransform;r.anchorMin=item.IconEnabled&&item.IconPosition==RuntimeIconPosition.Left?new Vector2(.28f,0):Vector2.zero;
                r.anchorMax=item.IconEnabled&&item.IconPosition==RuntimeIconPosition.Right?new Vector2(.72f,1):item.IconEnabled&&item.IconPosition==RuntimeIconPosition.Top?new Vector2(1,.47f):Vector2.one;
                r.offsetMin=new Vector2(3,2);r.offsetMax=new Vector2(-3,-2);
            }
        }
        static void SetControlText(GameObject go,ScreenElementKind kind,string value)
        {
            if(value==null)return; // retain prototype text
            if(kind==ScreenElementKind.Input||kind==ScreenElementKind.Password)
            {
                var input=go.GetComponent<TMP_InputField>();
                if(input&&input.placeholder is TMP_Text p)p.text=value;
                return;
            }
            if(kind==ScreenElementKind.Dropdown)
            {
                var dropdown=go.GetComponent<TMP_Dropdown>();
                if(dropdown&&dropdown.options.Count>0){dropdown.options[0].text=value;dropdown.RefreshShownValue();}
                return;
            }
            if(kind!=ScreenElementKind.Label&&kind!=ScreenElementKind.Title&&kind!=ScreenElementKind.Button&&kind!=ScreenElementKind.Toggle)return;
            foreach(var label in go.GetComponentsInChildren<TMP_Text>(true))
                if(label.transform==go.transform||label.transform.parent==go.transform){label.text=value;break;}
        }
        public GameObject Add(RuntimeScreenElement item)
        {
            RequireRoot();if(!ownsHierarchy)throw new InvalidOperationException("Add controls to the authored scene hierarchy instead.");CheckEntry(item,catalog);
            var references=layout.Elements.ConvertAll(e=>e.Reference);references.Add(item.Reference);UIReferenceNames.Validate(references);
            if(layout.Background!=null&&layout.Background.OverridesLegacy&&catalog[item.TemplateId].Kind==ScreenElementKind.Background)throw new InvalidOperationException("Use the screen background settings instead.");
            if(layout.Elements.Count>=MaxElements||layout.Elements.Exists(e=>e.Id==item.Id))throw new ArgumentException("Element limit or duplicate ID.");
            var copy=JsonUtility.FromJson<RuntimeScreenElement>(JsonUtility.ToJson(item));var go=Create(copy);layout.Elements.Add(copy);return go;
        }
        RuntimeScreenElement Entry(string id)
        {
            RequireRoot();
            var item=layout.Elements.Find(e=>e.Id==id);
            if(item==null||!Find(id))throw new ArgumentException("Unknown element: "+id);
            return item;
        }
        public void SetText(string id,string text)
        {
            if((text?.Length??0)>4096)throw new ArgumentException("Text is too long.");
            var e=Entry(id);SetControlText(Find(id),catalog[e.TemplateId].Kind,text??"");e.Text=text??"";e.OverrideText=true;
        }
        public void SetVisible(string id,bool visible)
        {
            var e=Entry(id);Find(id).SetActive(visible);e.Visible=visible;
            if(slots.TryGetValue(id,out var slot)){slot.gameObject.SetActive(visible);Container(e.ContainerId).Refresh();}
        }
        public void SetContainerBounds(string id,Rect bounds,bool portrait)
        {
            RequireRoot();
            if(!ScreenContainerLayout.ValidRect(bounds)||string.IsNullOrEmpty(id)||!containerDefinitions.TryGetValue(id,out var data))
                throw new ArgumentException("Invalid layout container or bounds.");
            if(!ownsHierarchy&&!containers.ContainsKey(id))throw new InvalidOperationException("Authored layout container is missing.");
            data.SetBoundsFor(portrait,bounds);
            Container(id).SetAuthoredBounds(portrait,bounds);
            ScreenContainerLayout.Reflow(layout,Root.rect.height>Root.rect.width);
        }
        public void SetBounds(string id,Rect bounds)
        {
            if(!ValidBounds(bounds))throw new ArgumentException("Invalid normalized bounds.");
            var e=Entry(id);var go=Find(id);
            if(slots.TryGetValue(id,out var slot))
            {
                var data=containerDefinitions[e.ContainerId];
                if(data.Mode!=ScreenContainerMode.Free)throw new InvalidOperationException("Automatic layout owns this control's bounds.");
                var parentBounds=data.BoundsFor(Root.rect.height>Root.rect.width);
                e.ContainerLocalBounds=ScreenContainerLayout.Relative(parentBounds,bounds);
                SetRect(slot,e.ContainerLocalBounds);e.Bounds=ScreenContainerLayout.Absolute(parentBounds,e.ContainerLocalBounds);return;
            }
            var animator=go.GetComponent<ModularUIAnimator>();if(animator)animator.Stop();SetRect((RectTransform)go.transform,bounds);e.Bounds=bounds;
        }
        public void SetPalette(string id,BakedPalette palette)
        {
            if(!Enum.IsDefined(typeof(BakedPalette),palette))throw new ArgumentException("Invalid palette.");
            var e=Entry(id);ApplyControlPalette(Find(id),palette);e.OverridePalette=true;e.Palette=palette;e.CustomPalette=null;
        }
        static void ApplyControlPalette(GameObject go,BakedPalette palette,ModularUIColorPalette custom=null)
        {
            foreach(var owner in go.GetComponentsInChildren<ModularUIImage>(true))
                if(owner&&owner.Baked&&owner.ResolveMode()==ModularImageMode.Baked)
                {
                    var baked=owner.Baked;bool border=baked.BorderEnabled;float strength=baked.BorderStrength;
                    if(palette==BakedPalette.Custom&&custom!=null)
                    {
                        var role=owner.GetComponent<TMP_InputField>()||owner.GetComponent<TMP_Dropdown>()?ModularPaletteRole.Input:owner.GetComponent<Button>()?ModularPaletteRole.Button:ModularPaletteRole.Panel;
                        baked.ImportPaletteStyleJson(custom.StyleJson(role),custom.StyleName(role));owner.Refresh();
                    }
                    else baked.ApplyPalette(palette);
                    baked.BorderEnabled=border;baked.BorderStrength=strength;
                }
            if(palette==BakedPalette.Custom&&custom!=null)
            {
                var role=go.GetComponent<TMP_InputField>()||go.GetComponent<TMP_Dropdown>()?ModularPaletteRole.Input:go.GetComponent<Button>()?ModularPaletteRole.Button:ModularPaletteRole.Panel;
                foreach(var label in go.GetComponentsInChildren<TMP_Text>(true))
                {
                    var style=label.GetComponent<UIBakedText>();if(style&&style.enabled)style.ApplyPreset(UIBakedText.TextPalette.Custom);
                    label.color=custom.TextColor(role);
                }
            }
        }
        // Bind normal Unity events in C#; JSON contains data, never executable event names or code.
        public Button GetButton(string id){Entry(id);return Find(id).GetComponent<Button>();}
        public void Remove(string id)
        {
            if(!ownsHierarchy)throw new InvalidOperationException("Remove controls from the authored scene hierarchy instead.");
            var e=Entry(id);var go=Find(id);go.SetActive(false);Object.Destroy(go);controls.Remove(id);layout.Elements.Remove(e);
            if(slots.TryGetValue(id,out var slot)){slots.Remove(id);slot.gameObject.SetActive(false);Object.Destroy(slot.gameObject);Container(e.ContainerId).Refresh();}
        }
        public void Dispose()
        {if(Root&&ownsHierarchy){Root.gameObject.SetActive(false);Object.Destroy(Root.gameObject);}Root=null;controls.Clear();slots.Clear();containers.Clear();containerDefinitions.Clear();}
    }
}
