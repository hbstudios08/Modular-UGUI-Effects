using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace ModularUIEffects
{
    public enum ScriptArgumentSource { Value, Variable }
    [Serializable]
    public sealed class AppScriptArgument
    {
        public AppVariableType Type;
        public ScriptArgumentSource Source;
        public string Value="",VariableKey="";
        public AppScriptArgument Copy()=>(AppScriptArgument)MemberwiseClone();
    }

    public static class ScriptActionArguments
    {
        public const int MaxParameters=8;
        public static bool TryType(Type type,out AppVariableType kind)
        {
            kind=AppVariableType.String;
            if(type==typeof(string))return true;
            if(type==typeof(int)){kind=AppVariableType.Integer;return true;}
            if(type==typeof(float)){kind=AppVariableType.Float;return true;}
            if(type==typeof(bool)){kind=AppVariableType.Boolean;return true;}
            return false;
        }
        public static string TypeName(AppVariableType kind)
        {
            switch(kind)
            {
                case AppVariableType.String:return "string";
                case AppVariableType.Integer:return "int";
                case AppVariableType.Float:return "float";
                case AppVariableType.Boolean:return "bool";
                default:return "?";
            }
        }
        public static string Signature(MethodInfo method)
        {
            return method.Name+"("+string.Join(",",Array.ConvertAll(method.GetParameters(),p=>TryType(p.ParameterType,out var t)?TypeName(t):"?"))+")";
        }
        public static string Label(MethodInfo method)
        {
            return method.Name+"("+string.Join(", ",Array.ConvertAll(method.GetParameters(),p=>(TryType(p.ParameterType,out var t)?TypeName(t):"?")+" "+p.Name))+")";
        }
        public static string SavedSignature(AppNavigation route)=>string.IsNullOrEmpty(route.ScriptSignature)?route.ScriptMethod+"()":route.ScriptSignature;
        public static void SelectMethod(AppNavigation route,MethodInfo method)
        {
            route.ScriptMethod=method?.Name??"";
            route.ScriptSignature=method==null?"":Signature(method);
            route.ScriptArguments=new List<AppScriptArgument>();
            if(method==null)return;
            foreach(var p in method.GetParameters())
            {
                if(!TryType(p.ParameterType,out var type))continue;
                string value=AppVariableValue.Default(type);
                if(p.HasDefaultValue&&p.DefaultValue!=null)
                {
                    string text=Convert.ToString(p.DefaultValue,CultureInfo.InvariantCulture);
                    if(AppVariableValue.Normalize(type,text,out var initial))value=initial;
                }
                route.ScriptArguments.Add(new AppScriptArgument{Type=type,Value=value});
            }
        }
        public static bool Valid(AppNavigation route)
        {
            if(!ScriptMethodResolver.ValidReference(route.ScriptTypeId,route.ScriptMethod))return false;
            var args=route.ScriptArguments;
            int count=args?.Count??0;
            if(count>MaxParameters||(route.ScriptSignature?.Length??0)>256)return false;
            if(string.IsNullOrEmpty(route.ScriptSignature))return count==0;
            var types=new List<string>(count);
            if(args!=null)foreach(var a in args)
            {
                if(a==null||!Enum.IsDefined(typeof(AppVariableType),a.Type)||!Enum.IsDefined(typeof(ScriptArgumentSource),a.Source)||
                    (a.Value?.Length??0)>1024||(a.VariableKey?.Length??0)>64)return false;
                if(a.Source==ScriptArgumentSource.Value&&!AppVariableValue.Normalize(a.Type,a.Value,out _))return false;
                if(a.Source==ScriptArgumentSource.Variable&&!AppProjectSettings.ValidKey(a.VariableKey))return false;
                types.Add(TypeName(a.Type));
            }
            return route.ScriptSignature==route.ScriptMethod+"("+string.Join(",",types)+")";
        }
        public static void Validate(AppNavigation route,AppProjectSettings settings,string name)
        {
            if(!Valid(route))throw new ArgumentException("Choose a registered script, method and valid parameter values for "+name+".");
            if(route.ScriptArguments==null)return;
            foreach(var a in route.ScriptArguments)
            {
                if(a.Source!=ScriptArgumentSource.Variable)continue;
                var variable=settings?.FindVariable(a.VariableKey);
                if(variable==null||variable.Type!=a.Type)throw new ArgumentException("Parameter variable is missing or has the wrong type on "+name+".");
            }
        }
        public static bool TryBox(Type type,string value,out object boxed)
        {
            boxed=null;
            if(!TryType(type,out var kind)||!AppVariableValue.Normalize(kind,value,out var normalized))return false;
            switch(kind)
            {
                case AppVariableType.String:boxed=normalized;return true;
                case AppVariableType.Integer:boxed=int.Parse(normalized,CultureInfo.InvariantCulture);return true;
                case AppVariableType.Float:boxed=float.Parse(normalized,CultureInfo.InvariantCulture);return true;
                case AppVariableType.Boolean:boxed=bool.Parse(normalized);return true;
                default:return false;
            }
        }
    }
}
