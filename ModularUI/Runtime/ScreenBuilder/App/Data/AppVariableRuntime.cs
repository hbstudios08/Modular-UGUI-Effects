using System;
using System.Globalization;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class ModularUIAppController
    {
        public bool EnableVariablePersistence=true;
        bool variableStorageDirty;
        string VariableStorageKey(string key)=>"ModularUI.AppVariable."+project.Id.Length+"."+project.Id+"."+key;
        void LoadVariables(AppProjectSettings settings)
        {
            state.Clear();
            foreach(var variable in settings.State)
            {
                AppVariableValue.Normalize(variable.Type,variable.Value,out var value);
                if(EnableVariablePersistence&&variable.Persistent&&PlayerPrefs.HasKey(VariableStorageKey(variable.Key)))
                {
                    string saved=PlayerPrefs.GetString(VariableStorageKey(variable.Key));
                    if(AppVariableValue.Normalize(variable.Type,saved,out var valid))value=valid;
                }
                state.Add(variable.Key,value);
            }
        }
        void StoreVariable(AppStateEntry variable,string value)
        {
            if(!EnableVariablePersistence||variable==null||!variable.Persistent)return;
            PlayerPrefs.SetString(VariableStorageKey(variable.Key),value);
            variableStorageDirty=true;
        }
        public void FlushVariables()
        {
            if(variableStorageDirty){PlayerPrefs.Save();variableStorageDirty=false;}
        }
        void OnApplicationPause(bool paused){if(paused)FlushVariables();}
        public bool SetVariable<T>(string key,T value)=>SetState(key,Convert.ToString(value,CultureInfo.InvariantCulture));
        public T GetVariable<T>(string key,T fallback=default(T))
        {
            if(!TryGetState(key,out var value))return fallback;
            try{return (T)Convert.ChangeType(value,typeof(T),CultureInfo.InvariantCulture);}
            catch(FormatException){return fallback;}
            catch(InvalidCastException){return fallback;}
            catch(OverflowException){return fallback;}
        }
        public bool ModifyVariable(string key,AppVariableOperation operation,string operand="")
        {
            if(project==null)return false;
            if(operation==AppVariableOperation.Set)return SetState(key,operand);
            var variable=project.Settings.FindVariable(key);
            if(variable==null||!TryGetState(key,out var old)||!AppVariableValue.Apply(variable,old,operation,operand,out var value))return false;
            return SetState(key,value);
        }
        public bool ResetVariable(string key)=>ModifyVariable(key,AppVariableOperation.Reset);
    }
}
