using System;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class ModularUIAppController
    {
        public ModularUIScriptRegistry ScriptRegistry;
        public bool AllowCustomScriptActions=true;

        bool FollowScriptAction(AppNavigation route)
        {
            if(!AllowCustomScriptActions)return false;
            var registry=ScriptRegistry;
            if(!registry)
            {
                registry=ModularUIScriptRegistry.FindActive(out var reason);
                if(!registry){Debug.LogWarning(reason,this);return false;}
            }
            try{ScriptActionArguments.Validate(route,project.Settings,route.ScriptMethod);}
            catch(ArgumentException ex){Debug.LogWarning(ex.Message,this);return false;}
            var values=new string[route.ScriptArguments?.Count??0];
            for(int i=0;i<values.Length;i++)
            {
                var argument=route.ScriptArguments[i];
                if(argument.Source==ScriptArgumentSource.Variable)
                {
                    if(!TryGetState(argument.VariableKey,out values[i]))
                    {Debug.LogWarning("Missing parameter variable: "+argument.VariableKey,this);return false;}
                }
                else values[i]=argument.Value;
            }
            return registry.TryInvoke(route.ScriptTypeId,route.ScriptMethod,ScriptActionArguments.SavedSignature(route),values);
        }
    }
}
