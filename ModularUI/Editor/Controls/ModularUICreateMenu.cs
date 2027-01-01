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
    internal sealed partial class ModularUICreateMenu : EditorWindow
    {
        internal static bool ScreenBuildAllowed => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && !EditorApplication.isUpdating && PrefabStageUtility.GetCurrentPrefabStage()==null;

        enum Control { Button, Panel, Dropdown, InputField, Toggle, Slider, ProgressBar, ScrollView, Text, Image }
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
            using(var theme=ModularUIEffects.EditorDesignerTheme.Open(this))DrawThemedGUI();
        }
        void DrawThemedGUI()
        {
            EditorGUILayout.LabelField("Create Styled UI", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Choose a palette and a functional uGUI control. Quick creation menu commands reuse the selected palette.", MessageType.Info);
            var p = Palette;
            int index = ModularUIEffects.DesignerDropdown.Popup("Palette", Array.IndexOf(Palettes,p), Palettes.Select(x=>ObjectNames.NicifyVariableName(x.ToString())).ToArray());
            Palette = Palettes[index];
            var custom=ModularUIThemeGenerator.DefaultPalette();
            if(custom!=null){EditorGUILayout.LabelField("Custom default",custom.name);if(GUILayout.Button("Use built-in palette instead"))ModularUIThemeGenerator.SetDefault(null);}
            control = (Control)ModularUIEffects.DesignerDropdown.EnumPopup("Control",control);
            parent = (GameObject)EditorGUILayout.ObjectField("Parent (optional)",parent,typeof(GameObject),true);
            if(GUILayout.Button("Create",GUILayout.Height(30)) && Create(control,parent)) Close();
        }
        static GameObject Context(MenuCommand c) => c.context as GameObject ?? Selection.activeGameObject;
        [MenuItem("GameObject/Modular UI/Create Image", false, 19)] static void ImageMenu(MenuCommand c)=>Create(Control.Image,Context(c));
        [MenuItem("GameObject/Modular UI/Button", false, 20)] static void ButtonMenu(MenuCommand c)=>Create(Control.Button,Context(c));
        public static void TextMenu(MenuCommand command)
        {
            Create(Control.Text, Context(command));
        }
        [MenuItem("GameObject/Modular UI/Panel", false, 30)] static void PanelMenu(MenuCommand c)=>Create(Control.Panel,Context(c));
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
                    case Control.Image: return Mask("Rectangle") && Normal("Rectangle");
                    case Control.Button: return Mask("SoftButton");
                    case Control.Panel: return Mask("SoftPanel");
                    case Control.Dropdown: return Mask("InputField") && Mask("SoftPanel") && Mask("SoftButton") && Mask("Rectangle") && Mask("DropdownArrow") && Mask("Checkmark") && Normal("Rectangle") && Normal("RoundedRectangle") && Normal("Circle");
                    case Control.InputField: return Mask("InputField") && Normal("Rectangle") && Normal("RoundedRectangle");
                    case Control.Toggle: return Mask("OutlinedCircle") && Mask("CircleButton") && Normal("Circle");
                    case Control.Slider: return Mask("CircleRing") && Mask("ArcRing") && Mask("InputField") && Mask("SoftButton") && Mask("CircleButton") && Normal("RoundedRectangle");
                    case Control.ProgressBar: return Mask("CircleRing") && Mask("ArcRing") && Mask("InputField") && Mask("SoftButton") && Normal("RoundedRectangle");
                    case Control.ScrollView: return Mask("SoftPanel") && Mask("InputField") && Mask("SoftButton") && Mask("Rectangle") && Normal("Rectangle") && Normal("RoundedRectangle") && Normal("Circle");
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
            var assets=kind==Control.Text?null:new Assets();
            if(kind!=Control.Text && !assets.Complete(kind))
            {
                if(!EditorUtility.DisplayDialog("Modular UI Starter Assets","Required atlas shapes are missing. Generate the basic normal sprites and baked masks now? Existing artwork will be preserved.","Create Starter Atlases","Cancel"))return false;
                var selection=Selection.objects;var active=Selection.activeObject;
                try{ModularUISprites.DefaultUIAtlasCreator.Create();}
                finally{Selection.objects=selection;if(active)Selection.activeObject=active;}
                assets=new Assets();
                if(!assets.Complete(kind)){EditorUtility.DisplayDialog("Missing UI Shapes","Required shapes are still unavailable. Check atlas generation in the Console, then try again.","OK");return false;}
            }
            var palette=Palette;
            foreach(var role in kind==Control.Text?Array.Empty<string>():kind==Control.Image?new[]{"Panel"}:new[]{"Button","Panel","Input"})
                if(!ModularPresetLibrary.LoadTintStyle(palette+role)){EditorUtility.DisplayDialog("Missing Tint Style",palette+role+" could not be loaded.","OK");return false;}
            if(kind!=Control.Image && kind!=Control.Panel && kind!=Control.ProgressBar && kind!=Control.Slider && kind!=Control.ScrollView && !TMP_Settings.defaultFontAsset)
            {EditorUtility.DisplayDialog("TextMeshPro Setup","Import TMP Essential Resources first so the created controls have a default font.","OK");return false;}
            Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Create Modular UI "+kind);
            GameObject root=null;
            try
            {
                Transform target=Parent(context);
                root=Build(kind,target,assets,palette);
                var custom=ModularUIThemeGenerator.DefaultPalette();
                EnsureGraphicControllers(root,assets,palette);
                bool metallicLabels = custom==null && (kind == Control.Button) && palette != BakedPalette.Gold && palette != BakedPalette.Yellow && palette != BakedPalette.Silver && palette != BakedPalette.Bronze;
                foreach (var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                    StyleBakedText(label, metallicLabels,palette);
                if(custom!=null) ApplyGeneratedPalette(root,custom,false,palette);
                if(kind!=Control.Image && kind!=Control.Panel && kind!=Control.ProgressBar && kind!=Control.Text)EnsureEventSystem(target.gameObject.scene);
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
            var kinds = new[]{Control.Panel,Control.InputField,Control.Dropdown,Control.Button,Control.Toggle};
            var assets = new Assets();
            if (!kinds.All(assets.Complete) || !assets.Mask("FramedPanel"))
            {
                if (!EditorUtility.DisplayDialog("Starter UI", "Create missing starter sprites and atlases?", "Create", "Cancel")) return false;
                var selected=Selection.objects;
                try { ModularUISprites.DefaultUIAtlasCreator.Create(); }
                finally { Selection.objects=selected; }
                assets=new Assets();
                if (!kinds.All(assets.Complete) || !assets.Mask("FramedPanel")) { EditorUtility.DisplayDialog("Starter UI", "Required atlas sprites are still missing.", "OK"); return false; }
            }
            if (!TMP_Settings.defaultFontAsset) { EditorUtility.DisplayDialog("Starter UI", "Import TMP Essential Resources first.", "OK"); return false; }
            foreach(var role in new[]{"Panel","Input","Button"})
                if(!ModularPresetLibrary.LoadTintStyle(family+role)) { EditorUtility.DisplayDialog("Starter UI", "Missing style: "+family+role,"OK");return false; }
            Undo.IncrementCurrentGroup(); int group=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Create Modular UI Starter");
            try
            {
                var parent=Parent(null);
                var root=Build(Control.Panel,parent,assets,palette,true);
                root.name="Starter UI";
                var rt=(RectTransform)root.transform; rt.sizeDelta=new Vector2(420,360);
                var title=Label(root.transform,"Welcome",TextColor(palette),new Vector2(0,1),Vector2.one,new Vector2(20,-60),new Vector2(-20,-16));title.fontSize=30;
                var input=Build(Control.InputField,root.transform,assets,palette); ((RectTransform)input.transform).anchoredPosition=new Vector2(0,66);
                var drop=Build(Control.Dropdown,root.transform,assets,palette); ((RectTransform)drop.transform).anchoredPosition=new Vector2(0,8);
                var toggle=Build(Control.Toggle,root.transform,assets,palette); ((RectTransform)toggle.transform).anchoredPosition=new Vector2(0,-48);
                var button=Build(Control.Button,root.transform,assets,palette); ((RectTransform)button.transform).anchoredPosition=new Vector2(0,-118);
                button.GetComponentInChildren<TMP_Text>().text="Continue";
                EnsureGraphicControllers(root,assets,palette);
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
                foreach(var label in root.GetComponentsInChildren<TextMeshProUGUI>(true)) StyleBakedText(label,customPalette==null && label==title,palette);
                if(customPalette!=null) ApplyGeneratedPalette(root,customPalette,true,palette);
                EnsureEventSystem(root.scene); Palette=palette; Selection.activeGameObject=root; EditorSceneManager.MarkSceneDirty(root.scene); Undo.CollapseUndoOperations(group); return true;
            }
            catch(Exception e) { Undo.RevertAllDownToGroup(group); Debug.LogException(e); return false; }
        }
        static void EnsureGraphicControllers(GameObject root, Assets assets, BakedPalette palette)
        {
            foreach(var image in root.GetComponentsInChildren<Image>(true))
            {
                var owner=image.GetComponent<ModularUIImage>();
                if(owner && owner.Initialized && owner.mode==ModularImageMode.Baked)continue;
                string name=image.name.ToLowerInvariant();
                string shape="SoftPanel", role="Panel";
                if(name.Contains("arrow")){shape="DropdownArrow";role="Button";}
                else if(name.Contains("checkmark")){shape="Checkmark";role="Button";}
                else if(name=="viewport"){shape="Rectangle";role="Panel";}
                else if(name.Contains("indicator")){shape="CircleButton";role="Button";}
                else if(name.Contains("fill")||name.Contains("handle")){shape="SoftButton";role="Button";}
                else if(image.GetComponent<Scrollbar>()){shape="InputField";role="Input";}
                else if(name.Contains("item background")){shape="Rectangle";role="Panel";}
                else if(name.Contains("background")){shape="InputField";role="Input";}
                var original=image.sprite;
                bool raycast=image.raycastTarget;
                Style(image,assets,shape,palette,role,raycast);
                owner=image.GetComponent<ModularUIImage>();
                if(original && !ModularUIImage.LooksLikeMask(original))owner.normalSprite=original;
                EditorUtility.SetDirty(owner);
            }
            foreach(var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                var owner=label.GetComponent<ModularUIImage>();
                if(!owner || !owner.Initialized || owner.mode!=ModularImageMode.Baked)StyleBakedText(label,false,palette);
            }
        }
        static void ApplyGeneratedPalette(GameObject root, ModularUIColorPalette palette, bool createTheme, BakedPalette previousPalette)
        {
            var theme=createTheme?Undo.AddComponent<ModularUITheme>(root):null;
            if(theme) { Undo.RecordObject(theme,"Create Theme Bindings");theme.palette=palette.Copy(); }
            foreach(var owner in root.GetComponentsInChildren<ModularUIImage>(true))
            {
                if(owner.IsText)continue;
                var role=ModularUIThemeGenerator.GuessRole(owner);
                ModularUIThemeGenerator.Apply(owner,palette,role);
                if(theme)theme.images.Add(new ModularUITheme.ImageBinding{image=owner,role=role});
            }
            foreach(var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                var owner=label.transform.parent ? label.transform.parent.GetComponentInParent<ModularUIImage>(true) : null;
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
            var owner=image.GetComponent<ModularUIImage>();
            if(!owner)owner=Undo.AddComponent<ModularUIImage>(image.gameObject);
            if(!owner.Initialized)ModularUIImageInspector.Initialize(owner);
            if(!owner.Initialized || !owner.Baked)throw new InvalidOperationException("Baked renderer could not initialize.");
            owner.bakedSprite=sprite;
            Undo.RecordObjects(new Object[]{owner,owner.Baked,image},"Apply UI Style");
            owner.mode=ModularImageMode.Baked;
            owner.normalSprite=assets.Normal(shape=="PillButton"?"Pill":shape=="CircleButton"||shape=="OutlinedCircle"?"Circle":shape=="SoftButton"?"RoundedButton":"RoundedRectangle");
            if(!ModularPresetLibrary.ApplyTintStyle(owner.Baked,palette+role))throw new InvalidOperationException("Missing style "+palette+role);
            owner.Refresh();if(owner.ActiveMode!=ModularImageMode.Baked || !string.IsNullOrEmpty(owner.Status))throw new InvalidOperationException("Baked image: "+owner.Status);EditorUtility.SetDirty(owner);EditorUtility.SetDirty(owner.Baked);EditorUtility.SetDirty(image);
        }
        static Color Hex(string value){ColorUtility.TryParseHtmlString("#"+value,out var c);return c;}
        static Color TextColor(BakedPalette p,bool button=false)=>(p==BakedPalette.LiquidGlass || p==BakedPalette.FrostedGlass)?Hex("172B3B"):button && (p==BakedPalette.Gold || p==BakedPalette.Yellow || p==BakedPalette.Silver || p==BakedPalette.Bronze)?Hex("292017"):Hex("FFF3DA");
        static Color Accent(BakedPalette p){BakedGradient.ApplyPalette(p,new BakedGradient(),new BakedGradient(),out var fill,out var border);return fill;}
        static void StyleBakedText(TMP_Text value, bool metallic = false, BakedPalette palette = BakedPalette.Custom)
        {
            if (!(value is TextMeshProUGUI label)) return;
            var tint = label.GetComponent<UIBakedText>();
            if (!tint) tint = Undo.AddComponent<UIBakedText>(label.gameObject);
            Undo.RecordObjects(new Object[]{label,tint},"Style Baked TMP Text");
            var color=label.color;
            var preset=label.name.IndexOf("Placeholder",StringComparison.OrdinalIgnoreCase)>=0 ? UIBakedText.TextPalette.Placeholder :
                color.grayscale<.45f ? UIBakedText.TextPalette.DarkLabel : metallic ? UIBakedText.TextPalette.MetallicLabel : UIBakedText.TextPalette.LightLabel;
            if(palette==BakedPalette.LiquidGlass || palette==BakedPalette.FrostedGlass)
            {
                tint.ApplyPreset(UIBakedText.TextPalette.DarkLabel);
                label.color=label.name.IndexOf("Placeholder",StringComparison.OrdinalIgnoreCase)>=0?Hex("344B5A"):Hex("172B3B");
            }
            else tint.ApplyPreset(preset);
            tint.Refresh();
            EditorUtility.SetDirty(tint);
            var owner=label.GetComponent<ModularUIImage>();
            if(!owner)owner=Undo.AddComponent<ModularUIImage>(label.gameObject);
            if(!owner.Initialized)ModularUIImageInspector.Initialize(owner);
            owner.SetMode(ModularImageMode.Baked);
            if(!owner.Initialized || owner.ActiveMode!=ModularImageMode.Baked || !string.IsNullOrEmpty(owner.Status))throw new InvalidOperationException("Baked text: "+owner.Status);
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
        static GameObject Build(Control c,Transform parent,Assets a,BakedPalette p,bool framed=false)
        {
            switch(c)
            {
                case Control.Image: return BuildImage(parent,a,p);
                case Control.Text: return BuildText(parent,a,p);
                case Control.Button: return BuildButton(parent,a,p);
                case Control.Panel: return BuildPanel(parent,a,p,framed);
                case Control.Dropdown: return BuildDropdown(parent,a,p);
                case Control.InputField: return BuildInputField(parent,a,p);
                case Control.Toggle: return BuildToggle(parent,a,p);
                case Control.Slider: case Control.ProgressBar: return BuildRange(c,parent,a,p);
                case Control.ScrollView: return BuildScrollView(parent,a,p);
                default:throw new ArgumentOutOfRangeException(nameof(c));
            }
        }
    }
}
