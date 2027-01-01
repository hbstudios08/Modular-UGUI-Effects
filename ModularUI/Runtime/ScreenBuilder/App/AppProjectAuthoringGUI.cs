using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    // Shared IMGUI controls; this file has no UnityEditor dependency.
    public static class AppProjectAuthoringGUI
    {
        public static void Settings(AppProjectSettings settings)
        {
            GUILayout.Label("Persistent Navigation Bar");
            settings.BarDock=(AppBarDock)GUILayout.Toolbar((int)settings.BarDock,new[]{"Bottom","Top"});
            settings.BarHeight=PercentSlider("Height",settings.BarHeight,.05f,.4f);
            settings.ModalDim=PercentSlider("Modal backdrop",settings.ModalDim,0,1);
            settings.CloseOnBackdrop=GUILayout.Toggle(settings.CloseOnBackdrop,"Close modal on backdrop click");
        }
        static float PercentSlider(string label,float value,float min,float max)
        {
            var labelRect=GUILayoutUtility.GetRect(1,20,GUILayout.ExpandWidth(true));
            GUI.Label(labelRect,label+": "+Mathf.RoundToInt(value*100)+"%");
            var sliderRect=GUILayoutUtility.GetRect(1,24,GUILayout.ExpandWidth(true));
            value=GUI.HorizontalSlider(new Rect(sliderRect.x,sliderRect.y+2,sliderRect.width,20),value,min,max);
            GUILayout.Space(4);return value;
        }
        static readonly AppDataAuthoringGUI legacyVariables=new AppDataAuthoringGUI();
        public static void Variables(AppProjectSettings settings)=>legacyVariables.DrawVariables(settings);
        public static void RouteFields(AppNavigation route,AppProjectSettings settings)
        {
            if(route.Action==AppNavigationAction.None)return;
            GUILayout.Space(4);GUILayout.Label("Condition");
            var condition=(AppCondition)GUILayout.SelectionGrid((int)route.Condition,new[]{"Always","Equals","Not Equal","Exists","Missing",">","<",">=","<="},2);
            if(condition!=route.Condition){route.Condition=condition;GUI.changed=true;}
            if(route.Condition!=AppCondition.Always)
            {
                route.ConditionKey=KeyField("State key",route.ConditionKey,settings);
                if(AppRouteRules.NeedsComparison(route.Condition))
                {GUILayout.Label(AppRouteRules.IsNumeric(route.Condition)?"Compare number":"Compare value");route.ConditionValue=GUILayout.TextField(route.ConditionValue??"",1024);}
                GUILayout.Label("If false, the action is skipped.");
            }
            if(route.Action==AppNavigationAction.SetState)
            {
                route.StateKey=KeyField("Set state key",route.StateKey,settings);
                AppDataAuthoringGUI.DrawVariableAction(route,settings);
            }
        }
        static string KeyField(string label,string value,AppProjectSettings settings)
        {
            GUILayout.Label(label);value=GUILayout.TextField(value??"",64);
            var keys=settings?.State;
            if(keys!=null&&keys.Count>0)
            {
                int index=keys.FindIndex(v=>v.Key==value)+1;
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("‹",GUILayout.Width(28)))index=(index+keys.Count)%(keys.Count+1);
                GUILayout.Label(index==0?"Custom key":keys[index-1].Key);
                if(GUILayout.Button("›",GUILayout.Width(28)))index=(index+1)%(keys.Count+1);
                GUILayout.EndHorizontal();
                if(index>0&&value!=keys[index-1].Key){value=keys[index-1].Key;GUI.changed=true;}
            }
            return value;
        }
    }
    public sealed class AppGraphNode
    {
        public string Id,Name;
        public AppScreenRole Role;
        public List<AppGraphLink> Links=new List<AppGraphLink>();
    }
    public sealed class AppGraphLink
    {
        public string Name;
        public AppNavigation Route;
    }
    public static class AppNavigationGraph
    {
        public static void Draw(List<AppGraphNode> nodes,string startup,string selected,Action<string> select,float width)
        {
            int cols=Mathf.Max(1,Mathf.FloorToInt(width/165f));
            float nodeWidth=Mathf.Max(130,width/cols-20);
            var area=GUILayoutUtility.GetRect(width,Mathf.Max(95,Mathf.CeilToInt(nodes.Count/(float)cols)*100),GUILayout.ExpandWidth(false));
            var rects=new Dictionary<string,Rect>(StringComparer.Ordinal);
            for(int i=0;i<nodes.Count;i++)rects[nodes[i].Id]=new Rect(area.x+(i%cols)*(nodeWidth+20)+5,area.y+(i/cols)*100+7,nodeWidth,54);
            if(Event.current.type==EventType.Repaint)
            {
                int edges=0;
                foreach(var node in nodes)foreach(var link in node.Links)
                {
                    var route=link.Route;string target=route.Action==AppNavigationAction.GoHome?startup:route.TargetScreenId;
                    if((!AppRouteRules.HasTarget(route.Action)&&route.Action!=AppNavigationAction.GoHome)||target==node.Id||!rects.TryGetValue(target??"",out var to)||edges++>=256)continue;
                    var from=rects[node.Id];Vector2 a=from.center,b=to.center,delta=b-a;
                    if(Mathf.Abs(delta.x)>Mathf.Abs(delta.y)){a.x+=Mathf.Sign(delta.x)*from.width*.5f;b.x-=Mathf.Sign(delta.x)*to.width*.5f;}
                    else{a.y+=Mathf.Sign(delta.y)*from.height*.5f;b.y-=Mathf.Sign(delta.y)*to.height*.5f;}
                    Color c=route.Condition==AppCondition.Always?new Color(.26f,.73f,1):new Color(1,.72f,.25f);
                    Line(a,b,c);var d=(b-a).normalized;var normal=new Vector2(-d.y,d.x);
                    Line(b,b-d*8+normal*4,c);Line(b,b-d*8-normal*4,c);
                }
            }
            foreach(var node in nodes)
            {
                var old=GUI.color;
                if(node.Id==selected)GUI.color=new Color(.6f,.85f,1);
                else if((node.Role==AppScreenRole.Modal||node.Role==AppScreenRole.Popup))GUI.color=new Color(.95f,.75f,1);
                else if(node.Role==AppScreenRole.NavigationBar)GUI.color=new Color(.7f,1,.75f);
                if(GUI.Button(rects[node.Id],(node.Id==startup?"[Start] ":"")+node.Name+"\n"+node.Role))select(node.Id);
                GUI.color=old;
            }
            GUILayout.Label("Blue: direct route · Gold: conditional route");
            var active=nodes.Find(n=>n.Id==selected);
            if(active==null)return;
            GUILayout.Label("Actions from "+active.Name);
            if(active.Links.Count==0)GUILayout.Label("No actions configured.");
            foreach(var link in active.Links)
            {
                var route=link.Route;var target=nodes.Find(n=>n.Id==route.TargetScreenId);
                string description=route.Action.ToString();
                if(AppRouteRules.HasTarget(route.Action))description+=" → "+(target?.Name??"Missing target");
                if(route.Action==AppNavigationAction.SetState)description+=" "+route.StateKey+" = "+route.StateValue;
                if(route.Action==AppNavigationAction.CustomScript)description+=" "+ScriptActionArguments.SavedSignature(route);
                if(route.Condition!=AppCondition.Always)description+=" (if "+route.ConditionKey+" "+route.Condition+")";
                GUILayout.Label(link.Name+": "+description);
            }
        }
        static void Line(Vector2 a,Vector2 b,Color color)
        {
            var old=GUI.matrix;var tint=GUI.color;
            try{GUI.color=color;var d=b-a;GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);GUI.DrawTexture(new Rect(a.x,a.y,d.magnitude,2),Texture2D.whiteTexture);}
            finally{GUI.matrix=old;GUI.color=tint;}
        }
    }
}
