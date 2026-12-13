using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    [CustomEditor(typeof(UIBakedSprite)), CanEditMultipleObjects]
    public sealed class UIBakedSpriteInspector : Editor
    {
        readonly BakedAtlasPicker atlasPicker = new BakedAtlasPicker();

        bool fillOpen, lightingOpen, borderOpen, shineOpen;

        void OnEnable() { EditorApplication.projectChanged += OnProjectChanged; }
        void OnDisable() { EditorApplication.projectChanged -= OnProjectChanged; }
        void OnProjectChanged() { atlasPicker.Invalidate(); Repaint(); }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.Space(3);
            EditorGUILayout.LabelField("Sprite & Style", EditorStyles.boldLabel);
            DrawAtlas();
            DrawStyleAndEffects();
        }

        internal void DrawAtlas() { atlasPicker.Draw(targets); }

        internal void DrawStyleAndEffects()
        {
            DrawPalette();
            serializedObject.Update();
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Baked Effects",EditorStyles.boldLabel);
            if(EffectHeader(ref fillOpen,"Fill & Gradient"))
            {
                using(new EditorGUI.IndentLevelScope())
                {
                    Heading("Base Fill");
                    DrawFillColor();
                    Fields("fillBrightness","fillSaturation");
                    Heading("Gradient");
                    DrawGradient("fillGradient");
                }
            }
            if(EffectHeader(ref borderOpen,"Border","borderEnabled"))
            {
                using(new EditorGUI.IndentLevelScope()) DrawBorder();
            }
            if(EffectHeader(ref lightingOpen,"Bevel","bevelLightingEnabled"))
            {
                using(new EditorGUI.IndentLevelScope())
                {
                    Heading("Light Response");
                    Fields("highlightStrength","highlightColor","shadowStrength","lightingContrast");
                    Heading("Lighting Options");
                    Fields("adaptiveHighlights");
                }
            }
            if(EffectHeader(ref shineOpen,"Shine","shine.enabled"))
            {
                using(new EditorGUI.IndentLevelScope())
                {
                    var shine=serializedObject.FindProperty("shine");
                    Heading("Appearance");
                    RelativeFields(shine,"preset","region","intensity","width","angle");
                    Heading("Timing");
                    RelativeFields(shine,"duration","interval");
                    if(shine?.FindPropertyRelative("enabled") is SerializedProperty shineEnabled && !shineEnabled.boolValue)EditorGUILayout.LabelField("Disabled — settings retained",EditorStyles.miniLabel);
                }
            }
            serializedObject.ApplyModifiedProperties();
        }

        bool EffectHeader(ref bool open,string title,string toggle=null)
        {
            var enabled=toggle==null?null:toggle=="shine.enabled"?serializedObject.FindProperty("shine")?.FindPropertyRelative("enabled"):serializedObject.FindProperty(toggle);
            using(new EditorGUILayout.HorizontalScope())
            {
                open=EditorGUILayout.Foldout(open,title,true);
                if(enabled!=null)
                {
                    bool mixed=EditorGUI.showMixedValue;
                    EditorGUI.showMixedValue=enabled.hasMultipleDifferentValues;
                    EditorGUI.BeginChangeCheck();
                    bool value=EditorGUILayout.Toggle(enabled.boolValue,GUILayout.Width(20));
                    if(EditorGUI.EndChangeCheck()) { enabled.boolValue=value; if(value)open=true; }
                    EditorGUI.showMixedValue=mixed;
                }
            }
            return open && (title!="Border" || enabled==null || enabled.boolValue || enabled.hasMultipleDifferentValues);
        }
        void DrawFillColor()
        {
            var first=(UIBakedSprite)target;
            var color=first.FillColor;
            bool mixed=false;
            foreach(var obj in targets)if(((UIBakedSprite)obj).FillColor!=color){mixed=true;break;}
            EditorGUI.showMixedValue=mixed;
            EditorGUI.BeginChangeCheck();
            var next=EditorGUILayout.ColorField("Fill Color",color);
            bool changed=EditorGUI.EndChangeCheck();EditorGUI.showMixedValue=false;
            if(!changed)return;
            foreach(var obj in targets)
            {
                var t=(UIBakedSprite)obj;var image=t.GetComponent<UnityEngine.UI.Image>();
                if(!image)continue;
                Undo.RecordObjects(new Object[]{t,image},"Change Fill Color");
                t.FillColor=next;Persist(t,image);
            }
        }
        static void Heading(string label) { EditorGUILayout.LabelField(label,EditorStyles.miniBoldLabel); }
        void Fields(params string[] names)
        {
            foreach(var name in names) { var p=serializedObject.FindProperty(name); if(p!=null) EditorGUILayout.PropertyField(p,false); }
        }
        static void RelativeFields(SerializedProperty parent,params string[] names)
        {
            foreach(var name in names)
            {
                var p=parent?.FindPropertyRelative(name);
                if(p!=null)EditorGUILayout.PropertyField(p,true);
                else EditorGUILayout.HelpBox("Missing setting: "+name,MessageType.Warning);
            }
        }
        void DrawGradient(string path)
        {
            var mode=serializedObject.FindProperty(path+".mode");
            if(mode==null)return;
            EditorGUILayout.PropertyField(mode);
            if(mode.hasMultipleDifferentValues || mode.enumValueIndex!=(int)BakedGradientMode.Solid)
                Fields(path+".bottom");
            if(mode.hasMultipleDifferentValues || mode.enumValueIndex==(int)BakedGradientMode.Angled || mode.enumValueIndex==(int)BakedGradientMode.Metallic)
                Fields(path+".angle");
            if(mode.hasMultipleDifferentValues || mode.enumValueIndex==(int)BakedGradientMode.Metallic)
                Fields(path+".metallicStrength");
        }

        static string GeneratedName(UIBakedSprite sprite, TextAsset[] assets)
        {
            if(!string.IsNullOrEmpty(sprite.GeneratedPalette))return sprite.GeneratedPalette;
            if(sprite.SelectedPalette!=BakedPalette.Custom)return null;
            foreach(var asset in assets)
                foreach(ModularPaletteRole role in System.Enum.GetValues(typeof(ModularPaletteRole)))
                    if(sprite.AppliedStyleName==asset.name+" "+role)return asset.name;
            return null;
        }

        void DrawPalette()
        {
            var assets=ModularUIColorPalette.Assets();
            var builtins=(BakedPalette[])System.Enum.GetValues(typeof(BakedPalette));
            var labels=new System.Collections.Generic.List<string>();
            foreach(var value in builtins)labels.Add(value.ToString());
            foreach(var asset in assets)labels.Add(System.Array.Exists(builtins,v=>v.ToString()==asset.name)?asset.name+" (Generated)":asset.name);
            var first=(UIBakedSprite)target;
            var generated=GeneratedName(first,assets);
            int index=System.Array.IndexOf(builtins,first.SelectedPalette);
            if(!string.IsNullOrEmpty(generated))
            {
                int found=System.Array.FindIndex(assets,a=>a.name==generated);
                if(found>=0)index=builtins.Length+found;
                else {index=labels.Count;labels.Add(generated+" (Missing)");}
            }
            bool mixed=false;
            foreach(var obj in targets)
            {
                var t=(UIBakedSprite)obj;
                if(t.SelectedPalette!=first.SelectedPalette||GeneratedName(t,assets)!=generated){mixed=true;break;}
            }
            var paletteRow=EditorGUILayout.GetControlRect();
            var controls=EditorGUI.PrefixLabel(paletteRow,new GUIContent("Palette"));
            const float gap=4f;
            float half=Mathf.Max(0f,(controls.width-gap)*0.5f);
            var popupRect=new Rect(controls.x,controls.y,half,controls.height);
            var generatorRect=new Rect(controls.x+half+gap,controls.y,half,controls.height);
            bool previousMixed=EditorGUI.showMixedValue;
            int previousIndent=EditorGUI.indentLevel;
            EditorGUI.indentLevel=0;
            EditorGUI.showMixedValue=mixed;
            EditorGUI.BeginChangeCheck();
            int next=EditorGUI.Popup(popupRect,Mathf.Max(0,index),labels.ToArray());
            bool changed=EditorGUI.EndChangeCheck();
            EditorGUI.showMixedValue=previousMixed;
            string generatorLabel=half>=145f?"Open Palette Generator":"Generator";
            if(GUI.Button(generatorRect,new GUIContent(generatorLabel,"Open Palette Generator")))ModularUIThemeGenerator.Open();
            EditorGUI.indentLevel=previousIndent;
            if(changed && next<builtins.Length+assets.Length)
            {
                if(next<builtins.Length)ApplyBuiltIn(builtins[next]);
                else
                {
                    var p=ModularUIColorPalette.Load(assets[next-builtins.Length].name);
                    if(p!=null)foreach(var obj in targets)
                    {
                        var t=(UIBakedSprite)obj;
                        var owner=t.GetComponent<ModularUIImage>();
                        var role=owner?ModularUIThemeGenerator.GuessRole(owner):GuessRole(t);
                        ApplyGenerated(t,p,role);
                    }
                }
                serializedObject.Update();Repaint();return;
            }
            string current=first.CurrentPreset;
            foreach(var obj in targets)if(((UIBakedSprite)obj).CurrentPreset!=current){current="Mixed";break;}
            using(new EditorGUI.DisabledScope(mixed))
            {
                if(string.IsNullOrEmpty(generated))
                    ModularPresetPicker.Draw("Style: "+ObjectNames.NicifyVariableName(current),"TintStyles",ApplyStyle,current,
                        asset=>ModularPresetLibrary.StylePalette(asset.text,asset.name)==first.SelectedPalette);
                else if(GUILayout.Button("Style: "+current,EditorStyles.popup))
                {
                    var menu=new GenericMenu();var p=ModularUIColorPalette.Load(generated);
                    if(p!=null)foreach(ModularPaletteRole role in System.Enum.GetValues(typeof(ModularPaletteRole)))
                    {
                        var r=role;menu.AddItem(new GUIContent(r.ToString()),current==p.StyleName(r),()=>{
                            foreach(var obj in targets)if(obj)ApplyGenerated((UIBakedSprite)obj,p,r);
                            serializedObject.Update();Repaint();});
                    }
                    else menu.AddDisabledItem(new GUIContent("Palette asset missing"));
                    menu.ShowAsContext();
                }
            }
        }
        static ModularPaletteRole GuessRole(UIBakedSprite t)
        {
            if(t.GetComponent<TMPro.TMP_InputField>()||t.GetComponent<TMPro.TMP_Dropdown>())return ModularPaletteRole.Input;
            if(t.GetComponent<UnityEngine.UI.Button>())return ModularPaletteRole.Button;
            foreach(ModularPaletteRole role in System.Enum.GetValues(typeof(ModularPaletteRole)))
                if((t.AppliedStyleName??"").EndsWith(" "+role,System.StringComparison.OrdinalIgnoreCase))return role;
            return ModularPaletteRole.Panel;
        }
        void ApplyBuiltIn(BakedPalette palette)
        {
            foreach(var obj in targets)
            {
                var t=(UIBakedSprite)obj;var image=t.GetComponent<UnityEngine.UI.Image>();
                if(!image)continue;Undo.RecordObjects(new Object[]{t,image},"Apply Palette");t.ApplyPalette(palette);Persist(t,image);
            }
        }
        static void ApplyGenerated(UIBakedSprite t,ModularUIColorPalette p,ModularPaletteRole role)
        {
            var image=t.GetComponent<UnityEngine.UI.Image>();if(!image)return;
            Undo.RecordObjects(new Object[]{t,image},"Apply Generated Palette");
            t.ImportStyleJson(p.StyleJson(role),p.StyleName(role));Persist(t,image);
        }
        static void Persist(UIBakedSprite t,UnityEngine.UI.Image image)
        {
            EditorUtility.SetDirty(t);EditorUtility.SetDirty(image);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);PrefabUtility.RecordPrefabInstancePropertyModifications(image);
        }

        void ApplyStyle(TextAsset asset)
        {
            foreach (var obj in targets)
            {
                var sprite = (UIBakedSprite)obj;
                var image = sprite.GetComponent<UnityEngine.UI.Image>();
                if (!image) continue;
                Undo.RecordObjects(new Object[] { sprite, image }, "Apply Tint Style");
                try
                {
                    sprite.ImportStyleJson(asset.text, asset.name);
                    EditorUtility.SetDirty(sprite);
                    EditorUtility.SetDirty(image);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(sprite);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(image);
                }
                catch (System.Exception e) { Debug.LogError(e.Message, sprite); }
            }
            serializedObject.Update();
            Repaint();
        }

        void ApplyBorder(BakedBorderPreset preset)
        {
            Undo.RecordObjects(targets, "Apply Border Preset");
            foreach (var obj in targets)
            {
                var sprite = (UIBakedSprite)obj;
                sprite.ApplyBorderPreset(preset);
                EditorUtility.SetDirty(sprite);
                PrefabUtility.RecordPrefabInstancePropertyModifications(sprite);
            }
            serializedObject.Update();
            Repaint();
        }

        void DrawBorder()
        {
            EditorGUILayout.Space();
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                Heading("Border Core");
                var first = ((UIBakedSprite)target).CurrentBorderPreset;
                bool mixed = false;
                foreach (var obj in targets)
                    if (((UIBakedSprite)obj).CurrentBorderPreset != first) { mixed = true; break; }
                if (GUILayout.Button("Border Preset: " + (mixed ? "Mixed" : first.ToString()), EditorStyles.popup))
                {
                    var menu = new GenericMenu();
                    foreach (BakedBorderPreset option in System.Enum.GetValues(typeof(BakedBorderPreset)))
                    {
                        if (option == BakedBorderPreset.Custom) continue;
                        var choice = option;
                        menu.AddItem(new GUIContent(choice.ToString()), !mixed && first == choice, () => ApplyBorder(choice));
                    }
                    menu.ShowAsContext();
                }
                EditorGUI.indentLevel++;
                try
                {
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("borderStrength"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("borderBrightness"));
                    Heading("Color & Gradient");
                    Fields("borderColor");
                    DrawGradient("borderGradient");
                }
                finally { EditorGUI.indentLevel--; }
            }
        }
    }
}
