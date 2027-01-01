using System;
using System.Collections.Generic;

namespace ModularUIEffects
{
    public static class AppVariableRoutes
    {
        public static void Validate(AppNavigation route,AppProjectSettings settings,string name)
        {
            if(route==null)return;
            if(route.Action==AppNavigationAction.CustomScript){ScriptActionArguments.Validate(route,settings,name);return;}
            if(route.Action!=AppNavigationAction.SetState)return;
            var variable=settings.FindVariable(route.StateKey);
            if(variable==null&&route.StateOperation==AppVariableOperation.Set)return;
            if(variable==null||!AppVariableValue.Normalize(variable.Type,variable.Value,out var initial)||
                !AppVariableValue.Apply(variable,initial,route.StateOperation,route.StateValue,out _))
                throw new ArgumentException("Invalid variable action on "+name+". Select a compatible variable and value.");
        }
        public static bool Matches(AppNavigation route,AppProjectSettings settings,IDictionary<string,string> state)
        {
            if(route.Condition==AppCondition.Equals||route.Condition==AppCondition.NotEquals)
            {
                var variable=settings.FindVariable(route.ConditionKey);
                if(variable!=null)
                {
                    if(!AppVariableValue.Normalize(variable.Type,route.ConditionValue,out var normalized))return false;
                    var comparison=route.Copy();comparison.ConditionValue=normalized;
                    return AppRouteRules.Matches(comparison,state);
                }
            }
            return AppRouteRules.Matches(route,state);
        }
    }
}
