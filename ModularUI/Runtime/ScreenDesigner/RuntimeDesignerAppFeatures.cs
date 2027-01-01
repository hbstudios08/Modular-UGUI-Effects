using System;
using System.Linq;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class ModularUIRuntimeDesigner
    {
        bool showRuntimeAppSettings,showRuntimeAppGraph;
        readonly AppDataAuthoringGUI runtimeDataAuthoring=new AppDataAuthoringGUI();
        Vector2 runtimeGraphScroll;
        string runtimeBarCountScreen;
        int runtimeButtonCount,lastRuntimeButtonCount=-1;
        bool confirmBarReduction;
        void DrawRuntimeAppFeatures()
        {
            if(appProject.Settings==null)appProject.Settings=new AppProjectSettings();
            var active=appProject.Find(activeAppScreenId);if(active==null)return;
            var role=Cycle("Screen role",active.Role);
            if(role!=active.Role)Queue(()=>SetAppRole(role));
            if(active.Role==AppScreenRole.NavigationBar){GUILayout.Label("Persistent bar: edit the shared buttons here.");DrawRuntimeBarButtonCount(active);}
            if(active.Role==AppScreenRole.Screen)
            {
                bool show=GUILayout.Toggle(!active.HideNavigationBar,"Show Navigation Bar");
                active.HideNavigationBar=!show;
                var bar=appProject.FindNavigationBar();
                if(bar!=null&&GUILayout.Button("Edit Navigation Bar"))Queue(()=>SwitchAppScreen(bar.Id));
            }
            if(active.Role==AppScreenRole.Modal)GUILayout.Label("Modal: overlays the current screen.");
            if(active.Role==AppScreenRole.Popup)GUILayout.Label("Popup: non-modal overlay, underlying controls remain active.");
        }
        void DrawRuntimeShared()
        {
            if(appProject.Settings==null)appProject.Settings=new AppProjectSettings();
            DrawAppBackground();
            var bar=appProject.FindNavigationBar();
            if(bar!=null&&GUILayout.Button("Edit Navigation Bar"))Queue(()=>{SwitchAppScreen(bar.Id);runtimeToolsSection=0;});
            if(!appProject.Screens.Any(s=>s.Role==AppScreenRole.NavigationBar)&&appProject.Screens.Count<RuntimeAppProject.MaxScreens&&GUILayout.Button("Add Navigation Bar"))
                Queue(()=>{AddAppScreen(false);SetAppRole(AppScreenRole.NavigationBar);ResizeRuntimeBarButtons(4);runtimeToolsSection=0;});
            if(GUILayout.Button(showRuntimeAppSettings?"Hide App Layout & Modals":"App Layout & Modals"))showRuntimeAppSettings=!showRuntimeAppSettings;
            if(showRuntimeAppSettings)AppProjectAuthoringGUI.Settings(appProject.Settings);
            RunCustomActionsInPreview=GUILayout.Toggle(RunCustomActionsInPreview,"Run custom scripts in App Preview");
            if(RunCustomActionsInPreview)GUILayout.Label("Preview clicks call real registered scripts.");
            if(GUILayout.Button("Data Manager")){runtimeToolsSection=6;toolScroll=Vector2.zero;}
            if(GUILayout.Button(showRuntimeAppGraph?"Hide Navigation Graph":"Navigation Graph"))showRuntimeAppGraph=!showRuntimeAppGraph;
            if(showRuntimeAppGraph)
            {
                var nodes=appProject.Screens.Select(s=>new AppGraphNode{Id=s.Id,Name=s.Id==activeAppScreenId?draft.Name:s.Name,Role=s.Role,
                    Links=(s.Id==activeAppScreenId?draft:s.Layout).Elements.Where(e=>e.Navigation!=null&&e.Navigation.Action!=AppNavigationAction.None)
                        .Select(e=>new AppGraphLink{Name=e.Name,Route=e.Navigation}).ToList()}).ToList();
                runtimeGraphScroll=GUILayout.BeginScrollView(runtimeGraphScroll,GUILayout.Height(330));
                try{AppNavigationGraph.Draw(nodes,appProject.StartupScreenId,activeAppScreenId,id=>Queue(()=>SwitchAppScreen(id)),460);}
                finally{GUILayout.EndScrollView();}
            }
        }
        void DrawRuntimeBarButtonCount(AppScreen screen)
        {
            int actual=draft.Elements.Count(e=>Prototype(e.TemplateId)?.Kind==ScreenElementKind.Button);
            if(runtimeBarCountScreen!=screen.Id||lastRuntimeButtonCount!=actual)
            {runtimeBarCountScreen=screen.Id;lastRuntimeButtonCount=actual;runtimeButtonCount=Mathf.Max(1,actual);confirmBarReduction=false;}
            GUILayout.Label("Button Count: "+runtimeButtonCount);
            int requested=Mathf.RoundToInt(GUILayout.HorizontalSlider(runtimeButtonCount,1,Mathf.Max(12,actual),GUILayout.Height(22)));
            if(requested!=runtimeButtonCount){runtimeButtonCount=requested;confirmBarReduction=false;}
            if(GUILayout.Button("Apply Count / Even Spacing"))
            {
                if(runtimeButtonCount<actual)confirmBarReduction=true;
                else{int count=runtimeButtonCount;Queue(()=>ResizeRuntimeBarButtons(count));}
            }
            if(confirmBarReduction)
            {
                GUILayout.Label("Remove last "+(actual-runtimeButtonCount)+" button(s)?");
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("Confirm")){int count=runtimeButtonCount;confirmBarReduction=false;Queue(()=>ResizeRuntimeBarButtons(count));}
                if(GUILayout.Button("Cancel"))confirmBarReduction=false;
                GUILayout.EndHorizontal();
            }
        }
        void ResizeRuntimeBarButtons(int count)
        {
            if(appProject.Find(activeAppScreenId)?.Role!=AppScreenRole.NavigationBar)return;
            var next=Clone(draft);var buttons=next.Elements.Where(e=>Prototype(e.TemplateId)?.Kind==ScreenElementKind.Button).ToList();
            if(next.Elements.Count+Mathf.Max(0,count-buttons.Count)>RuntimeScreenInstance.MaxElements){status="Too many controls.";return;}
            var tool=Definition.Prototypes.Find(p=>p!=null&&p.Kind==ScreenElementKind.Button&&p.Prefab&&p.Prefab.name=="Button")
                ??Definition.Prototypes.Find(p=>p!=null&&p.Kind==ScreenElementKind.Button&&p.Prefab);
            if(count>buttons.Count&&tool==null){status="No baked Button prototype available.";return;}
            for(int i=buttons.Count-1;i>=count;i--){next.Elements.Remove(buttons[i]);buttons.RemoveAt(i);}
            while(buttons.Count<count)
            {
                var name="Button "+(buttons.Count+1);
                var item=new RuntimeScreenElement{Id=Guid.NewGuid().ToString("N"),TemplateId=tool.Id,Name=name,Text=name,Visible=true,OverrideText=true};
                next.Elements.Add(item);buttons.Add(item);
            }
            for(int i=0;i<buttons.Count;i++){buttons[i].ContainerId=null;buttons[i].Bounds=AppProjectSettings.BarButtonRect(i,buttons.Count);buttons[i].Visible=true;}
            Commit(next);SyncAppScreen();status="Navigation bar updated.";
        }
        void SetAppRole(AppScreenRole role)
        {
            var active=appProject.Find(activeAppScreenId);
            if(active==null||role==active.Role)return;
            if(role!=AppScreenRole.Screen&&active.Id==appProject.StartupScreenId){status="Set another startup screen first.";return;}
            if(role==AppScreenRole.NavigationBar&&appProject.Screens.Any(s=>s!=active&&s.Role==AppScreenRole.NavigationBar)){status="Only one persistent bar is allowed.";return;}
            SyncAppScreen();active.Role=role;
            foreach(var s in appProject.Screens)foreach(var e in s.Layout.Elements)
                if(e.Navigation!=null&&AppRouteRules.HasTarget(e.Navigation.Action)&&e.Navigation.TargetScreenId==active.Id&&!AppRouteRules.TargetAllowed(e.Navigation.Action,role))e.Navigation=new AppNavigation();
            foreach(var e in draft.Elements)
                if(e.Navigation!=null&&AppRouteRules.HasTarget(e.Navigation.Action)&&e.Navigation.TargetScreenId==active.Id&&!AppRouteRules.TargetAllowed(e.Navigation.Action,role))e.Navigation=new AppNavigation();
            SyncEdit();SyncAppScreen();status="Role updated; incompatible links cleared.";
        }
    }
}
