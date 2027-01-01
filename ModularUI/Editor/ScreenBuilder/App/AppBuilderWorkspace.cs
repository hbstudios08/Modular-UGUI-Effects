using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class ModularUIScreenBuilderWindow
    {
        [SerializeField] AppBuilderDraft appDraft;
        [SerializeField] string activeAppScreenId;
        [SerializeField] ModularUIAppDraftAsset appFile;
        [SerializeField] bool newAppScreenFromTemplate;
        [SerializeField] ScreenTemplate appScreenTemplate;
        AppDraftScreen CurrentAppScreen()
        {
            if(appDraft==null||appDraft.Screens==null||appDraft.Screens.Count==0)
            {
                var first=NewDraft();first.Name="Home";
                var id=Guid.NewGuid().ToString("N");
                appDraft=new AppBuilderDraft{Id=Guid.NewGuid().ToString("N"),StartupScreenId=id};
                appDraft.Screens.Add(new AppDraftScreen{Id=id,Layout=first});activeAppScreenId=id;
            }
            var selected=appDraft.Find(activeAppScreenId)??appDraft.Screens[0];activeAppScreenId=selected.Id;return selected;
        }
        void SwitchAppScreen(string id)
        {
            if(appDraft.Find(id)==null)return;
            activeAppScreenId=id;designer.Reset();Repaint();
        }
        void DrawAppTools()
        {
            var active=CurrentAppScreen();
            if(appDraft.Settings==null)appDraft.Settings=new AppProjectSettings();
            appDraft.Name=EditorGUILayout.TextField("App Name",appDraft.Name??"");
            var generation=(AppGenerationMode)DesignerDropdown.EnumPopup("Generation Mode",appDraft.Settings.GenerationMode);
            if(generation!=appDraft.Settings.GenerationMode){RecordDraftUndo("Change App Generation Mode");appDraft.Settings.GenerationMode=generation;}
            EditorGUILayout.LabelField(generation==AppGenerationMode.Static?"Editable scene hierarchy with all screens created.":"Build screens on demand at runtime.",EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(4);
            appFile=(ModularUIAppDraftAsset)EditorGUILayout.ObjectField("Project Asset",appFile,typeof(ModularUIAppDraftAsset),false);
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Save Project"))SaveAppDraft();
            using(new EditorGUI.DisabledScope(!appFile||appFile.Draft==null))
                if(GUILayout.Button("Open Project")&&EditorUtility.DisplayDialog("Open App Project","Replace the current workspace with the saved project?","Open","Cancel"))
                {RecordDraftUndo("Open App Project");appDraft=appFile.Draft.Copy();activeAppScreenId=appDraft.StartupScreenId;designer.Reset();Repaint();}
            EditorGUILayout.EndHorizontal();
            active=CurrentAppScreen();
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Screens",EditorStyles.boldLabel);
            var screens=appDraft.Screens;
            foreach(var entry in screens.ToArray())
            {
                EditorGUILayout.BeginHorizontal();
                string label=(entry.Id==appDraft.StartupScreenId?"[Start] ":"")+entry.Layout.Name+(entry.Role==AppScreenRole.Screen?"":" ["+entry.Role+"]");
                if(GUILayout.Toggle(entry==active,new GUIContent(label,label),GUI.skin.button,GUILayout.MinWidth(30))&&entry!=active){string id=entry.Id;EditorApplication.delayCall+=()=>{if(this&&appDraft!=null)SwitchAppScreen(id);};}
                if(GUILayout.Button("...",GUILayout.Width(30)))OpenScreenActions(entry);
                EditorGUILayout.EndHorizontal();
            }
            active=CurrentAppScreen();
            newAppScreenFromTemplate=EditorGUILayout.Toggle("From Template",newAppScreenFromTemplate);
            if(newAppScreenFromTemplate)appScreenTemplate=(ScreenTemplate)ModularUIEffects.DesignerDropdown.EnumPopup("Template",appScreenTemplate);
            using(new EditorGUI.DisabledScope(screens.Count>=RuntimeAppProject.MaxScreens))
                if(GUILayout.Button("Add Screen"))
                {
                    RecordDraftUndo("Add App Screen");
                    bool p=active.Layout.Size.y>active.Layout.Size.x;
                    var draft=newAppScreenFromTemplate?ScreenTemplates.Create(appScreenTemplate,p,true,true,false):NewDraft();
                    if(!newAppScreenFromTemplate){draft.Name="Screen "+(screens.Count+1);draft.Size=active.Layout.Size;}
                    var id=Guid.NewGuid().ToString("N");screens.Add(new AppDraftScreen{Id=id,Layout=draft});SwitchAppScreen(id);active=CurrentAppScreen();
                }
            if(active.Layout.Reference==null)
                active.Layout.Reference=new UIReferenceSettings{Enabled=true,Name=UIReferenceNames.Unique(active.Layout.Name,screens.Where(s=>s!=active).Select(s=>s.Layout.Reference))};
            if(Event.current.type!=EventType.Layout&&Event.current.type!=EventType.Repaint&&Event.current.type!=EventType.Used)Undo.RecordObject(this,"Edit Screen Reference");
            UIReferenceEditor.Draw(active.Layout.Reference,active.Layout.Name,screens.Where(s=>s!=active).Select(s=>s.Layout.Reference),true);
            if(GUILayout.Button("Copy C# Using"))
                EditorGUIUtility.systemCopyBuffer="using ModularUI;";
            EditorGUILayout.LabelField("Generate App to update direct screen references (using ModularUI;).",EditorStyles.wordWrappedMiniLabel);
            DrawAppFeatures(active);
            bool portraitMode=active.Layout.Size.y>active.Layout.Size.x;
            if(active.Role!=AppScreenRole.NavigationBar&&(ModularUIEffects.DesignerDropdown.Popup("Orientation",portraitMode?1:0,new[]{"Landscape","Portrait"})==1)!=portraitMode)
            {RecordDraftUndo("Change Screen Orientation");active.Layout.Size=portraitMode?new Vector2(1920,1080):new Vector2(1080,1920);designer.Reset();}
            if(GUILayout.Button("Clear Active Screen")&&EditorUtility.DisplayDialog("Clear Screen","Remove the active screen's controls and layouts? Its navigation identity stays intact.","Clear","Cancel"))
            {
                RecordDraftUndo("Clear App Screen");var cleared=NewDraft();cleared.Name=active.Layout.Name;cleared.Size=active.Layout.Size;cleared.Reference=active.Layout.Reference?.Copy();active.Layout=cleared;designer.Reset();
            }

        }
        void OpenScreenActions(AppDraftScreen entry)
        {
            var menu=new GenericMenu();var screens=appDraft.Screens;int index=screens.IndexOf(entry);
            void Item(string title,bool allowed,Action action)
            {
                if(allowed)menu.AddItem(new GUIContent(title),false,()=>{if(this&&appDraft!=null&&ReferenceEquals(appDraft.Screens,screens)&&screens.Contains(entry)){action();Repaint();}});
                else menu.AddDisabledItem(new GUIContent(title));
            }
            Item("Set Startup",entry.Role==AppScreenRole.Screen&&entry.Id!=appDraft.StartupScreenId,()=>{RecordDraftUndo("Set Startup Screen");appDraft.StartupScreenId=entry.Id;});
            Item("Duplicate",screens.Count<RuntimeAppProject.MaxScreens,()=>{
                RecordDraftUndo("Duplicate Screen");var copy=JsonUtility.FromJson<ScreenLayout>(JsonUtility.ToJson(entry.Layout));copy.Name=entry.Layout.Name+" Copy";copy.Reference=null;
                string id=Guid.NewGuid().ToString("N");
                screens.Insert(screens.IndexOf(entry)+1,new AppDraftScreen{Id=id,Role=entry.Role==AppScreenRole.Modal||entry.Role==AppScreenRole.Popup?entry.Role:AppScreenRole.Screen,Layout=copy,HideNavigationBar=entry.HideNavigationBar});SwitchAppScreen(id);
            });
            Item("Move Up",index>0,()=>MoveAppEntry(entry,-1));
            Item("Move Down",index<screens.Count-1,()=>MoveAppEntry(entry,1));
            menu.AddSeparator("");
            Item("Delete",screens.Count>1&&(entry.Role!=AppScreenRole.Screen||screens.Count(x=>x.Role==AppScreenRole.Screen)>1),()=>{
                if(!EditorUtility.DisplayDialog("Delete Screen","Remove this screen and clear incoming navigation links?","Delete","Cancel"))return;
                RecordDraftUndo("Delete Screen");int oldIndex=screens.IndexOf(entry);screens.Remove(entry);
                foreach(var screen in screens)foreach(var e in screen.Layout.Elements)
                    if(e.Navigation!=null&&e.Navigation.TargetScreenId==entry.Id)e.Navigation=new AppNavigation();
                if(appDraft.StartupScreenId==entry.Id)appDraft.StartupScreenId=screens.First(x=>x.Role==AppScreenRole.Screen).Id;
                if(activeAppScreenId==entry.Id)SwitchAppScreen(screens[Mathf.Clamp(oldIndex,0,screens.Count-1)].Id);
            });
            menu.ShowAsContext();
        }
        void MoveAppEntry(AppDraftScreen entry,int delta)
        {
            var screens=appDraft.Screens;int index=screens.IndexOf(entry),next=index+delta;
            if(index<0||next<0||next>=screens.Count)return;
            RecordDraftUndo("Reorder Screens");screens.RemoveAt(index);screens.Insert(next,entry);
        }
        void SaveAppDraft()
        {
            if(!appFile)
            {
                var path=EditorUtility.SaveFilePanelInProject("Save App Project","AppProject","asset","Choose where to save the editable app project.");
                if(string.IsNullOrEmpty(path))return;
                // Never overwrite an unrelated asset.
                if(AssetDatabase.LoadMainAssetAtPath(path)){status="Choose a new asset filename.";return;}
                appFile=CreateInstance<ModularUIAppDraftAsset>();AssetDatabase.CreateAsset(appFile,path);
            }
            Undo.RecordObject(appFile,"Save App Project");appFile.Draft=appDraft.Copy();EditorUtility.SetDirty(appFile);AssetDatabase.SaveAssets();status="App project saved.";
        }
        void DrawAppNavigation(ScreenLayout layout)
        {
            if(designer.Selected<0||designer.Selected>=layout.Elements.Count)return;
            var element=layout.Elements[designer.Selected];
            if(!ScrollListSettings.Clicks(element.ScrollList)&&!ScreenChildImages.ButtonEnabled(element)&&!(element.Navigation!=null&&element.Navigation.Action!=AppNavigationAction.None))
            {
                EditorGUILayout.HelpBox(ModularUIComposite.Supports(element.Kind)?"Enable Button in the Style tab to configure On Click actions.":"This element does not support button navigation.",MessageType.Info);
                return;
            }
            var action=(element.Navigation??new AppNavigation()).Copy();
            EditorGUILayout.Space(8);EditorGUILayout.LabelField("Navigation Action",EditorStyles.boldLabel);
            string before=JsonUtility.ToJson(action);EditorGUI.BeginChangeCheck();action.Action=(AppNavigationAction)ModularUIEffects.DesignerDropdown.EnumPopup("On Click",action.Action);
            if(AppRouteRules.HasTarget(action.Action))
            {
                var options=appDraft.Screens.Where(s=>s.Id!=activeAppScreenId&&AppRouteRules.TargetAllowed(action.Action,s.Role)).ToList();
                int old=options.FindIndex(s=>s.Id==action.TargetScreenId)+1;
                int next=ModularUIEffects.DesignerDropdown.Popup("Target Screen",old,new[]{"Choose screen"}.Concat(options.Select(s=>s.Layout.Name)).ToArray());
                action.TargetScreenId=next==0?null:options[next-1].Id;
            }
            if(!AppRouteRules.HasTarget(action.Action))action.TargetScreenId=null;
            if(AppRouteRules.ScreenTransition(action.Action))
            {
                action.Transition=(AppTransition)ModularUIEffects.DesignerDropdown.EnumPopup("Transition",action.Transition);
                if(action.Transition!=AppTransition.Instant)
                {
                    action.Duration=EditorGUILayout.Slider("Duration",action.Duration,0,5);
                    action.Easing=(AppTransitionEase)ModularUIEffects.DesignerDropdown.EnumPopup("Easing",action.Easing);
                }
                if(action.Action==AppNavigationAction.Back)action.ReverseOnBack=EditorGUILayout.Toggle("Reverse Last Transition",action.ReverseOnBack);
                if(!ScrollListSettings.Clicks(element.ScrollList)&&!ScreenChildImages.ButtonEnabled(element))EditorGUILayout.HelpBox("Enable Button before generating the app.",MessageType.Warning);
            }
            if(action.Action==AppNavigationAction.CustomScript)ScriptActionEditorGUI.Draw(action,appDraft.Settings);
            AppProjectAuthoringGUI.RouteFields(action,appDraft.Settings);
            if(EditorGUI.EndChangeCheck()||before!=JsonUtility.ToJson(action)){RecordDraftUndo("Edit Navigation");element.Navigation=action;Repaint();}
        }
    }
}
