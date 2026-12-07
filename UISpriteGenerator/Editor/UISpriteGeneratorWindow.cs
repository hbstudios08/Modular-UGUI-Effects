using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace ModularUISprites
{
    public class UISpriteGeneratorWindow : EditorWindow
    {
        [SerializeField] SpriteRecipe recipe=new SpriteRecipe();
        [SerializeField] bool live=true;
        [SerializeField] int preset;
        Vector2 scroll;
        Texture2D preview,checker;
        bool dirty=true;
        string error;
        [MenuItem("Tools/UI Sprite Generator")]
        static void Open(){var w=GetWindow<UISpriteGeneratorWindow>("UI Sprite Generator");w.minSize=new Vector2(600,420);}
        void OnEnable(){dirty=true;}
        void OnDisable(){if(preview)DestroyImmediate(preview);if(checker)DestroyImmediate(checker);}
        void OnGUI()
        {
            if(recipe==null)recipe=new SpriteRecipe();
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                preset=EditorGUILayout.Popup(preset,SpritePresets.Names,GUILayout.Width(150));
                if(GUILayout.Button("Load preset",EditorStyles.toolbarButton)){recipe=SpritePresets.Create(preset);dirty=true;}
                if(GUILayout.Button("Load JSON",EditorStyles.toolbarButton))Load();
                if(GUILayout.Button("Save JSON",EditorStyles.toolbarButton))SaveRecipe();
                GUILayout.FlexibleSpace();live=GUILayout.Toggle(live,"Live preview",EditorStyles.toolbarButton);
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                using(new EditorGUILayout.VerticalScope(GUILayout.Width(Mathf.Clamp(position.width*.48f,280,430))))
                {
                    scroll=EditorGUILayout.BeginScrollView(scroll);
                    EditorGUI.BeginChangeCheck();DrawSettings();if(EditorGUI.EndChangeCheck())dirty=true;
                    EditorGUILayout.EndScrollView();
                    if(GUILayout.Button("Refresh Preview"))Refresh();
                    if(GUILayout.Button("Generate & Save Sprite",GUILayout.Height(32)))Export();
                    if(GUILayout.Button("Open Sprite Sheet Generator",GUILayout.Height(26)))SpriteSheetWindow.Open(recipe);
                }
                using(new EditorGUILayout.VerticalScope())
                {
                    GUILayout.Label("Preview",EditorStyles.boldLabel);
                    Rect rect=GUILayoutUtility.GetRect(100,100,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
                    if(dirty&&(live||preview==null)&&Event.current.type==EventType.Repaint)Refresh();
                    if(preview!=null){float scale=Mathf.Min(rect.width/preview.width,rect.height/preview.height);var fit=new Rect(rect.center.x-preview.width*scale/2,rect.center.y-preview.height*scale/2,preview.width*scale,preview.height*scale);DrawChecker(fit);GUI.DrawTexture(fit,preview,ScaleMode.StretchToFill,true);}
                    GUILayout.Label($"{Mathf.Clamp(recipe.width,8,2048)} × {Mathf.Clamp(recipe.height,8,2048)} px | RGBA PNG",EditorStyles.miniLabel);
                    if(!string.IsNullOrEmpty(error))EditorGUILayout.HelpBox(error,MessageType.Error);
                }
            }
        }
        void DrawSettings()
        {
            var r=recipe;
            GUILayout.Label("Canvas & Shape",EditorStyles.boldLabel);
            r.name=EditorGUILayout.TextField("Asset name",r.name);r.width=EditorGUILayout.IntSlider("Width",r.width,8,2048);r.height=EditorGUILayout.IntSlider("Height",r.height,8,2048);
            r.shape=Choose("Shape",r.shape,SpriteModules.Shapes.Select(x=>x.Name).ToArray());r.padding=Mathf.Max(0,EditorGUILayout.FloatField("Padding",r.padding));r.cornerRadius=Mathf.Max(0,EditorGUILayout.FloatField("Corner radius",r.cornerRadius));r.shapeParameter=EditorGUILayout.Slider("Star inner ratio",r.shapeParameter,.1f,.95f);r.feather=EditorGUILayout.Slider("Edge softness",r.feather,.1f,12);
            GUILayout.Label("Fill & Border",EditorStyles.boldLabel);
            string[] fills=SpriteModules.Fills.Select(x=>x.Name).ToArray();
            r.fillEnabled=EditorGUILayout.Toggle("Fill enabled",r.fillEnabled);r.fill=Choose("Fill",r.fill,fills);r.color=EditorGUILayout.ColorField("Solid color",r.color);r.top=EditorGUILayout.ColorField("Gradient top / center",r.top);r.bottom=EditorGUILayout.ColorField("Gradient bottom / edge",r.bottom);r.angle=EditorGUILayout.Slider("Gradient angle",r.angle,-180,180);
            r.borderWidth=Mathf.Max(0,EditorGUILayout.FloatField("Border width",r.borderWidth));r.borderFill=Choose("Border fill",r.borderFill,fills);r.borderColor=EditorGUILayout.ColorField("Border solid color",r.borderColor);
            if(r.fill=="Metallic"||r.borderFill=="Metallic"){
                GUILayout.Label("Metallic palette",EditorStyles.boldLabel);r.metalTop=EditorGUILayout.ColorField("Top",r.metalTop);r.metalDark=EditorGUILayout.ColorField("Dark band",r.metalDark);r.metalHighlight=EditorGUILayout.ColorField("Reflection",r.metalHighlight);r.metalBottom=EditorGUILayout.ColorField("Bottom",r.metalBottom);r.reflection=EditorGUILayout.Slider("Reflection position",r.reflection,.05f,.9f);r.reflectionWidth=EditorGUILayout.Slider("Reflection width",r.reflectionWidth,.01f,.3f);}
            GUILayout.Label("Effects",EditorStyles.boldLabel);r.glowEnabled=EditorGUILayout.Toggle("Outer glow",r.glowEnabled);if(r.glowEnabled){r.glowColor=EditorGUILayout.ColorField("Glow color",r.glowColor);r.glowRadius=Mathf.Max(.01f,EditorGUILayout.FloatField("Glow radius",r.glowRadius));}
            r.shadowEnabled=EditorGUILayout.Toggle("Shadow",r.shadowEnabled);if(r.shadowEnabled){r.shadowColor=EditorGUILayout.ColorField("Shadow color",r.shadowColor);r.shadowRadius=Mathf.Max(.01f,EditorGUILayout.FloatField("Shadow radius",r.shadowRadius));r.shadowOffset=EditorGUILayout.Vector2Field("Shadow offset",r.shadowOffset);}
            var modules = new System.Collections.Generic.List<object>{SpriteModules.Shape(r.shape),SpriteModules.Fill(r.fill),SpriteModules.Fill(r.borderFill)};
            foreach(var layer in SpriteModules.Layers)modules.Add(layer);
            foreach(var module in modules.Distinct())if(module is ISpriteModuleGUI custom)custom.DrawSettings(r);
            GUILayout.Label("Import settings",EditorStyles.boldLabel);r.pixelsPerUnit=Mathf.Max(1,EditorGUILayout.FloatField("Pixels per unit",r.pixelsPerUnit));r.nineSlice=EditorGUILayout.Toggle("Nine-slice",r.nineSlice);if(r.nineSlice)r.slice=EditorGUILayout.Vector4Field("Left Bottom Right Top",r.slice);
            if(r.glowEnabled&&r.padding<r.glowRadius)EditorGUILayout.HelpBox("Increase padding if glow is clipped.",MessageType.Info);
        }
        static string Choose(string label,string current,string[] values){int i=Array.IndexOf(values,current);return values[EditorGUILayout.Popup(label,Mathf.Max(0,i),values)];}
        void Refresh(){try{var t=SpriteRendererCore.Generate(recipe,384);if(preview)DestroyImmediate(preview);preview=t;dirty=false;error=null;}catch(Exception e){error=e.Message;dirty=false;}Repaint();}
        void DrawChecker(Rect rect){if(!checker){checker=new Texture2D(2,2,TextureFormat.RGBA32,false);checker.SetPixels(new[]{new Color(.28f,.28f,.28f),new Color(.4f,.4f,.4f),new Color(.4f,.4f,.4f),new Color(.28f,.28f,.28f)});checker.Apply();checker.filterMode=FilterMode.Point;checker.wrapMode=TextureWrapMode.Repeat;checker.hideFlags=HideFlags.HideAndDontSave;}GUI.DrawTextureWithTexCoords(rect,checker,new Rect(0,0,rect.width/20,rect.height/20));}
        void Load(){string p=EditorUtility.OpenFilePanel("Load sprite recipe",Application.dataPath,"json");if(string.IsNullOrEmpty(p))return;try{var next=new SpriteRecipe();JsonUtility.FromJsonOverwrite(File.ReadAllText(p),next);recipe=next;dirty=true;error=null;}catch(Exception e){error=e.Message;}}
        void SaveRecipe(){string p=EditorUtility.SaveFilePanel("Save sprite recipe",Application.dataPath,recipe.name,"json");if(string.IsNullOrEmpty(p))return;try{File.WriteAllText(p,JsonUtility.ToJson(recipe,true));AssetDatabase.Refresh();}catch(Exception e){error=e.Message;}}
        void Export(){string p=EditorUtility.SaveFilePanelInProject("Save sprite",recipe.name,"png","Choose output location");if(string.IsNullOrEmpty(p))return;try{SpriteExport.Save(recipe,p);error=null;}catch(Exception e){error=e.Message;Debug.LogException(e);}}
    }
}
