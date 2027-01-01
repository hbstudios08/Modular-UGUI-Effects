using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed class AppDataAuthoringGUI
    {
        string newKey="",newValue="",removeKey;
        AppVariableType newType;
        bool newPersistent;
        static readonly AppVariableType[] Types=(AppVariableType[])Enum.GetValues(typeof(AppVariableType));

        static T Choose<T>(string label,T current,IList<T> options)
        {
            if(options.Count==0)return current;
            int i=options.IndexOf(current);
            GUILayout.Label(label);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("‹",GUILayout.Width(28)))i=i<0?options.Count-1:(i+options.Count-1)%options.Count;
            GUILayout.Label(i<0?"Choose":options[i].ToString());
            if(GUILayout.Button("›",GUILayout.Width(28)))i=(i+1)%options.Count;
            GUILayout.EndHorizontal();
            var selected=i<0?current:options[i];
            if(!EqualityComparer<T>.Default.Equals(selected,current))GUI.changed=true;
            return selected;
        }
        static string DefaultField(AppVariableType type,string value)
        {
            GUILayout.Label("Default value");
            if(type==AppVariableType.Boolean)
                return GUILayout.Toggle(bool.TryParse(value,out bool on)&&on,"True")?"true":"false";
            return GUILayout.TextField(value??"",1024);
        }
        public void DrawVariables(AppProjectSettings settings)
        {
            if(settings.State==null)settings.State=new List<AppStateEntry>();
            GUILayout.Label("Variables");
            GUILayout.Label("Global values. Save on device is optional.");
            int remove=-1;
            for(int i=0;i<settings.State.Count;i++)
            {
                var v=settings.State[i];
                if(v==null){if(GUILayout.Button("Remove invalid entry"))remove=i;continue;}
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label(v.Key);
                var type=Choose("Type",v.Type,Types);
                if(type!=v.Type){v.Type=type;if(!AppVariableValue.Normalize(type,v.Value,out _))v.Value=AppVariableValue.Default(type);}
                v.Value=DefaultField(v.Type,v.Value);
                if(!AppVariableValue.Normalize(v.Type,v.Value,out _))GUILayout.Label("Enter a valid "+v.Type+" value.");
                v.Persistent=GUILayout.Toggle(v.Persistent,"Save on device");
                if(removeKey==v.Key)
                {
                    GUILayout.Label("Remove? Bound controls must be reassigned.");
                    GUILayout.BeginHorizontal();
                    if(GUILayout.Button("Confirm")){remove=i;removeKey=null;}
                    if(GUILayout.Button("Cancel"))removeKey=null;
                    GUILayout.EndHorizontal();
                }
                else if(GUILayout.Button("Remove Variable"))removeKey=v.Key;
                GUILayout.EndVertical();
            }
            if(remove>=0)settings.State.RemoveAt(remove);
            GUILayout.Space(8);GUILayout.Label("Add Variable");
            GUILayout.Label("Name");newKey=GUILayout.TextField(newKey??"",64);
            var next=Choose("Type",newType,Types);
            if(next!=newType){newType=next;newValue=AppVariableValue.Default(next);}
            newValue=DefaultField(newType,newValue);
            newPersistent=GUILayout.Toggle(newPersistent,"Save on device");
            bool valid=AppProjectSettings.ValidKey(newKey)&&settings.FindVariable(newKey)==null&&AppVariableValue.Normalize(newType,newValue,out _);
            bool enabled=GUI.enabled;
            GUI.enabled=enabled&&valid&&settings.State.Count<128;
            if(GUILayout.Button("Add Variable",GUILayout.Height(28)))
            {
                settings.State.Add(new AppStateEntry{Key=newKey,Type=newType,Value=newValue,Persistent=newPersistent});
                newKey="";newValue=AppVariableValue.Default(newType);
            }
            GUI.enabled=enabled;
            if(!string.IsNullOrEmpty(newKey)&&!valid)GUILayout.Label("Use a unique name and valid default value.");
            if(settings.State.Count>=128)GUILayout.Label("Variable limit reached (128).");
            GUILayout.Label("Device storage is not encrypted. Do not save passwords or secrets.");
        }
        public static void DrawBindings(List<AppDataBinding> bindings,ScreenElementKind kind,AppProjectSettings settings)
        {
            GUILayout.Label("Data Bindings");
            GUILayout.Label("Read displays variables. Write collects input. Two Way does both.");
            if(settings==null||settings.State==null||settings.State.Count==0)
            {
                GUILayout.Label("Create a variable in Data first.");
                if(bindings.Count>0&&GUILayout.Button("Clear Bindings"))bindings.Clear();
                return;
            }
            int remove=-1;
            var properties=((AppBindingProperty[])Enum.GetValues(typeof(AppBindingProperty))).Where(p=>AppDataBinding.Supports(kind,p)).ToList();
            for(int i=0;i<bindings.Count;i++)
            {
                var b=bindings[i];
                if(b==null){if(GUILayout.Button("Remove invalid binding"))remove=i;continue;}
                GUILayout.BeginVertical(GUI.skin.box);
                var available=properties.Where(p=>p==b.Property||!bindings.Exists(x=>x!=null&&x!=b&&x.Property==p)).ToList();
                var selected=Choose("Property",b.Property,available);
                if(selected!=b.Property){b.Property=selected;b.Mode=AppBindingMode.Read;b.Key="";}
                var keys=settings.State.Where(v=>v!=null&&AppDataBinding.Compatible(kind,b.Property,v.Type)&&!(kind==ScreenElementKind.Password&&v.Persistent)).Select(v=>v.Key).ToList();
                b.Key=Choose("Variable",b.Key,keys);
                if(keys.Count==0||!keys.Contains(b.Key))GUILayout.Label("Select a compatible variable.");
                if(AppDataBinding.CanWrite(kind,b.Property))b.Mode=Choose("Mode",b.Mode,(AppBindingMode[])Enum.GetValues(typeof(AppBindingMode)));
                else b.Mode=AppBindingMode.Read;
                if(GUILayout.Button("Remove Binding"))remove=i;
                GUILayout.EndVertical();
            }
            if(remove>=0)bindings.RemoveAt(remove);
            var unused=properties.Where(p=>!bindings.Exists(x=>x!=null&&x.Property==p)).ToList();
            bool enabled=GUI.enabled;GUI.enabled=enabled&&unused.Count>0;
            if(GUILayout.Button("Add Binding"))
            {
                var property=unused[0];
                var compatible=settings.State.Find(v=>v!=null&&AppDataBinding.Compatible(kind,property,v.Type)&&!(kind==ScreenElementKind.Password&&v.Persistent));
                bindings.Add(new AppDataBinding{Property=property,Key=compatible?.Key??"",Mode=AppDataBinding.CanWrite(kind,property)?AppBindingMode.TwoWay:AppBindingMode.Read});
            }
            GUI.enabled=enabled;
        }
        public static void DrawVariableAction(AppNavigation route,AppProjectSettings settings)
        {
            var variable=settings?.FindVariable(route.StateKey);
            var operations=new List<AppVariableOperation>{AppVariableOperation.Set};
            if(variable!=null)
            {
                if(variable.Type==AppVariableType.Integer||variable.Type==AppVariableType.Float)
                    operations.AddRange(new[]{AppVariableOperation.Add,AppVariableOperation.Subtract,AppVariableOperation.Multiply});
                if(variable.Type==AppVariableType.Boolean)operations.Add(AppVariableOperation.Toggle);
                operations.Add(AppVariableOperation.Reset);
            }
            if(!operations.Contains(route.StateOperation))route.StateOperation=AppVariableOperation.Set;
            route.StateOperation=Choose("Operation",route.StateOperation,operations);
            if(route.StateOperation!=AppVariableOperation.Reset&&route.StateOperation!=AppVariableOperation.Toggle)
            {
                GUILayout.Label("Value");
                if(variable!=null&&variable.Type==AppVariableType.Boolean)
                    route.StateValue=GUILayout.Toggle(bool.TryParse(route.StateValue,out bool on)&&on,"True")?"true":"false";
                else route.StateValue=GUILayout.TextField(route.StateValue??"",1024);
            }
        }
    }
}
