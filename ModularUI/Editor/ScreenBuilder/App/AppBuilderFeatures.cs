using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class ModularUIScreenBuilderWindow
    {
        [SerializeField] bool showAppSettings;
        readonly AppDataAuthoringGUI dataAuthoring=new AppDataAuthoringGUI();
        string barCountScreen;
        int barButtonCount,lastBarButtonCount=-1;
        void DrawAppFeatures(AppDraftScreen active)
        {
            var next=(AppScreenRole)ModularUIEffects.DesignerDropdown.EnumPopup("Screen Role",active.Role);
            if(next!=active.Role)
            {
                if(next!=AppScreenRole.Screen&&active.Id==appDraft.StartupScreenId)status="Set another startup screen first.";
                else if(next==AppScreenRole.NavigationBar&&appDraft.Screens.Any(s=>s!=active&&s.Role==AppScreenRole.NavigationBar))status="Only one persistent navigation bar is allowed.";
                else
                {
                    RecordDraftUndo("Change Screen Role");active.Role=next;
                    foreach(var screen in appDraft.Screens)foreach(var e in screen.Layout.Elements)
                        if(e.Navigation!=null&&AppRouteRules.HasTarget(e.Navigation.Action)&&e.Navigation.TargetScreenId==active.Id&&!AppRouteRules.TargetAllowed(e.Navigation.Action,next))e.Navigation=new AppNavigation();
                    status="Screen role changed; incompatible links cleared.";
                }
            }
            if(active.Role==AppScreenRole.NavigationBar)
            {
                EditorGUILayout.HelpBox("Design the shared navigation bar here. Other screens show it as a read-only preview.",MessageType.None);
                DrawBarButtonCount(active);
            }
            if(active.Role==AppScreenRole.Screen)
            {
                bool show=EditorGUILayout.Toggle("Show Navigation Bar",!active.HideNavigationBar);
                if(show==active.HideNavigationBar){RecordDraftUndo("Toggle Navigation Bar");active.HideNavigationBar=!show;Repaint();}
                var shared=appDraft.Screens.Find(s=>s.Role==AppScreenRole.NavigationBar);
                if(shared!=null&&GUILayout.Button("Edit Navigation Bar")){SwitchAppScreen(shared.Id);return;}
            }
            if(active.Role==AppScreenRole.Modal)EditorGUILayout.HelpBox("Opened over the current screen. Use a transparent background and a close button.",MessageType.None);
            if(active.Role==AppScreenRole.Popup)EditorGUILayout.HelpBox("Non-modal overlay. Use a transparent background; underlying controls remain available.",MessageType.None);
        }
        void DrawAppShared(AppDraftScreen active)
        {
            if(appDraft.Settings==null)appDraft.Settings=new AppProjectSettings();
            ScreenBackgroundEditor.DrawApp(appDraft,RecordDraftUndo,Repaint);
            var shared=appDraft.Screens.Find(s=>s.Role==AppScreenRole.NavigationBar);
            if(shared!=null&&GUILayout.Button("Edit Navigation Bar")){SwitchAppScreen(shared.Id);toolsSection=0;}
            using(new EditorGUI.DisabledScope(appDraft.Screens.Count>=RuntimeAppProject.MaxScreens||appDraft.Screens.Any(s=>s.Role==AppScreenRole.NavigationBar)))
                if(GUILayout.Button("Add Navigation Bar"))
                {
                    RecordDraftUndo("Add Navigation Bar");
                    var layout=ScreenTemplates.Create(ScreenSection.NavigationBar);layout.IsScreen=true;
                    layout.Background=new ScreenBackgroundSettings{Mode=ScreenBackgroundMode.Transparent};
                    var entry=new AppDraftScreen{Id=System.Guid.NewGuid().ToString("N"),Role=AppScreenRole.NavigationBar,Layout=layout};
                    appDraft.Screens.Add(entry);SwitchAppScreen(entry.Id);toolsSection=0;
                    return;
                }
            showAppSettings=EditorGUILayout.Foldout(showAppSettings,"App Layout & Modals",true);
            if(showAppSettings)AppProjectAuthoringGUI.Settings(appDraft.Settings);
            if(GUILayout.Button("Script Registry"))ModularUIScriptRegistryInspector.CreateRegistry();
            if(GUILayout.Button("Data Manager")){toolsSection=6;Repaint();}
            if(GUILayout.Button("Navigation Graph"))AppNavigationGraphWindow.OpenFor(this);
        }
        void DrawBarButtonCount(AppDraftScreen screen)
        {
            var buttons=screen.Layout.Elements.Where(e=>e.Kind==ScreenElementKind.Button).ToList();
            int actual=buttons.Count;
            if(barCountScreen!=screen.Id||lastBarButtonCount!=actual)
            {barCountScreen=screen.Id;lastBarButtonCount=actual;barButtonCount=Mathf.Clamp(actual,1,Mathf.Max(12,actual));}
            barButtonCount=EditorGUILayout.IntSlider("Button Count",barButtonCount,1,Mathf.Max(12,actual));
            if(!GUILayout.Button("Apply Count / Even Spacing"))return;
            if(barButtonCount<actual&&!EditorUtility.DisplayDialog("Reduce Navigation Buttons","Remove the last "+(actual-barButtonCount)+" button(s), including their actions? Undo restores them.","Remove","Cancel"))return;
            if(screen.Layout.Elements.Count+Mathf.Max(0,barButtonCount-actual)>RuntimeScreenInstance.MaxElements){status="Too many controls.";return;}
            RecordDraftUndo("Set Navigation Bar Button Count");
            for(int i=actual-1;i>=barButtonCount;i--){screen.Layout.Elements.Remove(buttons[i]);buttons.RemoveAt(i);}
            while(buttons.Count<barButtonCount)
            {
                string name="Button "+(buttons.Count+1);
                screen.Layout.Add(ScreenElementKind.Button,"Navigation",name,name,AppProjectSettings.BarButtonRect(buttons.Count,barButtonCount));
                buttons.Add(screen.Layout.Elements[screen.Layout.Elements.Count-1]);
            }
            for(int i=0;i<buttons.Count;i++){buttons[i].ContainerId=null;buttons[i].Bounds=AppProjectSettings.BarButtonRect(i,buttons.Count);}
            lastBarButtonCount=buttons.Count;designer.Reset();Repaint();
        }
        internal List<AppGraphNode> AppGraphNodes()
        {
            if(appDraft==null)return new List<AppGraphNode>();
            return appDraft.Screens.Select(s=>new AppGraphNode{Id=s.Id,Name=s.Layout.Name,Role=s.Role,
                Links=s.Layout.Elements.Where(e=>e.Navigation!=null&&e.Navigation.Action!=AppNavigationAction.None)
                    .Select(e=>new AppGraphLink{Name=e.Name,Route=e.Navigation}).ToList()}).ToList();
        }
        internal string AppGraphStartup=>appDraft?.StartupScreenId;
        internal string AppGraphSelected=>activeAppScreenId;
        internal void AppGraphSelect(string id)=>SwitchAppScreen(id);
    }
    internal sealed class AppNavigationGraphWindow : EditorWindow
    {
        ModularUIScreenBuilderWindow owner;
        Vector2 scroll;
        internal static void OpenFor(ModularUIScreenBuilderWindow builder)
        {
            var window=GetWindow<AppNavigationGraphWindow>("Navigation Graph");window.owner=builder;window.minSize=new Vector2(360,260);window.Show();
        }
        void OnGUI()
        {
            using(var theme=ModularUIEffects.EditorDesignerTheme.Open(this))DrawThemedGUI();
        }
        void DrawThemedGUI()
        {
            if(!owner){EditorGUILayout.HelpBox("Open an App Project in Screen Builder.",MessageType.Info);return;}
            scroll=EditorGUILayout.BeginScrollView(scroll);
            AppNavigationGraph.Draw(owner.AppGraphNodes(),owner.AppGraphStartup,owner.AppGraphSelected,owner.AppGraphSelect,Mathf.Max(300,position.width-24));
            EditorGUILayout.EndScrollView();
        }
        void OnInspectorUpdate(){if(owner)Repaint();}
    }
}
