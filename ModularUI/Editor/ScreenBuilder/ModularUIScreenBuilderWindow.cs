using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class ModularUIScreenBuilderWindow : EditorWindow
    {
        enum BuildMode { Screens, Sections, MyTemplates, CustomScreen, EditExisting, AppProject }
        [SerializeField] BuildMode mode;
        [SerializeField] ScreenTemplate screen;
        [SerializeField] ScreenSection section;
        [SerializeField] BakedPalette palette=BakedPalette.Amethyst;
        [SerializeField] ModularUIColorPalette defaultCustomPalette;
        [SerializeField] bool portrait, header=true, back=true, navigation, projectPalette, animate;
        [SerializeField] bool useIcons=true;
        [SerializeField] ScreenShape shape;
        [SerializeField] ScreenFinish finish;
        [SerializeField] ScreenLayout customDraft,templateDraft;
        [SerializeField] string templateKey;
        [SerializeField] bool customPortrait;
        [SerializeField] ScreenEditSession editSession;
        [SerializeField] GameObject editTarget;
        ScreenDesignerCanvas designer;
        ScreenDesignerInspector inspector;
        [SerializeField] MaterialSymbolStyle iconStyle=MaterialSymbolStyle.Rounded;
        [SerializeField] bool filledIcons;
        [SerializeField] UIAnimationPreset animation=UIAnimationPreset.Fade;
        [SerializeField] GameObject parent;
        [SerializeField] GameObject savedTemplate;
        GameObject[] templates;
        Vector2 scroll,propertyScroll;
        [SerializeField] float toolsWidth=350;
        [SerializeField] int compactPane;
        [SerializeField] int toolsSection;
        static readonly string[] PaneTabs={"Tools & Screen","Element Properties"};
        [SerializeField] float sidebarWidth=420;
        [SerializeField] bool showAppearance=true;
        [SerializeField] bool showElement=true;
        [SerializeField] bool exportRuntimeDefinition;
        string status;
        static readonly UIAnimationPreset[] Animations={UIAnimationPreset.Fade,UIAnimationPreset.Pop,UIAnimationPreset.Slide};
        [MenuItem("ModularUI/Screen Builder",false,20)]
        public static void Open()
        {
            var w=GetWindow<ModularUIScreenBuilderWindow>("Screen Builder");
            w.minSize=new Vector2(720,420);w.Show();
        }
        [MenuItem("GameObject/Modular UI/Edit in Screen Builder",false,80)]
        static void OpenExistingMenu()
        {
            var w=GetWindow<ModularUIScreenBuilderWindow>("Screen Builder");
            w.mode=BuildMode.EditExisting;w.LoadExisting(Selection.activeGameObject);w.Show();
        }
        void LoadExisting(GameObject target,bool confirm=true)
        {
            if(!ScreenEditSession.CanLoad(target)){status="Select an active screen root below a Canvas (not the Canvas itself).";return;}
            if(confirm&&editSession!=null&&!EditorUtility.DisplayDialog("Load Existing Screen","Discard any unapplied designer draft edits and load this screen?","Load","Cancel"))return;
            try{editSession=ScreenEditSession.Capture(target);editTarget=target;designer.Reset();scroll=propertyScroll=Vector2.zero;status="Loaded "+editSession.Bindings.Count+" controls.";Repaint();}
            catch(Exception ex){status=ex.Message;Debug.LogException(ex);}
        }
        void OnEnable(){minSize=new Vector2(720,420);designer=new ScreenDesignerCanvas(RecordDraftUndo);inspector=new ScreenDesignerInspector();EditorApplication.projectChanged+=Refresh;Selection.selectionChanged+=Repaint;Undo.undoRedoPerformed+=OnDraftUndoRedo;}
        void OnDisable(){EditorApplication.projectChanged-=Refresh;Selection.selectionChanged-=Repaint;Undo.undoRedoPerformed-=OnDraftUndoRedo;designer?.Dispose();inspector?.Dispose();}
        void RecordDraftUndo(string label){Undo.RegisterCompleteObjectUndo(this,label);}
        void OnDraftUndoRedo(){designer?.Reset();Repaint();}
        void OnBecameInvisible(){designer?.AnimationPreview.Stop();}
        void Refresh(){templates=null;Repaint();}
        void OnGUI()
        {
            using(var theme=ModularUIEffects.EditorDesignerTheme.Open(this))DrawThemedGUI();
        }
        void DrawThemedGUI()
        {
            // Keep the center canvas in window coordinates; each side pane scrolls independently.
            const float splitWidth=5,minCanvas=240,minTools=315,minProperties=330;
            float width=Mathf.Max(1,position.width),height=Mathf.Max(1,position.height);
            bool wide=width>=960;
            float maxRight=Mathf.Max(1,width-minCanvas-splitWidth-(wide?minTools+splitWidth:0));
            float rightWidth=Mathf.Clamp(sidebarWidth,Mathf.Min(minProperties,maxRight),maxRight);
            float leftWidth=wide?Mathf.Clamp(toolsWidth,minTools,width-rightWidth-minCanvas-2*splitWidth):0;
            float canvasWidth=Mathf.Max(1,width-rightWidth-leftWidth-(wide?2:1)*splitWidth);
            if(wide)
            {
                var toolsPane=new Rect(0,0,leftWidth,height);
                var firstSplit=new Rect(toolsPane.xMax,0,splitWidth,height);
                var workspace=new Rect(firstSplit.xMax,0,canvasWidth,height);
                var secondSplit=new Rect(workspace.xMax,0,splitWidth,height);
                DrawSplitter(firstSplit,minTools,width-rightWidth-minCanvas-2*splitWidth,width,true);
                DrawSplitter(secondSplit,minProperties,width-leftWidth-minCanvas-2*splitWidth,width,false);
                var layout=CurrentDraft();
                designer.Bind(layout);designer.AnimationPreview.Validate(layout,designer.Selected);
                DrawWorkspace(workspace,layout);
                DrawToolsPane(toolsPane);
                DrawPropertiesPane(new Rect(secondSplit.xMax,0,rightWidth,height),CurrentDraft());
            }
            else
            {
                var firstSplit=new Rect(canvasWidth,0,splitWidth,height);
                DrawSplitter(firstSplit,Mathf.Min(minProperties,maxRight),maxRight,width,false);
                var layout=CurrentDraft();
                designer.Bind(layout);designer.AnimationPreview.Validate(layout,designer.Selected);
                DrawWorkspace(new Rect(0,0,canvasWidth,height),layout);
                var pane=new Rect(firstSplit.xMax,0,rightWidth,height);
                var tabs=new Rect(pane.x+6,pane.y+5,pane.width-12,24);
                int shown=Mathf.Clamp(compactPane,0,1);
                compactPane=GUI.Toolbar(tabs,shown,PaneTabs);
                if(compactPane!=shown)Repaint();
                var body=new Rect(pane.x,pane.y+33,pane.width,pane.height-33);
                if(shown==0)DrawToolsPane(body);
                else
                {
                    float footerHeight=mode==BuildMode.MyTemplates?0:68;
                    DrawPropertiesPane(new Rect(body.x,body.y,body.width,Mathf.Max(1,body.height-footerHeight)),CurrentDraft());
                    if(footerHeight>0)DrawBuildFooter(body,footerHeight);
                }
            }
        }
        void DrawSplitter(Rect rect,float min,float max,float windowWidth,bool tools)
        {
            int id=GUIUtility.GetControlID(FocusType.Passive,rect);
            var e=Event.current;
            EditorGUIUtility.AddCursorRect(rect,MouseCursor.ResizeHorizontal);
            if(e.type==EventType.Repaint)EditorGUI.DrawRect(rect,new Color(.16f,.16f,.16f));
            if(e.type==EventType.MouseDown&&e.button==0&&rect.Contains(e.mousePosition))
            {GUIUtility.hotControl=id;e.Use();}
            else if(e.type==EventType.MouseDrag&&GUIUtility.hotControl==id)
            {
                float desired=Mathf.Clamp((tools?e.mousePosition.x:windowWidth-e.mousePosition.x)-rect.width*.5f,min,max);
                if(tools)toolsWidth=desired;else sidebarWidth=desired;
                e.Use();Repaint();
            }
            else if(e.type==EventType.MouseUp&&GUIUtility.hotControl==id)
            {GUIUtility.hotControl=0;e.Use();Repaint();}
        }
        ScreenLayout CurrentDraft()
        {
            if(mode==BuildMode.MyTemplates)return null;
            if(mode==BuildMode.EditExisting)
            {
                var draft=editSession!=null&&editSession.Root?editSession.Draft:null;
                ScreenAppearance.AssignNewPalettes(draft,palette,projectPalette,defaultCustomPalette);
                return draft;
            }
            if(mode==BuildMode.AppProject)
            {
                var active=CurrentAppScreen();var draft=active.Layout;
                if(active.Role==AppScreenRole.NavigationBar)
                {
                    var size=appDraft.Find(appDraft.StartupScreenId)?.Layout.Size??new Vector2(1920,1080);
                    draft.Size=new Vector2(size.x,Mathf.Max(1,size.y*(appDraft.Settings?.BarHeight??.12f)));
                }
                ScreenAppearance.AssignNewPalettes(draft,palette,projectPalette,defaultCustomPalette);return draft;
            }
            if(mode==BuildMode.CustomScreen)
            {
                if(customDraft==null || customDraft.Elements==null)customDraft=NewDraft();
                customDraft.Size=customPortrait?new Vector2(1080,1920):new Vector2(1920,1080);
                ScreenAppearance.AssignNewPalettes(customDraft,palette,projectPalette,defaultCustomPalette);
                return customDraft;
            }
            string key=mode==BuildMode.Screens?screen+"|"+portrait+"|"+header+"|"+back+"|"+navigation:"Section|"+section;
            if(templateDraft==null || templateDraft.Elements==null || templateKey!=key)
            {
                templateDraft=mode==BuildMode.Screens?ScreenTemplates.Create(screen,portrait,header,back,navigation):ScreenTemplates.Create(section);
                templateKey=key;designer.Reset();
            }
            ScreenAppearance.AssignNewPalettes(templateDraft,palette,projectPalette,defaultCustomPalette);
            return templateDraft;
        }
        void DrawWorkspace(Rect pane,ScreenLayout layout)
        {
            const float padding=10, titleHeight=36, footerHeight=26;
            if(Event.current.type==EventType.Repaint)EditorGUI.DrawRect(pane,DesignerTheme.Panel);
            var headerRect=new Rect(pane.x+padding,pane.y+4,Mathf.Max(1,pane.width-padding*2),titleHeight-6);
            var canvasRect=new Rect(pane.x+padding,pane.y+titleHeight,Mathf.Max(1,pane.width-padding*2),Mathf.Max(1,pane.height-titleHeight-footerHeight));
            if(layout==null)
            {
                GUI.Label(headerRect,mode==BuildMode.EditExisting?"Edit Existing Screen":"My Templates",EditorStyles.boldLabel);
                if(Event.current.type==EventType.Repaint)EditorGUI.DrawRect(canvasRect,DesignerTheme.Shell);
                var centered=new GUIStyle(EditorStyles.wordWrappedLabel){alignment=TextAnchor.MiddleCenter};
                GUI.Label(canvasRect,mode==BuildMode.EditExisting?"Select a screen root in the Hierarchy, then click Load Selected Screen.":"Choose, instantiate or save a reusable prefab using the right sidebar.",centered);
                return;
            }
            // Editable draft name stays pinned above the canvas in every design mode.
            var designSize=designer.PreviewSize(layout);
            string dimensions=Mathf.RoundToInt(designSize.x)+" × "+Mathf.RoundToInt(designSize.y);
            float badgeWidth=headerRect.width>=360?108:0;
            float labelWidth=layout.IsScreen?88:90;
            GUI.Label(new Rect(headerRect.x,headerRect.y+3,labelWidth,22),layout.IsScreen?"Screen Name":"Section Name",EditorStyles.boldLabel);
            var nameRect=new Rect(headerRect.x+labelWidth,headerRect.y+3,Mathf.Max(1,headerRect.width-labelWidth-badgeWidth-6),22);
            string name=EditorGUI.TextField(nameRect,layout.Name??"");
            if(name!=(layout.Name??"")){RecordDraftUndo("Rename Screen");layout.Name=name;}
            if(badgeWidth>0)GUI.Label(new Rect(headerRect.xMax-badgeWidth,headerRect.y+3,badgeWidth,22),dimensions,EditorStyles.miniLabel);
            ScreenLayout sharedBar=null;
            if(mode==BuildMode.AppProject&&appDraft!=null)
            {
                var active=appDraft.Find(activeAppScreenId);
                if(active!=null&&active.Role==AppScreenRole.Screen&&!active.HideNavigationBar)
                    sharedBar=appDraft.Screens.Find(s=>s.Role==AppScreenRole.NavigationBar)?.Layout;
            }
            designer.Draw(canvasRect,layout,palette,shape,finish,useIcons,iconStyle,filledIcons,Repaint,sharedBar,mode==BuildMode.AppProject?appDraft?.Settings:null,mode==BuildMode.AppProject?appDraft?.BackgroundSprite:null);
            var footer=new Rect(pane.x+padding,pane.yMax-footerHeight+3,Mathf.Max(1,pane.width-padding*2),footerHeight-4);
            // Keep Stop accessible even when the animation settings are scrolled away.
            if(designer.AnimationPreview.Playing)
            {
                GUI.Label(new Rect(footer.x,footer.y,Mathf.Max(0,footer.width-110),footer.height),"Animation preview · Esc to stop",EditorStyles.miniLabel);
                if(GUI.Button(new Rect(footer.xMax-106,footer.y,106,footer.height),"Stop Preview"))designer.AnimationPreview.Stop();
            }
            else GUI.Label(footer,"Drag container title or border · bottom-right to resize · Ctrl / Shift to multi-select",EditorStyles.miniLabel);
        }
        void DrawToolsPane(Rect pane)
        {
            const float padding=7;
            bool library=mode==BuildMode.MyTemplates;
            float footerHeight=library?0:68;
            DesignerTheme.Paint(pane,DesignerTheme.Panel);
            bool useRail=pane.height-footerHeight>=DesignerTheme.Sections.Length*24+12&&pane.width>=260;
            int drawnSection=Mathf.Clamp(toolsSection,0,DesignerTheme.Sections.Length-1);
            float rail=useRail?DesignerTheme.RailWidth:0;
            if(useRail)
            {
                toolsSection=DesignerTheme.Rail(new Rect(pane.x,pane.y+padding,rail,pane.height-footerHeight-padding),drawnSection);
                if(toolsSection!=drawnSection){scroll=Vector2.zero;Repaint();}
            }
            var body=new Rect(pane.x+padding+rail,pane.y+padding,Mathf.Max(1,pane.width-padding*2-rail),Mathf.Max(1,pane.height-footerHeight-padding*2));
            var previousLabelWidth=EditorGUIUtility.labelWidth;
            // Keep editable fields usable even when the sidebar is narrowed.
            EditorGUIUtility.labelWidth=Mathf.Clamp(body.width*.42f,70,145);
            GUILayout.BeginArea(body);
            try
            {
                scroll=EditorGUILayout.BeginScrollView(scroll);
                try
                {
                    if(!useRail){toolsSection=ModularUIEffects.DesignerDropdown.Popup("Section",drawnSection,DesignerTheme.Sections);if(toolsSection!=drawnSection){scroll=Vector2.zero;Repaint();}}
                    EditorGUILayout.LabelField(DesignerTheme.Sections[drawnSection],EditorStyles.largeLabel);
                    EditorGUILayout.BeginHorizontal();
                    if(GUILayout.Button("Undo"))EditorApplication.delayCall+=()=>{Undo.PerformUndo();if(this)Repaint();};
                    if(GUILayout.Button("Redo"))EditorApplication.delayCall+=()=>{Undo.PerformRedo();if(this)Repaint();};
                    EditorGUILayout.EndHorizontal();
                    if(drawnSection==0)
                    {
                    var previousMode=mode;
                    mode=(BuildMode)ModularUIEffects.DesignerDropdown.EnumPopup("Build",mode);
                    if(mode!=previousMode){designer.Reset();scroll=propertyScroll=Vector2.zero;Repaint();}
                    if(mode==BuildMode.EditExisting)
                    {
                        editTarget=(GameObject)EditorGUILayout.ObjectField("Screen Root",editTarget,typeof(GameObject),true);
                        using(new EditorGUI.DisabledScope(!ScreenEditSession.CanLoad(Selection.activeGameObject)))
                            if(GUILayout.Button("Load Selected Screen"))LoadExisting(Selection.activeGameObject);
                        using(new EditorGUI.DisabledScope(!ScreenEditSession.CanLoad(editTarget)))
                            if(GUILayout.Button("Load / Reload Screen"))LoadExisting(editTarget);
                        if(editSession!=null&&editSession.Root)
                        {
                            EditorGUILayout.LabelField("Editing: "+editSession.Root.name,EditorStyles.boldLabel);
                            EditorGUILayout.HelpBox("Existing components stay in place. "+editSession.Skipped+" unsupported or inactive branches skipped. Nested control contents remain untouched. Disable on Apply hides an existing control; Duplicate Layout creates a new control without copying events.",MessageType.Info);
                        }
                    }
                    else
                    {
                        parent=(GameObject)EditorGUILayout.ObjectField("Parent (optional)",parent,typeof(GameObject),true);
                        using(new EditorGUI.DisabledScope(!Selection.activeGameObject || !Selection.activeGameObject.GetComponent<RectTransform>() || EditorUtility.IsPersistent(Selection.activeGameObject)))
                            if(GUILayout.Button("Use Selected UI Parent"))parent=Selection.activeGameObject;
                    }
                    }
                    if(mode==BuildMode.MyTemplates)
                    {
                        if(drawnSection==0)DrawLibrary();
                        else if(drawnSection==4)DesignerTheme.ThemeSelector();
                        else if(drawnSection==5)DrawAppearance();
                        else EditorGUILayout.LabelField("Choose a screen mode to use these tools.",EditorStyles.wordWrappedLabel);
                    }
                    else
                    {
                        var layout=CurrentDraft();designer.Bind(layout);
                        if(drawnSection==0&&mode!=BuildMode.EditExisting)
                        {
                            RecordSettingsInput("Edit Screen Settings");
                            if(mode==BuildMode.AppProject)DrawAppTools();else DrawDraftSettings();
                        }
                        else if(drawnSection==1&&layout!=null)
                        {
                            designer.DrawToolbar(layout,Repaint,2);
                            EditorGUILayout.Space(8);EditorGUILayout.LabelField("Selection",EditorStyles.boldLabel);
                            designer.DrawSelectionTools(layout,Repaint);
                            ScreenDesignerInspector.DrawGroupTools(layout,designer,mode==BuildMode.EditExisting,Repaint);
                        }
                        else if(drawnSection==2&&layout!=null&&mode!=BuildMode.EditExisting)designer.DrawContainerTools(layout,Repaint);
                        else if(drawnSection==3)
                        {
                            if(mode==BuildMode.AppProject){RecordSettingsInput("Edit Shared App Settings");DrawAppShared(CurrentAppScreen());}
                            else EditorGUILayout.LabelField("Shared components are available in App Project mode.",EditorStyles.wordWrappedLabel);
                        }
                        else if(drawnSection==4)
                        {
                            DesignerTheme.ThemeSelector();
                            if(layout!=null&&mode!=BuildMode.EditExisting)ScreenBackgroundEditor.Draw(layout,RecordDraftUndo,Repaint);
                            if(mode!=BuildMode.EditExisting&&mode!=BuildMode.AppProject)
                                exportRuntimeDefinition=EditorGUILayout.Toggle("Export Runtime Definition",exportRuntimeDefinition);
                        }
                        else if(drawnSection==5){RecordSettingsInput("Edit New Control Defaults");DrawAppearance();}
                        else if(drawnSection==6)
                        {
                            if(mode==BuildMode.AppProject){RecordSettingsInput("Edit App Variables");dataAuthoring.DrawVariables(appDraft.Settings);}
                            else EditorGUILayout.HelpBox("Variables are available in App Project mode.",MessageType.Info);
                        }
                        if(layout==null&&!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.Warning);
                    }
                }
                finally{EditorGUILayout.EndScrollView();}
            }
            finally{GUILayout.EndArea();EditorGUIUtility.labelWidth=previousLabelWidth;}
            // The action stays visible independently of tools scrolling.
            if(mode!=BuildMode.MyTemplates&&!library)DrawBuildFooter(pane,footerHeight);
        }
        void DrawPropertiesPane(Rect pane,ScreenLayout layout)
        {
            const float padding=7;
            if(Event.current.type==EventType.Repaint)EditorGUI.DrawRect(pane,DesignerTheme.Panel);
            var body=new Rect(pane.x+padding,pane.y+padding,Mathf.Max(1,pane.width-2*padding),Mathf.Max(1,pane.height-2*padding));
            float previousLabelWidth=EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth=Mathf.Clamp(pane.width*.42f,90,155);
            GUILayout.BeginArea(body);
            try
            {
                propertyScroll=EditorGUILayout.BeginScrollView(propertyScroll);
                try
                {
                    EditorGUILayout.LabelField("Element Properties",EditorStyles.largeLabel);
                    if(layout==null)
                    {
                        EditorGUILayout.HelpBox(mode==BuildMode.MyTemplates?"Choose a design mode to edit elements.":"Load a screen to edit its elements.",MessageType.None);
                        return;
                    }
                    designer.Bind(layout);
                    if(mode!=BuildMode.EditExisting&&(designer.ContainerSelected||toolsSection==2||inspector.LayoutTab))
                    {
                        designer.DrawContainerProperties(layout,Repaint);
                        if(designer.ContainerSelected)return;
                    }
                    if(designer.SelectionCount==0)
                    {EditorGUILayout.LabelField("Select an element on the canvas or in Controls.",EditorStyles.wordWrappedLabel);return;}
                    var eventType=Event.current.type;
                    if(designer.SelectionCount==1&&eventType!=EventType.Layout&&eventType!=EventType.Repaint&&eventType!=EventType.Used)
                        Undo.RecordObject(this,"Edit Element Properties");
                    Action onClick=mode==BuildMode.AppProject?(Action)(()=>DrawAppNavigation(layout)):null;
                    inspector.Draw(layout,designer,palette,useIcons,iconStyle,filledIcons,mode==BuildMode.EditExisting,finish,Repaint,onClick,mode==BuildMode.AppProject?appDraft.Settings:null);

                }
                finally{EditorGUILayout.EndScrollView();}
            }
            finally{GUILayout.EndArea();EditorGUIUtility.labelWidth=previousLabelWidth;}
        }
        void DrawBuildFooter(Rect pane,float footerHeight)
        {
            const float padding=7;
            if(mode!=BuildMode.MyTemplates)
            {
                var layout=CurrentDraft();
                var footer=new Rect(pane.x+padding,pane.yMax-footerHeight+4,Mathf.Max(1,pane.width-padding*2),footerHeight-8);
                if(Event.current.type==EventType.Repaint)EditorGUI.DrawRect(new Rect(pane.x,pane.yMax-footerHeight,pane.width,1),new Color(.16f,.16f,.16f));
                using(new EditorGUI.DisabledScope(!ModularUICreateMenu.ScreenBuildAllowed || layout==null || string.IsNullOrWhiteSpace(layout.Name) || (mode!=BuildMode.EditExisting&&mode!=BuildMode.AppProject&&layout.Elements.Count==0)))
                {
                    if(DesignerTheme.PrimaryButton(new Rect(footer.x,footer.y,footer.width,32),mode==BuildMode.AppProject?"Generate App":mode==BuildMode.EditExisting?"Apply Changes":"Generate "+(layout!=null&&layout.IsScreen?"Screen":"Section")))
                    {
                        designer.AnimationPreview.Stop();
                        if(mode==BuildMode.AppProject)
                        {
                            try{var definition=ModularUICreateMenu.GenerateApp(appDraft,parent,palette,projectPalette,animate,animation,useIcons,iconStyle,filledIcons,shape,finish,defaultCustomPalette);status="App generated. Enter Play Mode to test navigation.";EditorGUIUtility.PingObject(definition);}
                            catch(Exception ex){status=ex.Message;Debug.LogException(ex);EditorUtility.DisplayDialog("App Build Failed",ex.Message,"OK");}
                        }
                        else if(mode==BuildMode.EditExisting)
                        {
                            if(ModularUICreateMenu.ApplyScreenEdits(editSession,palette,projectPalette,useIcons,iconStyle,filledIcons,shape,finish,out status))
                            {
                                try{editSession=ScreenEditSession.Capture(editSession.Root);designer.Reset();}
                                catch(Exception ex){status+=" Reload manually: "+ex.Message;editSession=null;}
                            }
                        }
                        else
                        {
                            var result=ModularUICreateMenu.GenerateScreen(layout,parent,palette,projectPalette,animate,animation,useIcons,iconStyle,filledIcons,shape,finish);
                            status=result?"Created "+result.name+".":"Nothing created.";
                            if(result&&exportRuntimeDefinition)
                            {
                                try{var definition=ScreenRuntimeExport.Export(result,layout);status="Created runtime definition: "+definition.name;EditorGUIUtility.PingObject(definition);}
                                catch(Exception ex){status="Screen created; runtime export failed: "+ex.Message;Debug.LogException(ex);}
                            }
                        }
                    }
                }
                string note=layout!=null&&string.IsNullOrWhiteSpace(layout.Name)?"Enter a screen name above the preview.":status;
                if(!string.IsNullOrEmpty(note))GUI.Label(new Rect(footer.x,footer.y+34,footer.width,22),new GUIContent(note,note),EditorStyles.miniLabel);
            }
        }
        void RecordSettingsInput(string label)
        {
            var t=Event.current.type;
            if(t==EventType.MouseDown||t==EventType.MouseUp||t==EventType.MouseDrag||t==EventType.KeyDown||t==EventType.ExecuteCommand)
                Undo.RecordObject(this,label);
        }
        void DrawDraftSettings()
        {
            if(mode==BuildMode.CustomScreen)
            {
                CurrentDraft();
                customPortrait=ModularUIEffects.DesignerDropdown.Popup("Orientation",customPortrait?1:0,new[]{"Landscape","Portrait"})==1;
                if(GUILayout.Button("Clear Custom Screen") && EditorUtility.DisplayDialog("Clear Screen","Reset the draft layout? Existing scene UI will not be changed.","Clear","Cancel"))
                {RecordDraftUndo("Clear Custom Screen");customDraft=NewDraft();designer.Reset();}
                return;
            }
            if(mode==BuildMode.Screens)
            {
                screen=(ScreenTemplate)ModularUIEffects.DesignerDropdown.EnumPopup("Template",screen);
                portrait=ModularUIEffects.DesignerDropdown.Popup("Orientation",portrait?1:0,new[]{"Landscape","Portrait"})==1;
                header=EditorGUILayout.Toggle("Header",header);
                using(new EditorGUI.DisabledScope(!header))back=EditorGUILayout.Toggle("Back Button",back);
                navigation=EditorGUILayout.Toggle("Bottom Navigation",navigation);
            }
            else section=(ScreenSection)ModularUIEffects.DesignerDropdown.EnumPopup("Section",section);
            if(GUILayout.Button("Reset Template Layout") && EditorUtility.DisplayDialog("Reset Template","Discard layout edits to this draft?","Reset","Cancel"))
            {templateDraft=null;designer.Reset();}
            EditorGUILayout.HelpBox("Changing template options rebuilds its draft.",MessageType.None);
        }
        void DrawAppearance()
        {
            EditorPaletteSelector.Draw("Default Palette",ref palette,ref defaultCustomPalette);
            projectPalette=EditorGUILayout.Toggle("Default Project Palette",projectPalette);
            EditorGUILayout.LabelField("Palette defaults apply to new controls only.",EditorStyles.wordWrappedMiniLabel);
            shape=(ScreenShape)ModularUIEffects.DesignerDropdown.EnumPopup("Default Shape",shape);
            finish=(ScreenFinish)ModularUIEffects.DesignerDropdown.EnumPopup("Default Style",finish);
            useIcons=EditorGUILayout.Toggle("Default Google Icons",useIcons);
            if(useIcons){iconStyle=(MaterialSymbolStyle)ModularUIEffects.DesignerDropdown.EnumPopup("Icon Style",iconStyle);filledIcons=EditorGUILayout.Toggle("Filled Icons",filledIcons);}
            if(mode!=BuildMode.EditExisting)
            {
                animate=EditorGUILayout.Toggle("Entrance Animation",animate);
                if(!animate&&designer.AnimationPreview.ScreenPlaying)designer.AnimationPreview.Stop();
                if(animate)
                {
                    animation=Animations[ModularUIEffects.DesignerDropdown.Popup("Animation",Mathf.Max(0,Array.IndexOf(Animations,animation)),Animations.Select(p=>ScreenLayout.Nice(p)).ToArray())];
                    designer.AnimationPreview.DrawControls(CurrentDraft(),null,new ScreenElementEffects{AnimationPreset=animation},Repaint);
                }
            }
        }
        void DrawLibrary()
        {
            if(templates==null)templates=ScreenTemplateLibrary.Load();
            EditorGUILayout.LabelField("Saved Templates",EditorStyles.boldLabel);
            var options=new[]{"Choose a prefab"}.Concat(templates.Select(p=>p.name)).ToArray();
            int index=ModularUIEffects.DesignerDropdown.Popup("Template",Mathf.Max(0,Array.IndexOf(templates,savedTemplate)+1),options);
            savedTemplate=index>0?templates[index-1]:null;
            using(new EditorGUI.DisabledScope(!savedTemplate || !ModularUICreateMenu.ScreenBuildAllowed))
                if(GUILayout.Button("Instantiate Template",GUILayout.Height(30)))
                {
                    var instance=ModularUICreateMenu.InstantiateScreenTemplate(savedTemplate,parent);
                    status=instance?"Created "+instance.name:"Could not create template.";
                }
            EditorGUILayout.Space(10);
            var selected=Selection.activeGameObject;
            EditorGUILayout.LabelField("Runtime Screen Definition",EditorStyles.boldLabel);
            if(GUILayout.Button("Generate Starter Runtime Toolbox"))
            {
                try
                {
                    var definition=ScreenRuntimeToolbox.Create(parent,palette,projectPalette,iconStyle,filledIcons,custom:defaultCustomPalette);
                    status=definition?"Starter toolbox saved: "+AssetDatabase.GetAssetPath(definition):"Toolbox creation cancelled.";
                }
                catch(Exception ex){status=ex.Message;Debug.LogException(ex);}
            }

            var runtimeTarget=Selection.activeGameObject;
            using(new EditorGUI.DisabledScope(!ScreenRuntimeExport.CanExport(runtimeTarget)))
                if(GUILayout.Button("Export Selected Runtime Definition"))
                {
                    try{var definition=ScreenRuntimeExport.Export(runtimeTarget);status="Exported "+AssetDatabase.GetAssetPath(definition);EditorGUIUtility.PingObject(definition);}
                    catch(Exception ex){status=ex.Message;Debug.LogException(ex);}
                }
            if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.Info);
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Save selected screen or section",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Save the screen root or section root. References to external scene objects are not portable in a prefab.",MessageType.None);
            EditorGUILayout.LabelField(selected?selected.name:"No selection");
            using(new EditorGUI.DisabledScope(!ModularUICreateMenu.ScreenBuildAllowed || !ScreenTemplateLibrary.CanSave(selected)))
                if(GUILayout.Button("Save Selection as Template"))
                {
                    try
                    {
                        var saved=ScreenTemplateLibrary.Save(selected);
                        status=saved?"Saved "+saved.name:"Could not save template.";
                        if(saved)savedTemplate=saved;
                        Refresh();
                    }
                    catch(Exception e){status=e.Message;Debug.LogException(e);}
                }
            EditorGUILayout.LabelField(ScreenTemplateLibrary.Folder,EditorStyles.miniLabel);
            if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.None);
        }
        static ScreenLayout NewDraft()
        {
            var result=new ScreenLayout{Name="Custom Screen",Size=new Vector2(1920,1080),IsScreen=true,Background=new ScreenBackgroundSettings{Mode=ScreenBackgroundMode.Transparent}};
            return result;
        }
    }
}
