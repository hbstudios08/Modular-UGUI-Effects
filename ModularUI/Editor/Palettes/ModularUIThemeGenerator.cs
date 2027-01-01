using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ModularUIEffects
{
    internal sealed class ModularUIThemeGenerator : EditorWindow
    {
        static readonly string[] RoleNames={"Background","Surface","Primary","Accent"};
        static string DefaultKey=>"ModularUI.DefaultPalette."+Application.dataPath;
        internal static ModularUIColorPalette DefaultPalette()=>ModularUIColorPalette.Load(EditorPrefs.GetString(DefaultKey,""));
        internal static void SetDefault(string name)=>EditorPrefs.SetString(DefaultKey,name??"");
        [SerializeField] ModularUIColorPalette palette=new ModularUIColorPalette();
        [SerializeField] ModularPaletteHarmony harmony;
        [SerializeField] bool[] locked=new bool[4];
        [SerializeField] string family="CustomPalette";
        [SerializeField] List<string> history=new List<string>();
        [SerializeField] int cursor=-1;
        readonly System.Random random=new System.Random();
        Vector2 scroll;
        [SerializeField] string selectedSavedPalette;
        [MenuItem("GameObject/Modular UI/Palette Generator...",false,11)]
        static void OpenMenu()=>Open();
        [MenuItem("ModularUI/Palette Generator", false, 40)]
        internal static void Open(){var w=GetWindow<ModularUIThemeGenerator>("UI Palette Generator");w.minSize=new Vector2(420,530);w.Show();}
        void OnEnable(){if(locked==null||locked.Length!=4)locked=new bool[4];if(palette==null)palette=new ModularUIColorPalette();if(history==null)history=new List<string>();if(cursor<0||cursor>=history.Count)Record();}
        void Record(){if(cursor+1<history.Count)history.RemoveRange(cursor+1,history.Count-cursor-1);history.Add(JsonUtility.ToJson(palette));if(history.Count>80)history.RemoveAt(0);cursor=history.Count-1;}
        void Restore(int i){cursor=i;palette=JsonUtility.FromJson<ModularUIColorPalette>(history[i]);}
        void Generate(){palette.SetColors(ModularUIColorPalette.Generate(harmony,palette.Colors(),locked,random));Record();}
        static void Swatches(ModularUIColorPalette p)
        {
            using(new EditorGUILayout.HorizontalScope())foreach(var c in p.Colors())EditorGUI.DrawRect(GUILayoutUtility.GetRect(20,22,GUILayout.ExpandWidth(true)),c);
        }
        static void Preview(ModularUIColorPalette p,ModularPaletteStyle style)
        {
            var copy=p.Copy();copy.style=style;
            var r=GUILayoutUtility.GetRect(150,110,GUILayout.ExpandWidth(true));EditorGUI.DrawRect(r,p.background);
            var panel=new Rect(r.x+8,r.y+8,r.width-16,r.height-16);
            DrawRolePreview(panel,copy,ModularPaletteRole.Panel,"Panel",false);
            var btn=new Rect(panel.x+15,panel.y+23,panel.width-30,26);
            DrawRolePreview(btn,copy,ModularPaletteRole.Button,"Button",true);
            var input=new Rect(panel.x+15,panel.y+54,panel.width-30,25);
            DrawRolePreview(input,copy,ModularPaletteRole.Input,"Input field",true);
        }
        static void DrawRolePreview(Rect r,ModularUIColorPalette p,ModularPaletteRole role,string title,bool centered)
        {
            var s=p.Build(role);
            int height=Mathf.Max(1,Mathf.RoundToInt(r.height));
            if(s.borderEnabled)
            {
                for(int i=0;i<height;i++)
                {
                    var pos=new Vector2(.5f,1-i/(float)Mathf.Max(1,height-1));
                    var edge=s.borderGradient.Evaluate(s.border,pos);
                    edge.a=s.fillGradient.EvaluateFill(s.fill,pos).a;
                    // Draw only the border, so a translucent fill does not composite over it.
                    if(i==0||i==height-1)
                        EditorGUI.DrawRect(new Rect(r.x,r.y+i,r.width,1),edge);
                    else
                    {
                        EditorGUI.DrawRect(new Rect(r.x,r.y+i,1,1),edge);
                        EditorGUI.DrawRect(new Rect(r.x+r.width-1,r.y+i,1,1),edge);
                    }
                }
                r=new Rect(r.x+1,r.y+1,r.width-2,r.height-2);
            }
            height=Mathf.Max(1,Mathf.RoundToInt(r.height));
            for(int i=0;i<height;i++)EditorGUI.DrawRect(new Rect(r.x,r.y+i,r.width,1),s.fillGradient.EvaluateFill(s.fill,new Vector2(.5f,1-i/(float)Mathf.Max(1,height-1))));
            var label=new GUIStyle(EditorStyles.boldLabel){alignment=TextAnchor.MiddleCenter};label.normal.textColor=p.TextColor(role);
            GUI.Label(centered?r:new Rect(r.x,r.y,r.width,20),title,label);
        }
        void OnGUI()
        {
            using(var theme=ModularUIEffects.EditorDesignerTheme.Open(this))DrawThemedGUI();
        }
        void DrawThemedGUI()
        {
            scroll=EditorGUILayout.BeginScrollView(scroll);
            try
            {
                EditorGUILayout.LabelField("Four-color palette",EditorStyles.boldLabel);
                var assets=ModularUIColorPalette.Assets();
                var names=new[]{"Load saved palette..."}.Concat(assets.Select(a=>a.name)).ToArray();
                int savedIndex=Mathf.Max(0,Array.IndexOf(names,selectedSavedPalette));
                using(new EditorGUILayout.HorizontalScope())
                {
                    int choice=ModularUIEffects.DesignerDropdown.Popup(savedIndex,names);
                    if(choice!=savedIndex)
                    {
                        selectedSavedPalette=choice>0?names[choice]:null;
                        var loaded=ModularUIColorPalette.Load(selectedSavedPalette);
                        if(loaded!=null){palette=loaded;family=loaded.name;Record();}
                    }
                    using(new EditorGUI.DisabledScope(choice==0||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating))
                        if(GUILayout.Button("Delete Palette",GUILayout.Width(110)))DeleteSavedPalette(selectedSavedPalette);
                }
                harmony=(ModularPaletteHarmony)ModularUIEffects.DesignerDropdown.EnumPopup("Harmony",harmony);
                using(new EditorGUILayout.HorizontalScope())
                {
                    if(GUILayout.Button("Generate",GUILayout.Height(28)))Generate();
                    using(new EditorGUI.DisabledScope(cursor<=0))if(GUILayout.Button("Undo"))Restore(cursor-1);
                    using(new EditorGUI.DisabledScope(cursor>=history.Count-1))if(GUILayout.Button("Redo"))Restore(cursor+1);
                }
                var colors=palette.Colors();EditorGUI.BeginChangeCheck();
                for(int i=0;i<4;i++)using(new EditorGUILayout.HorizontalScope())
                {
                    locked[i]=GUILayout.Toggle(locked[i],"Lock",GUILayout.Width(48));
                    colors[i]=EditorGUILayout.ColorField(new GUIContent(RoleNames[i]),colors[i],true,false,false);
                    string hex=ColorUtility.ToHtmlStringRGB(colors[i]);string next=EditorGUILayout.DelayedTextField(hex,GUILayout.Width(74));if(next!=hex && ColorUtility.TryParseHtmlString("#"+next.TrimStart('#'),out var parsed))colors[i]=parsed;
                }
                if(EditorGUI.EndChangeCheck()){palette.SetColors(colors);Record();}
                Swatches(palette);
                EditorGUILayout.LabelField("Appearance",EditorStyles.boldLabel);
                foreach(ModularPaletteStyle style in Enum.GetValues(typeof(ModularPaletteStyle)))
                {
                    using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        if(GUILayout.Toggle(palette.style==style,style.ToString(),EditorStyles.miniButton)&&palette.style!=style){palette.style=style;Record();}Preview(palette,style);
                    }
                }
                foreach(ModularPaletteRole role in Enum.GetValues(typeof(ModularPaletteRole)))
                {
                    var s=palette.Build(role);var fg=palette.TextColor(role);float ratio=Mathf.Min(ModularUIColorPalette.Contrast(fg,s.fill),ModularUIColorPalette.Contrast(fg,s.fillGradient.mode==BakedGradientMode.Solid?s.fill:s.fillGradient.bottom));
                    EditorGUILayout.LabelField(role+" text contrast",ratio.ToString("0.0")+":1");if(ratio<4.5f)EditorGUILayout.HelpBox("Adjust colors for normal-sized text readability.",MessageType.Warning);
                }
                family=EditorGUILayout.TextField("Palette name",family);
                using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating))
                {
                    if(GUILayout.Button("Save Palette"))Save(false);
                    if(GUILayout.Button("Save and Set Default"))Save(true);
                    var saved=ModularUIColorPalette.Load(palette.name);
                    using(new EditorGUI.DisabledScope(saved==null || JsonUtility.ToJson(saved)!=JsonUtility.ToJson(palette)))
                        if(GUILayout.Button("Set Loaded Palette as Default"))SetDefault(palette.name);
                    if(GUILayout.Button("Clear Default Palette"))SetDefault(null);
                    if(GUILayout.Button("Apply to Selected Images"))ApplySelected();
                    bool existing=ModularUICreateMenu.HasSceneUI();
                    if(existing)EditorGUILayout.HelpBox("Existing UI detected. Apply to selected images or edit an explicit theme instead.",MessageType.Info);
                    using(new EditorGUI.DisabledScope(existing))if(GUILayout.Button("Create Starter UI",GUILayout.Height(30)))ModularUICreateMenu.CreateStarter(BakedPalette.Amethyst,"Amethyst",palette.Copy());
                }
            }
            finally{EditorGUILayout.EndScrollView();}
        }
        void Save(bool makeDefault)
        {
            var name=family.Trim();if(name.Length==0||!name.All(c=>char.IsLetterOrDigit(c)||c=='_')){EditorUtility.DisplayDialog("Palette","Use letters, digits and underscores.","OK");return;}
            var sample=ModularPresetLibrary.LoadTintStyle("AmethystPanel");var path=sample?AssetDatabase.GetAssetPath(sample):null;
            if(string.IsNullOrEmpty(path)||!path.StartsWith("Assets/",StringComparison.Ordinal)){EditorUtility.DisplayDialog("Palette","Install the toolkit under Assets before saving.","OK");return;}
            var dir=Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(path)),"Palettes");Directory.CreateDirectory(dir);var file=Path.Combine(dir,name+".json");
            if(File.Exists(file)||ModularUIColorPalette.Assets().Any(a=>string.Equals(a.name,name,StringComparison.OrdinalIgnoreCase))){EditorUtility.DisplayDialog("Palette","Choose a unique name. Existing palettes are not overwritten.","OK");return;}
            palette.name=name;selectedSavedPalette=name;File.WriteAllText(file,JsonUtility.ToJson(palette,true));AssetDatabase.Refresh();if(makeDefault)SetDefault(name);Record();
        }
        void DeleteSavedPalette(string name)
        {
            var asset=ModularUIColorPalette.Assets().FirstOrDefault(a=>a.name==name);
            if(!asset)return;
            var path=AssetDatabase.GetAssetPath(asset);
            if(!path.StartsWith("Assets/",StringComparison.Ordinal)||!path.EndsWith(".json",StringComparison.OrdinalIgnoreCase)||path.IndexOf("/Resources/ModularUI/Palettes/",StringComparison.Ordinal)<0)return;
            if(!EditorUtility.DisplayDialog("Delete saved palette", "Remove "+name+"? Existing UI keeps its applied appearance, but the saved palette will no longer be available. The asset is moved to the trash.","Delete","Cancel"))return;
            if(!AssetDatabase.MoveAssetToTrash(path)){EditorUtility.DisplayDialog("Palette","Unable to remove palette asset.","OK");return;}
            if(EditorPrefs.GetString(DefaultKey,"")==name)SetDefault(null);
            selectedSavedPalette=null;
            if(palette.name==name){palette.name="CustomPalette";family=palette.name;Record();}
            AssetDatabase.Refresh();Repaint();GUIUtility.ExitGUI();
        }
        void ApplySelected()
        {
            foreach(var owner in Selection.gameObjects.Select(g=>g.GetComponent<ModularUIImage>()).Where(o=>o))Apply(owner,palette,GuessRole(owner));
        }
        internal static ModularPaletteRole GuessRole(ModularUIImage owner)
        {
            if(owner.GetComponent<TMPro.TMP_InputField>()||owner.GetComponent<TMPro.TMP_Dropdown>())return ModularPaletteRole.Input;
            if(owner.GetComponent<Button>())return ModularPaletteRole.Button;
            string preset=owner.Baked?owner.Baked.AppliedStyleName:"";
            foreach(ModularPaletteRole role in Enum.GetValues(typeof(ModularPaletteRole)))if((preset??"").EndsWith(role.ToString(),StringComparison.OrdinalIgnoreCase))return role;
            return ModularPaletteRole.Panel;
        }
        internal static void Apply(ModularUIImage owner,ModularUIColorPalette p,ModularPaletteRole role)
        {
            if(!owner.Initialized||owner.IsText||!owner.Baked||owner.ActiveMode==ModularImageMode.LiveEffects)return;
            var image=owner.GetComponent<Image>();var tint=owner.Baked;
            Undo.RecordObjects(new Object[]{owner,image,tint},"Apply Color Palette");tint.ImportPaletteStyleJson(p.StyleJson(role),p.StyleName(role));owner.Refresh();
            foreach(var obj in new Object[]{owner,image,tint}){EditorUtility.SetDirty(obj);PrefabUtility.RecordPrefabInstancePropertyModifications(obj);}
            if(owner.gameObject.scene.IsValid())EditorSceneManager.MarkSceneDirty(owner.gameObject.scene);
        }
    }
}
