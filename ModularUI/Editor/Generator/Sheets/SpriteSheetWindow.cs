using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUISprites
{
    public sealed class SpriteSheetWindow : EditorWindow
    {
        [SerializeField] SpriteSheetProject project = new SpriteSheetProject();
        [SerializeField] int preset=4;
        [SerializeField] bool playing=true;
        int index;
        double started;
        bool baseDirty=true,frameDirty=true;
        SpriteSheetRenderer renderer;
        Texture2D baseTex,preview;
        Vector2 scroll;
        string status;

        public static void Open()
        {
            var w=GetWindow<SpriteSheetWindow>("UI Sprite Sheets");w.minSize=new Vector2(620,450);
        }
        public static void Open(SpriteRecipe source)
        {
            Open();var w=GetWindow<SpriteSheetWindow>();w.project.recipe=JsonUtility.FromJson<SpriteRecipe>(JsonUtility.ToJson(source));w.baseDirty=true;w.frameDirty=true;w.Repaint();
        }
        void OnEnable(){if(project==null)project=new SpriteSheetProject();if(project.recipe==null)project.recipe=new SpriteRecipe();if(project.sheet==null)project.sheet=new SpriteSheetSettings();started=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}
        void OnDisable(){EditorApplication.update-=Tick;if(baseTex)DestroyImmediate(baseTex);if(preview)DestroyImmediate(preview);}
        void Tick()
        {
            if(!playing||project==null||project.sheet==null)return;
            int n=Mathf.Clamp(project.sheet.frames,1,128);int f=(int)((EditorApplication.timeSinceStartup-started)*Mathf.Clamp(project.sheet.fps,1,60));
            int next=project.sheet.loop?f%n:Mathf.Min(n-1,f);
            if(next!=index){index=next;frameDirty=true;Repaint();}
        }
        void OnGUI()
        {
            using(var theme=ModularUIEffects.EditorDesignerTheme.Open(this))DrawThemedGUI();
        }
        void DrawThemedGUI()
        {
            var r=project.recipe;var s=project.sheet;
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if(GUILayout.Button("Load project",EditorStyles.toolbarButton))Load(true);
                if(GUILayout.Button("Load sprite recipe",EditorStyles.toolbarButton))Load(false);
                if(GUILayout.Button("Save project",EditorStyles.toolbarButton))SaveProject();
                GUILayout.FlexibleSpace();
                if(GUILayout.Button("Open Sprite Generator",EditorStyles.toolbarButton))UISpriteGeneratorWindow.Open();
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                using(new EditorGUILayout.VerticalScope(GUILayout.Width(Mathf.Clamp(position.width*.49f,290,440))))
                {
                    scroll=EditorGUILayout.BeginScrollView(scroll);
                    EditorGUILayout.LabelField("Source Sprite",EditorStyles.boldLabel);
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        preset=ModularUIEffects.DesignerDropdown.Popup(preset,SpritePresets.Names);
                        if(GUILayout.Button("Load",GUILayout.Width(55))){project.recipe=SpritePresets.Create(preset);r=project.recipe;baseDirty=true;}
                    }
                    EditorGUI.BeginChangeCheck();
                    r.name=EditorGUILayout.TextField("Name",r.name);
                    r.width=EditorGUILayout.IntSlider("Frame width",r.width,8,2048);r.height=EditorGUILayout.IntSlider("Frame height",r.height,8,2048);
                    r.padding=Mathf.Max(0,EditorGUILayout.FloatField("Source padding",r.padding));
                    EditorGUILayout.LabelField("Source shape",r.shape+" / "+r.fill);
                    if(EditorGUI.EndChangeCheck())baseDirty=true;
                    EditorGUILayout.HelpBox("For full shape/color editing, open the Sprite Generator and choose Sprite Sheet from its window, or load a saved sprite recipe here.",MessageType.Info);
                    EditorGUILayout.Space();EditorGUILayout.LabelField("Sheet & Animation",EditorStyles.boldLabel);
                    EditorGUI.BeginChangeCheck();
                    string[] names=SpriteSheetModules.Animations.Select(a=>a.Name).ToArray();
                    int selected=Array.IndexOf(names,s.animation);s.animation=names[ModularUIEffects.DesignerDropdown.Popup("Animation",Mathf.Max(0,selected),names)];
                    s.frames=EditorGUILayout.IntSlider("Frame count",s.frames,1,128);s.columns=EditorGUILayout.IntSlider("Columns",Mathf.Clamp(s.columns,1,s.frames),1,s.frames);
                    s.fps=EditorGUILayout.Slider("FPS",s.fps,1,60);s.loop=EditorGUILayout.Toggle("Loop",s.loop);
                    s.gap=EditorGUILayout.IntSlider("Cell gap",s.gap,0,64);s.margin=EditorGUILayout.IntSlider("Outer margin",s.margin,0,64);
                    if(SpriteSheetModules.Get(s.animation) is ISpriteSheetAnimationGUI custom)custom.DrawSettings(s);
                    s.autoSlice=EditorGUILayout.Toggle("Auto-slice on import",s.autoSlice);
                    if(s.autoSlice){s.createAnimationClip=EditorGUILayout.Toggle("Create AnimationClip",s.createAnimationClip);if(s.createAnimationClip)s.clipForUI=EditorGUILayout.Toggle("Clip targets UI Image",s.clipForUI);}
                    if(EditorGUI.EndChangeCheck()){frameDirty=true;started=EditorApplication.timeSinceStartup;}
                    EditorGUILayout.EndScrollView();
                    var l=SpriteSheetLayout.Create(r,s);
                    EditorGUILayout.LabelField($"{l.Columns} × {l.Rows} cells | {l.Width} × {l.Height} pixels");
                    if(!l.Fits)EditorGUILayout.HelpBox("Sheet too large (4096 or device limit). Reduce frame size/count or adjust columns.",MessageType.Error);
                    using(new EditorGUI.DisabledScope(!l.Fits))if(GUILayout.Button("Generate & Save Sprite Sheet",GUILayout.Height(34)))Export();
                }
                using(new EditorGUILayout.VerticalScope())
                {
                    EditorGUILayout.LabelField("Animation preview",EditorStyles.boldLabel);
                    var rect=GUILayoutUtility.GetRect(100,100,GUILayout.ExpandHeight(true),GUILayout.ExpandWidth(true));
                    if(Event.current.type==EventType.Repaint&&(baseDirty||frameDirty||preview==null))RefreshPreview();
                    EditorGUI.DrawRect(rect,new Color(.17f,.17f,.17f));
                    if(preview!=null)GUI.DrawTexture(rect,preview,ScaleMode.ScaleToFit,true);
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        if(GUILayout.Button(playing?"Pause":"Play",GUILayout.Width(65))){playing=!playing;started=EditorApplication.timeSinceStartup-index/(double)Mathf.Max(1,s.fps);}
                        int next=EditorGUILayout.IntSlider(Mathf.Clamp(index,0,Mathf.Max(0,s.frames-1)),0,Mathf.Max(0,s.frames-1));
                        if(next!=index){index=next;playing=false;frameDirty=true;}
                    }
                    EditorGUILayout.LabelField($"Frame {index+1} / {s.frames}");
                    if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.Info);
                }
            }
        }
        void RefreshPreview()
        {
            try
            {
                if(baseDirty||baseTex==null||renderer==null)
                {
                    if(baseTex)DestroyImmediate(baseTex);
                    baseTex=SpriteRendererCore.Generate(project.recipe,256);renderer=new SpriteSheetRenderer(baseTex);baseDirty=false;
                    if(preview)DestroyImmediate(preview);
                    preview=new Texture2D(baseTex.width,baseTex.height,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear};
                }
                if(preview==null)return;
                preview.SetPixels32(renderer.Frame(project.sheet,index));preview.Apply(false,false);frameDirty=false;
            }
            catch(Exception e){status=e.Message;frameDirty=false;baseDirty=false;}
        }
        void Export()
        {
            string p=EditorUtility.SaveFilePanelInProject("Save Sprite Sheet",project.recipe.name+"_Sheet","png","Choose output location");if(string.IsNullOrEmpty(p))return;
            try
            {
                bool sliced=SpriteSheetExporter.Save(project.recipe,project.sheet,p);
                var l=SpriteSheetLayout.Create(project.recipe,project.sheet);
                status=sliced?"Exported and sliced into "+l.Frames+" frames.":$"PNG exported. For manual slicing use Grid by Cell Size: {l.FrameWidth} × {l.FrameHeight}; offset {l.Margin}, padding {l.Gap}. Delete unused cells in last row.";
            }
            catch(OperationCanceledException){status="Canceled before PNG export.";}
            catch(Exception e){status=e.Message;Debug.LogException(e);}
        }
        void SaveProject()
        {
            string p=EditorUtility.SaveFilePanel("Save sprite sheet project",Application.dataPath,project.recipe.name+"_Sheet","json");if(string.IsNullOrEmpty(p))return;
            try{File.WriteAllText(p,JsonUtility.ToJson(project,true));AssetDatabase.Refresh();}catch(Exception e){status=e.Message;}
        }
        void Load(bool full)
        {
            string p=EditorUtility.OpenFilePanel("Load JSON",Application.dataPath,"json");if(string.IsNullOrEmpty(p))return;
            try
            {
                string json=File.ReadAllText(p);
                if(full){var next=new SpriteSheetProject();JsonUtility.FromJsonOverwrite(json,next);if(next.recipe==null||next.sheet==null)throw new ArgumentException("Invalid sheet project.");project=next;}
                else{project.recipe=SharedSpritePresets.LoadJson(json,System.IO.Path.GetFileNameWithoutExtension(p),project.recipe);}
                baseDirty=true;frameDirty=true;started=EditorApplication.timeSinceStartup;status=null;
            }
            catch(Exception e){status=e.Message;}
        }
    }
}
