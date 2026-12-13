using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

namespace ModularUIEffects
{
    internal sealed class ModularUICreateMenu : EditorWindow
    {
        enum Control { Button, PillButton, CircleButton, Panel, FramedPanel, Dropdown, InputField, Toggle, Slider, ProgressBar, ScrollView }
        const string PaletteKey = "ModularUI.Create.Palette";
        static readonly BakedPalette[] Palettes = Enum.GetValues(typeof(BakedPalette)).Cast<BakedPalette>().Where(p => p != BakedPalette.Custom).ToArray();
        static BakedPalette Palette
        {
            get { var p = (BakedPalette)EditorPrefs.GetInt(PaletteKey, (int)BakedPalette.Amethyst); return Palettes.Contains(p) ? p : BakedPalette.Amethyst; }
            set { EditorPrefs.SetInt(PaletteKey, (int)value); }
        }
        Control control;
        GameObject parent;
        [MenuItem("GameObject/Modular UI/Choose Style and Control...", false, 10)]
        static void Open(MenuCommand command)
        {
            var window = GetWindow<ModularUICreateMenu>(true, "Create Modular UI", true);
            window.parent = Context(command);
            window.minSize = new Vector2(335, 220);
            window.Show();
        }
        void OnGUI()
        {
            EditorGUILayout.LabelField("Create Styled UI", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Choose a palette and a functional uGUI control. Quick creation menu commands reuse the selected palette.", MessageType.Info);
            var p = Palette;
            int index = EditorGUILayout.Popup("Palette", Array.IndexOf(Palettes,p), Palettes.Select(x=>x.ToString()).ToArray());
            Palette = Palettes[index];
            var custom=ModularUIThemeGenerator.DefaultPalette();
            if(custom!=null){EditorGUILayout.LabelField("Custom default",custom.name);if(GUILayout.Button("Use built-in palette instead"))ModularUIThemeGenerator.SetDefault(null);}
            control = (Control)EditorGUILayout.EnumPopup("Control",control);
            parent = (GameObject)EditorGUILayout.ObjectField("Parent (optional)",parent,typeof(GameObject),true);
            if(GUILayout.Button("Create",GUILayout.Height(30)) && Create(control,parent)) Close();
        }
        static GameObject Context(MenuCommand c) => c.context as GameObject ?? Selection.activeGameObject;
        [MenuItem("GameObject/Modular UI/Button", false, 20)] static void ButtonMenu(MenuCommand c)=>Create(Control.Button,Context(c));
        [MenuItem("GameObject/Modular UI/Pill Button", false, 21)] static void PillMenu(MenuCommand c)=>Create(Control.PillButton,Context(c));
        [MenuItem("GameObject/Modular UI/Circle Button", false, 22)] static void CircleMenu(MenuCommand c)=>Create(Control.CircleButton,Context(c));
        [MenuItem("GameObject/Modular UI/Panel", false, 30)] static void PanelMenu(MenuCommand c)=>Create(Control.Panel,Context(c));
        [MenuItem("GameObject/Modular UI/Framed Panel", false, 31)] static void FrameMenu(MenuCommand c)=>Create(Control.FramedPanel,Context(c));
        [MenuItem("GameObject/Modular UI/Dropdown", false, 40)] static void DropdownMenu(MenuCommand c)=>Create(Control.Dropdown,Context(c));
        [MenuItem("GameObject/Modular UI/Input Field", false, 41)] static void InputMenu(MenuCommand c)=>Create(Control.InputField,Context(c));
        [MenuItem("GameObject/Modular UI/Toggle", false, 42)] static void ToggleMenu(MenuCommand c)=>Create(Control.Toggle,Context(c));
        [MenuItem("GameObject/Modular UI/Slider", false, 43)] static void SliderMenu(MenuCommand c)=>Create(Control.Slider,Context(c));
        [MenuItem("GameObject/Modular UI/Progress Bar", false, 44)] static void ProgressMenu(MenuCommand c)=>Create(Control.ProgressBar,Context(c));
        [MenuItem("GameObject/Modular UI/Scroll View", false, 45)] static void ScrollMenu(MenuCommand c)=>Create(Control.ScrollView,Context(c));

        sealed class Assets
        {
            readonly Sprite[] masks, normal;
            public Assets()
            {
                masks = BakedAtlasPicker.Discover(true).Values.SelectMany(x=>x).Distinct().ToArray();
                normal = BakedAtlasPicker.Discover(false).Values.SelectMany(x=>x).Distinct().ToArray();
            }
            static Sprite Find(Sprite[] sprites,string name) => sprites.Where(s=>s.name==name).OrderByDescending(s=>AssetDatabase.GetAssetPath(s).StartsWith("Assets/ModularUIAtlases/DefaultSprites/",StringComparison.Ordinal)).ThenBy(s=>AssetDatabase.GetAssetPath(s)).FirstOrDefault();
            public Sprite Mask(string name)=>Find(masks,name+"_TintMask");
            public Sprite Normal(string name)=>Find(normal,name);
            public bool Complete(Control c)
            {
                switch(c)
                {
                    case Control.Button: return Mask("SoftButton");
                    case Control.PillButton: return Mask("PillButton");
                    case Control.CircleButton: return Mask("CircleButton");
                    case Control.Panel: return Mask("SoftPanel");
                    case Control.FramedPanel: return Mask("FramedPanel");
                    case Control.Dropdown: return Mask("InputField") && Mask("SoftPanel") && Normal("Rectangle") && Normal("RoundedRectangle") && Normal("Circle");
                    case Control.InputField: return Mask("InputField") && Normal("Rectangle") && Normal("RoundedRectangle");
                    case Control.Toggle: return Mask("OutlinedCircle") && Normal("Circle");
                    case Control.Slider: return Mask("InputField") && Mask("CircleButton") && Normal("RoundedRectangle");
                    case Control.ProgressBar: return Mask("InputField") && Normal("RoundedRectangle");
                    case Control.ScrollView: return Mask("SoftPanel") && Normal("Rectangle") && Normal("RoundedRectangle") && Normal("Circle");
                    default: return false;
                }
            }
        }
        static bool Create(Control kind,GameObject context)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return false;
            if(PrefabStageUtility.GetCurrentPrefabStage()!=null)
            {
                EditorUtility.DisplayDialog("Create Modular UI","Create controls in a scene, then make a prefab or copy them into your prefab.","OK");return false;
            }
            if(context && (EditorUtility.IsPersistent(context) || !context.scene.IsValid()))context=null;
            var assets=new Assets();
            if(!assets.Complete(kind))
            {
                if(!EditorUtility.DisplayDialog("Modular UI Starter Assets","Required atlas shapes are missing. Generate the basic normal sprites and baked masks now? Existing artwork will be preserved.","Create Starter Atlases","Cancel"))return false;
                var selection=Selection.objects;var active=Selection.activeObject;
                try{ModularUISprites.DefaultUIAtlasCreator.Create();}
                finally{Selection.objects=selection;if(active)Selection.activeObject=active;}
                assets=new Assets();
                if(!assets.Complete(kind)){EditorUtility.DisplayDialog("Missing UI Shapes","Required shapes are still unavailable. Check atlas generation in the Console, then try again.","OK");return false;}
            }
            var palette=Palette;
            foreach(var role in new[]{"Button","Panel","Input"})
                if(!ModularPresetLibrary.LoadTintStyle(palette+role)){EditorUtility.DisplayDialog("Missing Tint Style",palette+role+" could not be loaded.","OK");return false;}
            if(kind!=Control.Panel && kind!=Control.FramedPanel && kind!=Control.ProgressBar && kind!=Control.Slider && kind!=Control.ScrollView && !TMP_Settings.defaultFontAsset)
            {EditorUtility.DisplayDialog("TextMeshPro Setup","Import TMP Essential Resources first so the created controls have a default font.","OK");return false;}
            Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Create Modular UI "+kind);
            GameObject root=null;
            try
            {
                Transform target=Parent(context);
                root=Build(kind,target,assets,palette);
                var custom=ModularUIThemeGenerator.DefaultPalette();
                if(custom!=null) ApplyGeneratedPalette(root,custom,false,palette);
                bool metallicLabels = custom==null && (kind == Control.Button || kind == Control.PillButton || kind == Control.CircleButton) && palette != BakedPalette.Gold && palette != BakedPalette.Silver && palette != BakedPalette.Bronze;
                foreach (var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                    StyleBakedText(label, metallicLabels);
                if(kind!=Control.Panel && kind!=Control.FramedPanel && kind!=Control.ProgressBar)EnsureEventSystem(target.gameObject.scene);
                Selection.activeGameObject=root;
                EditorSceneManager.MarkSceneDirty(root.scene);
                Undo.CollapseUndoOperations(group);
                return true;
            }
            catch(Exception e)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Create Modular UI Failed",e.Message,"OK");return false;
            }
        }
        internal static bool HasSceneUI()
        {
            var scene = SceneManager.GetActiveScene();
            return scene.GetRootGameObjects().Any(root => root.GetComponentsInChildren<Graphic>(true).Length > 0);
        }
        internal static bool CreateStarter(BakedPalette palette, string family, ModularUIColorPalette customPalette=null)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || PrefabStageUtility.GetCurrentPrefabStage()!=null) return false;
            if (HasSceneUI()) { EditorUtility.DisplayDialog("Starter UI", "This scene already contains UI graphics. Use individual controls or apply a style in the Inspector instead.", "OK"); return false; }
            var kinds = new[]{Control.FramedPanel,Control.InputField,Control.Dropdown,Control.Button,Control.Toggle};
            var assets = new Assets();
            if (!kinds.All(assets.Complete))
            {
                if (!EditorUtility.DisplayDialog("Starter UI", "Create missing starter sprites and atlases?", "Create", "Cancel")) return false;
                var selected=Selection.objects;
                try { ModularUISprites.DefaultUIAtlasCreator.Create(); }
                finally { Selection.objects=selected; }
                assets=new Assets();
                if (!kinds.All(assets.Complete)) { EditorUtility.DisplayDialog("Starter UI", "Required atlas sprites are still missing.", "OK"); return false; }
            }
            if (!TMP_Settings.defaultFontAsset) { EditorUtility.DisplayDialog("Starter UI", "Import TMP Essential Resources first.", "OK"); return false; }
            foreach(var role in new[]{"Panel","Input","Button"})
                if(!ModularPresetLibrary.LoadTintStyle(family+role)) { EditorUtility.DisplayDialog("Starter UI", "Missing style: "+family+role,"OK");return false; }
            Undo.IncrementCurrentGroup(); int group=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Create Modular UI Starter");
            try
            {
                var parent=Parent(null);
                var root=Build(Control.FramedPanel,parent,assets,palette);
                root.name="Starter UI";
                var rt=(RectTransform)root.transform; rt.sizeDelta=new Vector2(420,360);
                var title=Label(root.transform,"Welcome",TextColor(palette),new Vector2(0,1),Vector2.one,new Vector2(20,-60),new Vector2(-20,-16));title.fontSize=30;
                var input=Build(Control.InputField,root.transform,assets,palette); ((RectTransform)input.transform).anchoredPosition=new Vector2(0,66);
                var drop=Build(Control.Dropdown,root.transform,assets,palette); ((RectTransform)drop.transform).anchoredPosition=new Vector2(0,8);
                var toggle=Build(Control.Toggle,root.transform,assets,palette); ((RectTransform)toggle.transform).anchoredPosition=new Vector2(0,-48);
                var button=Build(Control.Button,root.transform,assets,palette); ((RectTransform)button.transform).anchoredPosition=new Vector2(0,-118);
                button.GetComponentInChildren<TMP_Text>().text="Continue";
                foreach(var owner in root.GetComponentsInChildren<ModularUIImage>(true))
                {
                    var tint=owner.Baked;
                    if(!tint)continue;
                    var role=new[]{"Panel","Input","Button"}.FirstOrDefault(r=>tint.CurrentPreset==palette.ToString()+r);
                    if(role==null)continue;
                    Undo.RecordObjects(new Object[]{tint,owner.GetComponent<Image>()},"Apply starter style");
                    ModularPresetLibrary.ApplyTintStyle(tint,family+role);
                    EditorUtility.SetDirty(tint); EditorUtility.SetDirty(owner.GetComponent<Image>());
                }
                if(customPalette!=null) ApplyGeneratedPalette(root,customPalette,true,palette);
                foreach(var label in root.GetComponentsInChildren<TextMeshProUGUI>(true)) StyleBakedText(label,customPalette==null && label==title);
                EnsureEventSystem(root.scene); Palette=palette; Selection.activeGameObject=root; EditorSceneManager.MarkSceneDirty(root.scene); Undo.CollapseUndoOperations(group); return true;
            }
            catch(Exception e) { Undo.RevertAllDownToGroup(group); Debug.LogException(e); return false; }
        }
        static void ApplyGeneratedPalette(GameObject root, ModularUIColorPalette palette, bool createTheme, BakedPalette previousPalette)
        {
            var theme=createTheme?Undo.AddComponent<ModularUITheme>(root):null;
            if(theme) { Undo.RecordObject(theme,"Create Theme Bindings");theme.palette=palette.Copy(); }
            foreach(var owner in root.GetComponentsInChildren<ModularUIImage>(true))
            {
                var role=ModularUIThemeGenerator.GuessRole(owner);
                ModularUIThemeGenerator.Apply(owner,palette,role);
                if(theme)theme.images.Add(new ModularUITheme.ImageBinding{image=owner,role=role});
            }
            foreach(var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                var owner=label.GetComponentInParent<ModularUIImage>(true);
                var role=owner?ModularUIThemeGenerator.GuessRole(owner):ModularPaletteRole.Panel;
                Undo.RecordObject(label,"Apply Palette Text");label.color=palette.TextColor(role);
                if(theme)theme.texts.Add(new ModularUITheme.TextBinding{text=label,role=role});
            }
            foreach(var img in root.GetComponentsInChildren<Image>(true))
            {
                if(img.GetComponent<ModularUIImage>()||img.color!=Accent(previousPalette))continue;
                Undo.RecordObject(img,"Apply Palette Accent");img.color=palette.accent;
                if(theme)theme.accents.Add(img);
            }
            if(theme)EditorUtility.SetDirty(theme);
        }
        static Transform Parent(GameObject context)
        {
            if(context && context.activeInHierarchy && context.GetComponent<RectTransform>() && context.GetComponentInParent<Canvas>()) return context.transform;
            var scene=context?context.scene:SceneManager.GetActiveScene();
            var canvas=Resources.FindObjectsOfTypeAll<Canvas>().FirstOrDefault(c=>c && c.gameObject.scene==scene && c.isRootCanvas && c.isActiveAndEnabled);
            if(canvas)return canvas.transform;
            var go=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(go,scene);Undo.RegisterCreatedObjectUndo(go,"Create Canvas");
            Undo.RecordObjects(new Object[]{go.GetComponent<Canvas>(),go.GetComponent<CanvasScaler>()},"Configure Canvas");
            go.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(960,600);scaler.matchWidthOrHeight=.5f;
            return go.transform;
        }
        static void EnsureEventSystem(Scene scene)
        {
            if(Resources.FindObjectsOfTypeAll<EventSystem>().Any(e=>e && e.gameObject.scene.IsValid() && e.gameObject.scene.isLoaded && e.isActiveAndEnabled))return;
            var go=new GameObject("EventSystem",typeof(EventSystem));SceneManager.MoveGameObjectToScene(go,scene);Undo.RegisterCreatedObjectUndo(go,"Create EventSystem");
#if ENABLE_INPUT_SYSTEM
            var inputType=Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if(inputType!=null)
            {
                var module=Undo.AddComponent(go,inputType);
                inputType.GetMethod("AssignDefaultActions",Type.EmptyTypes)?.Invoke(module,null);
                return;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            Undo.AddComponent<StandaloneInputModule>(go);
#else
            Debug.LogWarning("Modular UI: assign a compatible EventSystem input module.",go);
#endif
        }
        static GameObject Attach(GameObject go,Transform parent,Vector2 size)
        {
            Undo.RegisterCreatedObjectUndo(go,"Create UI Control");
            if(go.scene!=parent.gameObject.scene)SceneManager.MoveGameObjectToScene(go,parent.gameObject.scene);
            Undo.SetTransformParent(go.transform,parent,"Parent UI Control");
            GameObjectUtility.SetParentAndAlign(go,parent.gameObject);
            var rt=(RectTransform)go.transform;Undo.RecordObject(rt,"Layout UI");rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.pivot=new Vector2(.5f,.5f);rt.anchoredPosition=Vector2.zero;rt.sizeDelta=size;rt.localScale=Vector3.one;
            GameObjectUtility.EnsureUniqueNameForSibling(go);return go;
        }
        static GameObject Root(string name,Transform parent,Vector2 size)=>Attach(new GameObject(name,typeof(RectTransform),typeof(Image)),parent,size);
        static RectTransform Child(string name,Transform parent,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);go.layer=parent.gameObject.layer;Undo.RegisterCreatedObjectUndo(go,"Create UI Child");
            var rt=(RectTransform)go.transform;Undo.RecordObject(rt,"Layout UI");rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=offsetMin;rt.offsetMax=offsetMax;return rt;
        }
        static Image ChildImage(string name,Transform parent,Vector2 min,Vector2 max,Vector2 a,Vector2 b)=>Undo.AddComponent<Image>(Child(name,parent,min,max,a,b).gameObject);
        static void Plain(Image image,Sprite sprite,Color color,bool raycast=false)
        {Undo.RecordObject(image,"Style UI Image");image.sprite=sprite;image.type=sprite && sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;image.color=color;image.raycastTarget=raycast;}
        static void Style(Image image,Assets assets,string shape,BakedPalette palette,string role,bool raycast=true)
        {
            var sprite=assets.Mask(shape);if(!sprite)throw new InvalidOperationException("Missing mask "+shape);
            Undo.RecordObject(image,"Style UI Image");image.sprite=sprite;image.type=sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;image.raycastTarget=raycast;
            var owner=Undo.AddComponent<ModularUIImage>(image.gameObject);
            ModularUIImageInspector.Initialize(owner);
            if(!owner.Initialized || !owner.Baked.enabled)throw new InvalidOperationException("Baked renderer could not initialize.");
            Undo.RecordObjects(new Object[]{owner,owner.Baked,image},"Apply UI Style");
            owner.mode=ModularImageMode.Baked;
            owner.normalSprite=assets.Normal(shape=="PillButton"?"Pill":shape=="CircleButton"||shape=="OutlinedCircle"?"Circle":shape=="SoftButton"?"RoundedButton":"RoundedRectangle");
            if(!ModularPresetLibrary.ApplyTintStyle(owner.Baked,palette+role))throw new InvalidOperationException("Missing style "+palette+role);
            owner.Refresh();EditorUtility.SetDirty(owner);EditorUtility.SetDirty(owner.Baked);EditorUtility.SetDirty(image);
        }
        static Color Hex(string value){ColorUtility.TryParseHtmlString("#"+value,out var c);return c;}
        static Color TextColor(BakedPalette p,bool button=false)=>button && (p==BakedPalette.Gold || p==BakedPalette.Silver || p==BakedPalette.Bronze)?Hex("292017"):Hex("FFF3DA");
        static Color Accent(BakedPalette p){BakedGradient.ApplyPalette(p,new BakedGradient(),new BakedGradient(),out var fill,out var border);return fill;}
        static void StyleBakedText(TMP_Text value, bool metallic = false)
        {
            if (!(value is TextMeshProUGUI label)) return;
            var tint = label.GetComponent<UIBakedText>();
            if (!tint) tint = Undo.AddComponent<UIBakedText>(label.gameObject);
            Undo.RecordObjects(new Object[]{label,tint},"Style Baked TMP Text");
            tint.ApplyPreset(UIBakedText.TextPalette.Custom);
            tint.outlineColor = new Color(.15f,.09f,.04f,1);
            tint.outlineWidth = metallic ? .025f : 0f;
            tint.metallicStrength = metallic ? .35f : 0f;
            tint.bevelStrength = metallic ? .15f : 0f;
            tint.shadowStrength = 0f;
            tint.shadowDepth = 0f;
            tint.Refresh();
            EditorUtility.SetDirty(tint);
        }
        static TextMeshProUGUI Label(Transform parent,string text,Color color,Vector2 a,Vector2 b,Vector2 lo,Vector2 hi,TextAlignmentOptions align=TextAlignmentOptions.Center)
        {
            var label=Undo.AddComponent<TextMeshProUGUI>(Child("Label",parent,a,b,lo,hi).gameObject);Undo.RecordObject(label,"Style Label");label.font=TMP_Settings.defaultFontAsset;label.text=text;label.color=color;label.fontSize=20;label.alignment=align;label.raycastTarget=false;return label;
        }
        static void SelectableStyle(Selectable s,Graphic target)
        {Undo.RecordObject(s,"Style Selectable");s.targetGraphic=target;s.transition=Selectable.Transition.ColorTint;var colors=ColorBlock.defaultColorBlock;colors.normalColor=Color.white;colors.highlightedColor=Color.white;colors.selectedColor=Color.white;colors.pressedColor=new Color(.78f,.78f,.78f,1);colors.disabledColor=new Color(.55f,.55f,.55f,.7f);s.colors=colors;}
        static void StyleScrollbar(Scrollbar bar,Assets a,BakedPalette p)
        {
            var bg=bar.GetComponent<Image>();if(bg)Plain(bg,a.Normal("RoundedRectangle"),Hex("29232A"),true);
            if(bar.handleRect && bar.handleRect.TryGetComponent<Image>(out var handle)){Plain(handle,a.Normal("RoundedRectangle"),Accent(p),true);SelectableStyle(bar,handle);}
        }
        static DefaultControls.Resources UGUIResources(Assets a)=>new DefaultControls.Resources{standard=a.Normal("RoundedRectangle"),background=a.Normal("Rectangle"),inputField=a.Normal("RoundedRectangle"),knob=a.Normal("Circle"),mask=a.Normal("Rectangle")};
        static TMP_DefaultControls.Resources TMPResources(Assets a)=>new TMP_DefaultControls.Resources{standard=a.Normal("RoundedRectangle"),background=a.Normal("Rectangle"),inputField=a.Normal("RoundedRectangle"),knob=a.Normal("Circle"),checkmark=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),dropdown=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),mask=a.Normal("Rectangle")};
        static GameObject Build(Control c,Transform parent,Assets a,BakedPalette p)
        {
            GameObject go;Image image;
            switch(c)
            {
                case Control.Button: case Control.PillButton: case Control.CircleButton:
                    go=Root(ObjectNames.NicifyVariableName(c.ToString()),parent,c==Control.CircleButton?new Vector2(72,72):new Vector2(200,56));image=go.GetComponent<Image>();
                    Style(image,a,c==Control.CircleButton?"CircleButton":c==Control.PillButton?"PillButton":"SoftButton",p,"Button");
                    SelectableStyle(Undo.AddComponent<Button>(go),image);Label(go.transform,c==Control.CircleButton?"OK":"Button",TextColor(p,true),Vector2.zero,Vector2.one,new Vector2(8,4),new Vector2(-8,-4));return go;
                case Control.Panel: case Control.FramedPanel:
                    go=Root(ObjectNames.NicifyVariableName(c.ToString()),parent,new Vector2(400,280));Style(go.GetComponent<Image>(),a,c==Control.Panel?"SoftPanel":"FramedPanel",p,"Panel",false);return go;
                case Control.Dropdown:
                    go=Attach(TMP_DefaultControls.CreateDropdown(TMPResources(a)),parent,new Vector2(240,48));
                    var dropdown=go.GetComponent<TMP_Dropdown>();image=go.GetComponent<Image>();Style(image,a,"InputField",p,"Input");SelectableStyle(dropdown,image);
                    var template=dropdown.template.GetComponent<Image>();
                    if(template)
                    {
                        bool wasActive=template.gameObject.activeSelf;
                        Undo.RecordObject(template.gameObject,"Configure Dropdown Template");
                        template.gameObject.SetActive(true);
                        try{Style(template,a,"SoftPanel",p,"Panel");}
                        finally{template.gameObject.SetActive(wasActive);}
                    }
                    foreach(var t in go.GetComponentsInChildren<TMP_Text>(true)){Undo.RecordObject(t,"Style Dropdown Text");t.font=TMP_Settings.defaultFontAsset;t.color=TextColor(p);t.raycastTarget=false;}
                    var itemBackground=dropdown.template.Find("Viewport/Content/Item/Item Background");if(itemBackground){var bg=itemBackground.GetComponent<Image>();if(bg)Plain(bg,a.Normal("Rectangle"),Color.Lerp(Accent(p),Color.black,.75f),true);}
                    var checkmark=dropdown.template.Find("Viewport/Content/Item/Item Checkmark");if(checkmark && checkmark.TryGetComponent<Image>(out var checkImage)){Undo.RecordObject(checkImage,"Style Checkmark");checkImage.color=Accent(p);}
                    var arrow=go.transform.Find("Arrow");if(arrow && arrow.TryGetComponent<Image>(out var arrowImage)){Undo.RecordObject(arrowImage,"Style Arrow");arrowImage.color=TextColor(p);arrowImage.raycastTarget=false;}
                    foreach(var bar in dropdown.template.GetComponentsInChildren<Scrollbar>(true))StyleScrollbar(bar,a,p);
                    Undo.RecordObject(dropdown,"Configure Dropdown Options");
                    dropdown.ClearOptions();dropdown.AddOptions(new System.Collections.Generic.List<string>{"Option 1","Option 2","Option 3"});dropdown.SetValueWithoutNotify(0);dropdown.RefreshShownValue();return go;
                case Control.InputField:
                    go=Attach(TMP_DefaultControls.CreateInputField(TMPResources(a)),parent,new Vector2(240,48));
                    var input=go.GetComponent<TMP_InputField>();image=go.GetComponent<Image>();Style(image,a,"InputField",p,"Input");SelectableStyle(input,image);
                    Undo.RecordObject(input.textComponent,"Style Input Text");input.textComponent.font=TMP_Settings.defaultFontAsset;input.textComponent.color=TextColor(p);if(input.placeholder is TMP_Text placeholder){Undo.RecordObject(placeholder,"Style Placeholder");placeholder.font=TMP_Settings.defaultFontAsset;placeholder.text="Enter text...";placeholder.color=new Color(.8f,.76f,.7f,1);}return go;
                case Control.Toggle:
                    go=Attach(new GameObject("Toggle",typeof(RectTransform),typeof(Toggle)),parent,new Vector2(200,44));
                    image=ChildImage("Background",go.transform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(0,-16),new Vector2(32,16));Style(image,a,"OutlinedCircle",p,"Input");
                    var mark=ChildImage("Indicator",image.transform,Vector2.zero,Vector2.one,new Vector2(8,8),new Vector2(-8,-8));Plain(mark,a.Normal("Circle"),Accent(p));
                    var toggle=go.GetComponent<Toggle>();Undo.RecordObject(toggle,"Configure Toggle");toggle.graphic=mark;SelectableStyle(toggle,image);toggle.isOn=true;
                    Label(go.transform,"Toggle",TextColor(p),Vector2.zero,Vector2.one,new Vector2(42,0),Vector2.zero,TextAlignmentOptions.MidlineLeft).raycastTarget=true;return go;
                case Control.Slider: case Control.ProgressBar:
                    go=Root(c==Control.Slider?"Slider":"Progress Bar",parent,new Vector2(240,32));image=go.GetComponent<Image>();Style(image,a,"InputField",p,"Input",c==Control.Slider);
                    var fillArea=Child("Fill Area",go.transform,Vector2.zero,Vector2.one,new Vector2(6,6),new Vector2(-6,-6));
                    var fill=ChildImage("Fill",fillArea,Vector2.zero,new Vector2(.65f,1),Vector2.zero,Vector2.zero);Plain(fill,a.Normal("RoundedRectangle"),Accent(p));
                    var slider=Undo.AddComponent<Slider>(go);Undo.RecordObject(slider,"Configure Slider");slider.fillRect=fill.rectTransform;slider.minValue=0;slider.maxValue=1;slider.direction=Slider.Direction.LeftToRight;
                    if(c==Control.Slider){var slideArea=Child("Handle Slide Area",go.transform,Vector2.zero,Vector2.one,new Vector2(16,0),new Vector2(-16,0));var handle=ChildImage("Handle",slideArea,new Vector2(.65f,.5f),new Vector2(.65f,.5f),new Vector2(-16,-16),new Vector2(16,16));Style(handle,a,"CircleButton",p,"Button");slider.handleRect=handle.rectTransform;SelectableStyle(slider,handle);}
                    else{slider.interactable=false;slider.transition=Selectable.Transition.None;slider.targetGraphic=null;}
                    slider.SetValueWithoutNotify(.65f);return go;
                case Control.ScrollView:
                    go=Attach(DefaultControls.CreateScrollView(UGUIResources(a)),parent,new Vector2(360,260));image=go.GetComponent<Image>();Style(image,a,"SoftPanel",p,"Panel");
                    var scroll=go.GetComponent<ScrollRect>();Undo.RecordObject(scroll,"Configure Scroll View");scroll.horizontal=false;if(scroll.horizontalScrollbar){Undo.RecordObject(scroll.horizontalScrollbar.gameObject,"Configure Scrollbars");scroll.horizontalScrollbar.gameObject.SetActive(false);scroll.horizontalScrollbar=null;}
                    if(scroll.viewport){var viewportImage=scroll.viewport.GetComponent<Image>();if(viewportImage)Plain(viewportImage,a.Normal("Rectangle"),Color.white,true);var mask=scroll.viewport.GetComponent<Mask>();if(mask){Undo.RecordObject(mask,"Configure Viewport Mask");mask.showMaskGraphic=false;}}
                    if(scroll.verticalScrollbar)StyleScrollbar(scroll.verticalScrollbar,a,p);
                    if(scroll.content){Undo.RecordObject(scroll.content,"Layout Scroll Content");scroll.content.anchorMin=new Vector2(0,1);scroll.content.anchorMax=new Vector2(1,1);scroll.content.pivot=new Vector2(.5f,1);scroll.content.anchoredPosition=Vector2.zero;scroll.content.sizeDelta=new Vector2(0,480);}
                    return go;
                default:throw new ArgumentOutOfRangeException(nameof(c));
            }
        }
    }
}
