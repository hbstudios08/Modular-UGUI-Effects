using System;
using System.Globalization;
using System.Collections.Generic;

namespace ModularUIEffects
{
    public enum AppVariableType { String, Integer, Float, Boolean }
    public enum AppVariableOperation { Set, Add, Subtract, Multiply, Toggle, Reset }
    public enum AppBindingProperty { Text, Value, Visible, Interactable }
    public enum AppBindingMode { Read, Write, TwoWay }

    [Serializable]
    public sealed class AppDataBinding
    {
        public string Key="";
        public AppBindingProperty Property;
        public AppBindingMode Mode;
        public AppDataBinding Copy()=>(AppDataBinding)MemberwiseClone();
        public static List<AppDataBinding> CopyList(List<AppDataBinding> source)=>source==null?new List<AppDataBinding>():source.ConvertAll(b=>b?.Copy());
        public static bool Supports(ScreenElementKind kind,AppBindingProperty property)
        {
            switch(property)
            {
                case AppBindingProperty.Text:return kind==ScreenElementKind.Label||kind==ScreenElementKind.Title||kind==ScreenElementKind.Button;
                case AppBindingProperty.Value:return kind==ScreenElementKind.Input||kind==ScreenElementKind.Password||kind==ScreenElementKind.Toggle||kind==ScreenElementKind.Slider||kind==ScreenElementKind.ProgressBar||kind==ScreenElementKind.Dropdown;
                case AppBindingProperty.Visible:return kind!=ScreenElementKind.Background;
                case AppBindingProperty.Interactable:return kind==ScreenElementKind.Button||kind==ScreenElementKind.Image||kind==ScreenElementKind.Input||kind==ScreenElementKind.Password||kind==ScreenElementKind.Toggle||kind==ScreenElementKind.Slider||kind==ScreenElementKind.Dropdown;
                default:return false;
            }
        }
        public static bool CanWrite(ScreenElementKind kind,AppBindingProperty property)=>property==AppBindingProperty.Value&&kind!=ScreenElementKind.ProgressBar&&Supports(kind,property);
        public static bool Compatible(ScreenElementKind kind,AppBindingProperty property,AppVariableType type)
        {
            if(!Supports(kind,property))return false;
            if(property==AppBindingProperty.Visible||property==AppBindingProperty.Interactable)return type==AppVariableType.Boolean;
            if(property==AppBindingProperty.Text)return true;
            if(kind==ScreenElementKind.Toggle)return type==AppVariableType.Boolean;
            if(kind==ScreenElementKind.Dropdown)return type==AppVariableType.Integer;
            if(kind==ScreenElementKind.Slider||kind==ScreenElementKind.ProgressBar)return type==AppVariableType.Integer||type==AppVariableType.Float;
            return true;
        }
        public static void Validate(List<AppDataBinding> bindings,ScreenElementKind kind,AppProjectSettings settings,string name)
        {
            if(bindings==null)return;
            var used=new HashSet<AppBindingProperty>();
            foreach(var b in bindings)
            {
                var variable=settings.FindVariable(b?.Key);
                if(b==null||variable==null||!used.Add(b.Property)||!Enum.IsDefined(typeof(AppBindingMode),b.Mode)||
                    !Compatible(kind,b.Property,variable.Type)||(b.Mode!=AppBindingMode.Read&&!CanWrite(kind,b.Property))||
                    (kind==ScreenElementKind.Password&&variable.Persistent))
                    throw new ArgumentException("Invalid data binding on "+name+". Check the variable, property and mode in Data. Password inputs cannot bind to persistent variables.");
            }
        }
    }

    public static class AppVariableValue
    {
        static readonly CultureInfo Culture=CultureInfo.InvariantCulture;
        public static string Default(AppVariableType type)=>type==AppVariableType.String?"":type==AppVariableType.Boolean?"false":"0";
        public static bool Normalize(AppVariableType type,string input,out string value)
        {
            value=input??"";
            if(value.Length>1024)return false;
            switch(type)
            {
                case AppVariableType.String:return true;
                case AppVariableType.Integer:
                    if(!int.TryParse(value,NumberStyles.Integer,Culture,out int integer))return false;
                    value=integer.ToString(Culture);return true;
                case AppVariableType.Float:
                    if(!float.TryParse(value,NumberStyles.Float,Culture,out float number)||float.IsNaN(number)||float.IsInfinity(number))return false;
                    value=number.ToString("R",Culture);return true;
                case AppVariableType.Boolean:
                    if(!bool.TryParse(value,out bool boolean))return false;
                    value=boolean?"true":"false";return true;
                default:return false;
            }
        }
        public static bool Apply(AppStateEntry variable,string current,AppVariableOperation operation,string operand,out string result)
        {
            result=current;
            if(variable==null)return false;
            if(operation==AppVariableOperation.Set)return Normalize(variable.Type,operand,out result);
            if(operation==AppVariableOperation.Reset)return Normalize(variable.Type,variable.Value,out result);
            if(operation==AppVariableOperation.Toggle&&variable.Type==AppVariableType.Boolean&&bool.TryParse(current,out bool b)){result=b?"false":"true";return true;}
            if(operation!=AppVariableOperation.Add&&operation!=AppVariableOperation.Subtract&&operation!=AppVariableOperation.Multiply)return false;
            if(variable.Type==AppVariableType.Integer)
            {
                if(!int.TryParse(current,NumberStyles.Integer,Culture,out int a)||!int.TryParse(operand,NumberStyles.Integer,Culture,out int n))return false;
                long total=operation==AppVariableOperation.Add?(long)a+n:operation==AppVariableOperation.Subtract?(long)a-n:(long)a*n;
                if(total<int.MinValue||total>int.MaxValue)return false;
                result=total.ToString(Culture);return true;
            }
            if(variable.Type==AppVariableType.Float)
            {
                if(!Normalize(variable.Type,current,out var c)||!Normalize(variable.Type,operand,out var d))return false;
                float a=float.Parse(c,Culture),n=float.Parse(d,Culture);
                float total=operation==AppVariableOperation.Add?a+n:operation==AppVariableOperation.Subtract?a-n:a*n;
                if(float.IsNaN(total)||float.IsInfinity(total))return false;
                result=total.ToString("R",Culture);return true;
            }
            return false;
        }
    }
}
