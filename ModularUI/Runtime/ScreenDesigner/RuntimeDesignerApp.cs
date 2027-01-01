using System;
using System.Linq;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class ModularUIRuntimeDesigner
    {
        public ModularUIAppDefinition AppDefinition;
        RuntimeAppProject appProject;
        string activeAppScreenId;
        ModularUIAppController appPreview;
        bool AppMode=>AppDefinition;
        void PrepareApp()
        {
            if(!AppMode)return;
            if(appProject==null||appProject.Id!=AppDefinition.Project.Id)
            {
                appProject=AppDefinition.CopyProject();appProject.Validate(AppDefinition);undo.Clear();redo.Clear();activeAppScreenId=appProject.StartupScreenId;
            }
            var active=appProject.Find(activeAppScreenId)??appProject.Find(appProject.StartupScreenId);
            if(active==null)throw new InvalidOperationException("App has no startup screen.");
            activeAppScreenId=active.Id;Definition=AppDefinition.FindDefinition(active.DefinitionId);
            draft=Clone(active.Layout);
        }
        void SyncAppScreen()
        {
            if(!AppMode||appProject==null||draft==null)return;
            var active=appProject.Find(activeAppScreenId);
            if(active==null)return;
            active.Name=draft.Name;active.Layout=Clone(draft);
        }
        void SwitchAppScreen(string id)
        {
            if(id==activeAppScreenId)return;
            SyncAppScreen();var next=appProject.Find(id);if(next==null)return;
            var oldDefinition=Definition;var oldId=activeAppScreenId;activeAppScreenId=id;
            Definition=AppDefinition.FindDefinition(next.DefinitionId);
            try{Rebuild(Clone(next.Layout),false);}
            catch{Definition=oldDefinition;activeAppScreenId=oldId;throw;}
            activeAppScreenId=id;undo.Clear();redo.Clear();Select(null);activeContainerId=null;containerSelected=false;status="Editing "+next.Name;
        }
        void AddAppScreen(bool duplicate)
        {
            SyncAppScreen();if(appProject.Screens.Count>=RuntimeAppProject.MaxScreens)return;
            var layout=Clone(draft);
            if(!duplicate){layout.Elements.Clear();layout.Containers.Clear();layout.Background=new ScreenBackgroundSettings{Mode=ScreenBackgroundMode.Transparent};}
            layout.Name=duplicate?draft.Name+" Copy":"Screen "+(appProject.Screens.Count+1);
            layout.Reference=new UIReferenceSettings{Enabled=true,Name=UIReferenceNames.Unique(layout.Name,appProject.Screens.Select(s=>s.Layout.Reference))};
            var entry=new AppScreen{Id=Guid.NewGuid().ToString("N"),Role=duplicate&&appProject.Find(activeAppScreenId).Role!=AppScreenRole.NavigationBar?appProject.Find(activeAppScreenId).Role:AppScreenRole.Screen,HideNavigationBar=duplicate&&appProject.Find(activeAppScreenId).HideNavigationBar,Name=layout.Name,DefinitionId=Definition.DefinitionId,Layout=layout};
            appProject.Screens.Add(entry);
            try{SwitchAppScreen(entry.Id);}catch{appProject.Screens.Remove(entry);throw;}
        }
        void RemoveAppScreen()
        {
            if(appProject.Screens.Count<=1)return;
            SyncAppScreen();string removed=activeAppScreenId;
            if(appProject.Find(removed).Role==AppScreenRole.Screen&&appProject.Screens.Count(s=>s.Role==AppScreenRole.Screen)<=1){status="Keep at least one normal screen.";return;}
            var next=appProject.Screens.Find(s=>s.Id!=removed);SwitchAppScreen(next.Id);
            appProject.Screens.RemoveAll(s=>s.Id==removed);
            foreach(var s in appProject.Screens)foreach(var e in s.Layout.Elements)
                if(e.Navigation!=null&&e.Navigation.TargetScreenId==removed)e.Navigation=new AppNavigation();
            // Also update the active draft, rebuilt from its pre-delete layout.
            foreach(var e in draft.Elements)if(e.Navigation!=null&&e.Navigation.TargetScreenId==removed)e.Navigation=new AppNavigation();
            SyncEdit();if(appProject.StartupScreenId==removed)appProject.StartupScreenId=appProject.Screens.First(s=>s.Role==AppScreenRole.Screen).Id;
            SyncAppScreen();status="Screen removed; incoming links cleared.";
        }
        void MoveAppScreen(int delta)
        {
            int index=appProject.Screens.FindIndex(s=>s.Id==activeAppScreenId);
            int next=index+delta;if(index<0||next<0||next>=appProject.Screens.Count)return;
            var screen=appProject.Screens[index];appProject.Screens.RemoveAt(index);appProject.Screens.Insert(next,screen);
        }
        bool confirmDeleteScreen,showScreenActions;
        string referenceScreenId,referenceScreenName;
        void DrawAppScreens()
        {
            if(!AppMode||appProject==null)return;
            GUILayout.Label("App Screens");
            appProject.Name=GUILayout.TextField(appProject.Name??"",256);
            appProject.Settings.GenerationMode=Cycle("Generation Mode",appProject.Settings.GenerationMode);
            GUILayout.Label(appProject.Settings.GenerationMode==AppGenerationMode.Static?"Prebuild all screens when previewing.":"Build screens on demand.");
            foreach(var s in appProject.Screens)
            {
                string label=(s.Id==appProject.StartupScreenId?"[Start] ":"")+(s.Id==activeAppScreenId?draft.Name:s.Name)+(s.Role==AppScreenRole.Screen?"":" ["+s.Role+"]");
                GUILayout.BeginHorizontal();
                if(GUILayout.Toggle(s.Id==activeAppScreenId,label,GUI.skin.button)&&s.Id!=activeAppScreenId){var id=s.Id;Queue(()=>SwitchAppScreen(id));}
                if(GUILayout.Button("...",GUILayout.Width(30))){var id=s.Id;Queue(()=>{SwitchAppScreen(id);showScreenActions=true;confirmDeleteScreen=false;});}
                GUILayout.EndHorizontal();
            }
            if(GUILayout.Button("New Screen"))Queue(()=>AddAppScreen(false));
            if(GUILayout.Button(showScreenActions?"Hide Screen Actions":"... Screen Actions"))showScreenActions=!showScreenActions;
            if(showScreenActions)
            {
                if(GUILayout.Button("Duplicate"))Queue(()=>AddAppScreen(true));
                if(GUILayout.Button("Set Startup"))Queue(()=>{if(appProject.Find(activeAppScreenId).Role!=AppScreenRole.Screen){status="Startup must be a normal screen.";return;}appProject.StartupScreenId=activeAppScreenId;status="Startup screen set.";});
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("Move Up"))Queue(()=>MoveAppScreen(-1));
                if(GUILayout.Button("Move Down"))Queue(()=>MoveAppScreen(1));
                GUILayout.EndHorizontal();
                if(GUILayout.Button("Delete Screen"))confirmDeleteScreen=!confirmDeleteScreen;
            }
            if(confirmDeleteScreen)
            {
                GUILayout.Label("Delete the active screen and its incoming links?");
                GUILayout.BeginHorizontal();if(GUILayout.Button("Confirm Delete")){confirmDeleteScreen=false;Queue(RemoveAppScreen);}
                if(GUILayout.Button("Cancel"))confirmDeleteScreen=false;GUILayout.EndHorizontal();
            }
            if(referenceScreenId!=activeAppScreenId)
            {referenceScreenId=activeAppScreenId;referenceScreenName=draft.Reference?.Name??UIReferenceNames.Unique(draft.Name,appProject.Screens.Where(s=>s.Id!=activeAppScreenId).Select(s=>s.Layout.Reference));}
            GUILayout.Label("Screen Reference");referenceScreenName=GUILayout.TextField(referenceScreenName??"",64);
            if(GUILayout.Button("Apply Screen Reference"))Queue(()=>{
                var next=Clone(draft);var r=next.Reference??new UIReferenceSettings();r.Enabled=true;r.Rename(referenceScreenName);
                var refs=appProject.Screens.Where(s=>s.Id!=activeAppScreenId).Select(s=>s.Layout.Reference).ToList();refs.Add(r);UIReferenceNames.Validate(refs);next.Reference=r;Commit(next);SyncAppScreen();referenceScreenId=null;
            });
            DrawRuntimeAppFeatures();
            GUILayout.Space(6);
        }
        void DrawAppNavigation(RuntimeScreenPrototype prototype)
        {
            if(!AppMode||appProject==null||edit==null||prototype==null)return;
            bool button=ScrollListSettings.Clicks(edit.ScrollList)||(edit.OverrideButtonInteraction?edit.ButtonInteractionEnabled:ModularUIComposite.ButtonEnabled(prototype.Prefab));
            if(!button&&(edit.Navigation==null||edit.Navigation.Action==AppNavigationAction.None))return;
            if(edit.Navigation==null)edit.Navigation=new AppNavigation();
            var route=edit.Navigation;GUILayout.Space(5);GUILayout.Label("Navigation Action");
            route.Action=Cycle("On Click",route.Action);
            if(AppRouteRules.HasTarget(route.Action))
            {
                var targets=appProject.Screens.Where(s=>s.Id!=activeAppScreenId&&AppRouteRules.TargetAllowed(route.Action,s.Role)).ToList();
                int index=targets.FindIndex(s=>s.Id==route.TargetScreenId)+1;
                GUILayout.BeginHorizontal();GUILayout.Label("Target",GUILayout.Width(67));
                if(GUILayout.Button("‹",GUILayout.Width(28)))index=(index+targets.Count)%(targets.Count+1);
                GUILayout.Label(index==0?"Choose screen":targets[index-1].Name);
                if(GUILayout.Button("›",GUILayout.Width(28)))index=(index+1)%(targets.Count+1);
                GUILayout.EndHorizontal();route.TargetScreenId=index==0?null:targets[index-1].Id;
            }
            if(!AppRouteRules.HasTarget(route.Action))route.TargetScreenId=null;
            if(AppRouteRules.ScreenTransition(route.Action))
            {
                route.Transition=Cycle("Transition",route.Transition);
                if(route.Transition!=AppTransition.Instant){route.Duration=Slider("Duration",route.Duration,0,5);route.Easing=Cycle("Easing",route.Easing);}
                if(route.Action==AppNavigationAction.Back)route.ReverseOnBack=GUILayout.Toggle(route.ReverseOnBack,"Reverse last transition");
            }
            if(route.Action==AppNavigationAction.CustomScript)ScriptActionAuthoringGUI.DrawRuntime(route,appProject.Settings);
            AppProjectAuthoringGUI.RouteFields(route,appProject.Settings);
        }
        void ToggleAppPreview()
        {
            if(preview)
            {
                ClearAppPreview();
                Rebuild(Clone(draft),false);RefreshDesignerAppBackground();status="Editing app.";return;
            }
            SyncAppScreen();appProject.Validate(AppDefinition);
            var node=new GameObject("App Preview",typeof(RectTransform));node.transform.SetParent(previewFrame,false);
            RuntimeScreenInstance.SetRect((RectTransform)node.transform,new Rect(0,0,1,1));
            var controller=node.AddComponent<ModularUIAppController>();controller.BuildOnEnable=false;controller.EnableVariablePersistence=false;controller.AllowCustomScriptActions=RunCustomActionsInPreview;
            try{controller.Initialize(AppDefinition,appProject);}
            catch{node.SetActive(false);Destroy(node);throw;}
            ClearDesignerBar();ClearDesignerAppBackground();instance?.Dispose();instance=null;blocker=null;appPreview=controller;preview=true;status=RunCustomActionsInPreview?"App preview: custom script actions are enabled.":"App preview: custom script actions are disabled.";
        }
        void ClearAppPreview()
        {
            if(appPreview){appPreview.gameObject.SetActive(false);Destroy(appPreview.gameObject);}appPreview=null;
        }
        void LoadAppJson(string json)
        {
            var loaded=RuntimeAppProject.FromJson(json);loaded.Validate(AppDefinition);
            if(loaded.Id!=AppDefinition.Project.Id)throw new InvalidOperationException("This JSON belongs to another app definition.");
            var first=loaded.Find(loaded.StartupScreenId);var oldDefinition=Definition;
            Definition=AppDefinition.FindDefinition(first.DefinitionId);
            try{Rebuild(Clone(first.Layout),false);}
            catch{Definition=oldDefinition;throw;}
            ClearAppPreview();appProject=loaded;appBackgroundEdit=null;RefreshDesignerAppBackground();activeAppScreenId=first.Id;undo.Clear();redo.Clear();Select(null);status="App loaded.";
        }
    }
}
