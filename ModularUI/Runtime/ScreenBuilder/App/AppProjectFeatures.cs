using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ModularUIEffects
{
    public enum AppGenerationMode { Dynamic, Static }
    public enum AppScreenRole { Screen, NavigationBar, Modal, Popup }
    public enum AppBarDock { Bottom, Top }
    public enum AppCondition { Always, Equals, NotEquals, Exists, Missing, GreaterThan, LessThan, GreaterOrEqual, LessOrEqual }
    [Serializable]
    public sealed class AppStateEntry
    {
        public string Key="",Value="";
        public AppVariableType Type;
        public bool Persistent;
        public AppStateEntry Copy()=>new AppStateEntry{Key=Key,Value=Value,Type=Type,Persistent=Persistent};
    }
    [Serializable]
    public sealed class AppProjectSettings
    {
        public AppGenerationMode GenerationMode;
        public AppBarDock BarDock=AppBarDock.Bottom;
        public float BarHeight=.12f;
        public float ModalDim=.55f;
        public bool CloseOnBackdrop=true;
        public ScreenBackgroundSettings Background=new ScreenBackgroundSettings{Mode=ScreenBackgroundMode.Transparent};
        public List<AppStateEntry> State=new List<AppStateEntry>();
        public AppProjectSettings Copy()=>JsonUtility.FromJson<AppProjectSettings>(JsonUtility.ToJson(this));
        public AppStateEntry FindVariable(string key)=>State?.Find(v=>v!=null&&v.Key==key);
        public static bool ValidKey(string key)=>!string.IsNullOrWhiteSpace(key)&&key.Length<=64&&key==key.Trim();
        public void Validate()
        {
            if(!Enum.IsDefined(typeof(AppGenerationMode),GenerationMode)||!Enum.IsDefined(typeof(AppBarDock),BarDock)||float.IsNaN(BarHeight)||BarHeight<.05f||BarHeight>.4f||
                float.IsNaN(ModalDim)||ModalDim<0||ModalDim>1||State==null||State.Count>128)throw new ArgumentException("Invalid app settings.");
            if(Background!=null&&(!Background.Valid||Background.Mode==ScreenBackgroundMode.SharedBackground))throw new ArgumentException("Invalid app background.");
            var keys=new HashSet<string>(StringComparer.Ordinal);
            foreach(var v in State)if(v==null||!ValidKey(v.Key)||!keys.Add(v.Key)||!AppVariableValue.Normalize(v.Type,v.Value,out _))throw new ArgumentException("Each app variable needs a unique non-empty key (max 64 characters) and a valid typed default (max 1024 characters).");
        }
        public Rect ContentRect(bool bar)=>!bar?new Rect(0,0,1,1):new Rect(0,BarDock==AppBarDock.Top?BarHeight:0,1,1-BarHeight);
        public static Rect BarButtonRect(int index,int count)
        {
            float gap=Mathf.Min(.015f,.3f/Mathf.Max(1,count-1)),width=(.92f-gap*(count-1))/Mathf.Max(1,count);
            return new Rect(.04f+index*(width+gap),.13f,width,.74f);
        }
        public Rect BarRect()=>new Rect(0,BarDock==AppBarDock.Top?0:1-BarHeight,1,BarHeight);
    }
    public static class AppRouteRules
    {
        public static bool HasTarget(AppNavigationAction action)=>action==AppNavigationAction.Navigate||action==AppNavigationAction.Replace||action==AppNavigationAction.OpenModal||action==AppNavigationAction.OpenPopup;
        public static bool ScreenTransition(AppNavigationAction action)=>action==AppNavigationAction.Navigate||action==AppNavigationAction.Replace||action==AppNavigationAction.Back||action==AppNavigationAction.GoHome;
        public static bool TargetAllowed(AppNavigationAction action,AppScreenRole role)=>action==AppNavigationAction.OpenModal?role==AppScreenRole.Modal:action==AppNavigationAction.OpenPopup?role==AppScreenRole.Popup:role==AppScreenRole.Screen;
        public static bool NeedsComparison(AppCondition condition)=>condition!=AppCondition.Always&&condition!=AppCondition.Exists&&condition!=AppCondition.Missing;
        public static bool IsNumeric(AppCondition condition)=>condition==AppCondition.GreaterThan||condition==AppCondition.LessThan||condition==AppCondition.GreaterOrEqual||condition==AppCondition.LessOrEqual;
        static bool Number(string value,out double number)=>double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out number)&&!double.IsNaN(number)&&!double.IsInfinity(number);
        public static bool ValidComparison(AppNavigation route)=>!IsNumeric(route.Condition)||Number(route.ConditionValue,out _);
        public static bool Matches(AppNavigation route,IDictionary<string,string> values)
        {
            if(route.Condition==AppCondition.Always)return true;
            bool exists=values.TryGetValue(route.ConditionKey??"",out var value);
            switch(route.Condition)
            {
                case AppCondition.Equals:return exists&&string.Equals(value,route.ConditionValue??"",StringComparison.Ordinal);
                case AppCondition.NotEquals:return exists&&!string.Equals(value,route.ConditionValue??"",StringComparison.Ordinal);
                case AppCondition.Exists:return exists;
                case AppCondition.Missing:return !exists;
                case AppCondition.GreaterThan:case AppCondition.LessThan:case AppCondition.GreaterOrEqual:case AppCondition.LessOrEqual:
                    if(!exists||!Number(value,out var left)||!Number(route.ConditionValue,out var right))return false;
                    return route.Condition==AppCondition.GreaterThan?left>right:route.Condition==AppCondition.LessThan?left<right:route.Condition==AppCondition.GreaterOrEqual?left>=right:left<=right;
                default:return false;
            }
        }
    }
}
