using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed class ScriptActionChoice
    {
        public string Id,Label;
        public MethodInfo[] Methods;
    }

    public static class ScriptActionAuthoringGUI
    {
        public static List<ScriptActionChoice> Choices(ModularUIScriptRegistry registry,out string warning)
        {
            var choices=new List<ScriptActionChoice>();
            warning="";
            if(!registry)return choices;
            foreach(var script in registry.UniqueScripts(out warning))
            {
                var type=script.GetType();
                choices.Add(new ScriptActionChoice
                {
                    Id=ScriptMethodResolver.ScriptId(type),
                    Label=type.Name+" ("+script.gameObject.name+")",
                    Methods=ScriptMethodResolver.Methods(type)
                });
            }
            return choices;
        }
        static int Select(string label,int index,string[] labels)
        {
            GUILayout.Label(label);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("‹",GUILayout.Width(28)))index=(index+labels.Length-1)%labels.Length;
            GUILayout.Label(labels[index]);
            if(GUILayout.Button("›",GUILayout.Width(28)))index=(index+1)%labels.Length;
            GUILayout.EndHorizontal();
            return index;
        }
        public static string MissingLabel(string placeholder,string value)=>string.IsNullOrEmpty(value)?placeholder:"Unavailable: "+value;
        public static int MethodIndex(MethodInfo[] methods,AppNavigation route)=>
            Array.FindIndex(methods,m=>ScriptActionArguments.Signature(m)==ScriptActionArguments.SavedSignature(route))+1;
        public static string[] MethodLabels(MethodInfo[] methods,AppNavigation route,int index)
        {
            var labels=new List<string>{MissingLabel("Choose method",index==0&&!string.IsNullOrEmpty(route.ScriptMethod)?ScriptActionArguments.SavedSignature(route):"")};
            foreach(var m in methods)labels.Add(ScriptActionArguments.Label(m));
            return labels.ToArray();
        }
        public static void DrawArguments(AppNavigation route,MethodInfo method,AppProjectSettings settings,Func<string,int,string[],int> select)
        {
            var parameters=method.GetParameters();
            if(parameters.Length==0)return;
            var args=route.ScriptArguments;
            bool correct=args!=null&&args.Count==parameters.Length;
            if(correct)for(int i=0;i<parameters.Length;i++)
            {
                ScriptActionArguments.TryType(parameters[i].ParameterType,out var type);
                if(args[i]==null||args[i].Type!=type){correct=false;break;}
            }
            if(!correct)
            {
                GUILayout.Label("Parameters have changed.");
                if(GUILayout.Button("Reset Parameters"))ScriptActionArguments.SelectMethod(route,method);
                return;
            }
            GUILayout.Space(5);
            GUILayout.Label("Method Parameters");
            for(int i=0;i<parameters.Length;i++)
            {
                var arg=args[i];
                GUILayout.Label(ScriptActionArguments.TypeName(arg.Type)+" "+parameters[i].Name);
                arg.Source=(ScriptArgumentSource)select("Source",arg.Source==ScriptArgumentSource.Variable?1:0,new[]{"Value","Variable"});
                if(arg.Source==ScriptArgumentSource.Value)
                {
                    if(arg.Type==AppVariableType.Boolean)
                        arg.Value=GUILayout.Toggle(bool.TryParse(arg.Value,out var flag)&&flag,"Value")?"true":"false";
                    else arg.Value=GUILayout.TextField(arg.Value??"",1024);
                    if(!AppVariableValue.Normalize(arg.Type,arg.Value,out _))GUILayout.Label("Enter a valid "+ScriptActionArguments.TypeName(arg.Type)+".");
                }
                else
                {
                    var keys=new List<string>();
                    if(settings?.State!=null)foreach(var v in settings.State)
                        if(v!=null&&v.Type==arg.Type&&AppProjectSettings.ValidKey(v.Key))keys.Add(v.Key);
                    int index=keys.IndexOf(arg.VariableKey)+1;
                    var labels=new List<string>{MissingLabel("Choose variable",index==0?arg.VariableKey:"")};
                    labels.AddRange(keys);
                    int next=select("Variable",index,labels.ToArray());
                    if(index!=next)arg.VariableKey=next==0?"":keys[next-1];
                    if(keys.Count==0)GUILayout.Label("Create a matching app variable first.");
                }
            }
            GUILayout.Label("Bind Input Value to a variable using Write or TwoWay.");
        }
        public static void DrawRuntime(AppNavigation route,AppProjectSettings settings)
        {
            var registry=ModularUIScriptRegistry.FindActive(out var reason);
            if(!registry)
            {
                GUILayout.Label(reason);
                if(!string.IsNullOrEmpty(route.ScriptMethod))GUILayout.Label("Saved method: "+ScriptActionArguments.SavedSignature(route));
                return;
            }
            var options=Choices(registry,out var warning);
            if(!string.IsNullOrEmpty(warning))GUILayout.Label(warning);
            if(options.Count==0){GUILayout.Label("No eligible registered methods.");return;}
            var names=new List<string>{MissingLabel("Choose script",options.Exists(o=>o.Id==route.ScriptTypeId)?"":route.ScriptTypeId)};
            names.AddRange(options.ConvertAll(o=>o.Label));
            int index=options.FindIndex(o=>o.Id==route.ScriptTypeId)+1;
            int next=Select("Script Instance",index,names.ToArray());
            if(next!=index){route.ScriptTypeId=next==0?"":options[next-1].Id;ScriptActionArguments.SelectMethod(route,null);}
            if(next>0)
            {
                var methods=options[next-1].Methods;
                int selected=MethodIndex(methods,route);
                int changed=Select("Public Method",selected,MethodLabels(methods,route,selected));
                if(changed!=selected)ScriptActionArguments.SelectMethod(route,changed==0?null:methods[changed-1]);
                if(changed>0)DrawArguments(route,methods[changed-1],settings,Select);
            }
            if(GUILayout.Button("Refresh Registered Methods"))registry.Refresh();
        }
    }
}
