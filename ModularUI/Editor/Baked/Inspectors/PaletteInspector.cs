using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class UIBakedSpriteInspector
    {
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
            foreach(var value in builtins)labels.Add(ObjectNames.NicifyVariableName(value.ToString()));
            foreach(var asset in assets)labels.Add(System.Array.Exists(builtins,v=>v.ToString()==asset.name||ObjectNames.NicifyVariableName(v.ToString())==asset.name)?asset.name+" (Generated)":asset.name);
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
                        ApplyGenerated(t,p,role,true);
                    }
                }
                serializedObject.Update();Repaint();GUIUtility.ExitGUI();return;
            }
            string current=first.CurrentPreset;
            foreach(var obj in targets)if(((UIBakedSprite)obj).CurrentPreset!=current){current="Mixed";break;}
            var styleRow=EditorGUILayout.GetControlRect();
            const float styleGap=4f;
            float styleHalf=Mathf.Max(0f,(styleRow.width-styleGap)*.5f);
            var shapeRect=new Rect(styleRow.x,styleRow.y,styleHalf,styleRow.height);
            var styleRect=new Rect(styleRow.x+styleHalf+styleGap,styleRow.y,styleHalf,styleRow.height);
            atlasPicker.DrawShape(shapeRect,targets);
            {
                // Universal appearances are palette-independent, including mixed selections.
                string display=StyleDisplay(first);
                foreach(var obj in targets)if(StyleDisplay((UIBakedSprite)obj)!=display){display="Mixed";break;}
                if(GUI.Button(styleRect,new GUIContent("Style: "+display,"Finish: "+display+" | Palette style: "+current),EditorStyles.popup))
                {
                    if(mixed)
                    {
                        var menu=new GenericMenu();AddAppearanceEntries(menu);
                        menu.AddDisabledItem(new GUIContent("Select one palette for named styles"));menu.ShowAsContext();
                    }
                    else if(string.IsNullOrEmpty(generated))
                        ModularPresetPicker.Show("TintStyles",ApplyStyle,current,asset=>ModularPresetLibrary.StylePalette(asset.text,asset.name)==first.SelectedPalette,AddAppearanceEntries,"Palette Styles/");
                    else
                    {
                        var menu=new GenericMenu();AddAppearanceEntries(menu);var p=ModularUIColorPalette.Load(generated);
                        if(p!=null)foreach(ModularPaletteRole role in System.Enum.GetValues(typeof(ModularPaletteRole)))
                        {
                            var r=role;menu.AddItem(new GUIContent("Palette Styles/"+r),current==p.StyleName(r),()=>{
                                foreach(var obj in targets)if(obj)ApplyGenerated((UIBakedSprite)obj,p,r);
                                serializedObject.Update();Repaint();});
                        }
                        else menu.AddDisabledItem(new GUIContent("Palette asset missing"));
                        menu.ShowAsContext();
                    }
                }
            }
        }
        static ModularPaletteRole GuessRole(UIBakedSprite t)
        {
            if(t.GetComponent<TMPro.TMP_InputField>()||t.GetComponent<TMPro.TMP_Dropdown>())return ModularPaletteRole.Input;
            if(t.GetComponent<UnityEngine.UI.Button>())return ModularPaletteRole.Button;
            foreach(ModularPaletteRole role in System.Enum.GetValues(typeof(ModularPaletteRole)))
                if((t.AppliedStyleName??"").EndsWith(role.ToString(),System.StringComparison.OrdinalIgnoreCase))return role;
            if(t.GetComponentInParent<TMPro.TMP_InputField>()||t.GetComponentInParent<TMPro.TMP_Dropdown>())return ModularPaletteRole.Input;
            if(t.GetComponentInParent<UnityEngine.UI.Button>())return ModularPaletteRole.Button;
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
        static void ApplyGenerated(UIBakedSprite t,ModularUIColorPalette p,ModularPaletteRole role,bool preserveOutline=false)
        {
            var image=t.GetComponent<UnityEngine.UI.Image>();if(!image)return;
            Undo.RecordObjects(new Object[]{t,image},"Apply Generated Palette");
            if(preserveOutline)t.ImportPaletteStyleJson(p.StyleJson(role),p.StyleName(role));else t.ImportStyleJson(p.StyleJson(role),p.StyleName(role));Persist(t,image);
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
    }
}
