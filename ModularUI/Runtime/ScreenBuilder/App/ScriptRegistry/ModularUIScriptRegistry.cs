using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ModularUIEffects
{
    [DisallowMultipleComponent]
    [AddComponentMenu("UI/Modular UI Script Registry")]
    public sealed class ModularUIScriptRegistry : MonoBehaviour
    {
        public List<MonoBehaviour> Scripts=new List<MonoBehaviour>();
        static readonly HashSet<ModularUIScriptRegistry> active=new HashSet<ModularUIScriptRegistry>();
        readonly Dictionary<string,RegisteredScript> registered=new Dictionary<string,RegisteredScript>(StringComparer.Ordinal);
        bool initialized;
        sealed class RegisteredScript
        {
            public MonoBehaviour Target;
            public readonly Dictionary<string,RegisteredMethod> Methods=new Dictionary<string,RegisteredMethod>(StringComparer.Ordinal);
        }
        sealed class RegisteredMethod
        {
            public MethodInfo Method;
            public ParameterInfo[] Parameters;
            public Action NoArguments;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetActive()=>active.Clear();

        void OnEnable()
        {
            active.Add(this);
            if(Application.isPlaying)Refresh();
        }
        void OnDisable()
        {
            active.Remove(this);
            registered.Clear();initialized=false;
        }
        public static ModularUIScriptRegistry FindActive(out string message)
        {
            ModularUIScriptRegistry result=null;
            if(Application.isPlaying)
            {
                foreach(var registry in active)
                {
                    if(!registry||!registry.isActiveAndEnabled)continue;
                    if(result&&result!=registry){message="Multiple active Script Registries. Disable the extra registry or assign one on the App Controller.";return null;}
                    result=registry;
                }
            }
            if(!Application.isPlaying||!result)
            {
                foreach(var registry in Resources.FindObjectsOfTypeAll<ModularUIScriptRegistry>())
                {
                    if(!registry||!registry.isActiveAndEnabled||!registry.gameObject.scene.IsValid()||!registry.gameObject.scene.isLoaded)continue;
                    if(result&&result!=registry){message="Multiple active Script Registries. Keep one active registry.";return null;}
                    result=registry;
                }
                if(Application.isPlaying&&result)active.Add(result);
            }
            message=result?"":"Add an active Modular UI Script Registry to your scene and assign existing components.";
            return result;
        }
        public List<MonoBehaviour> UniqueScripts(out string warning)
        {
            var result=new List<MonoBehaviour>();
            var byType=new Dictionary<string,MonoBehaviour>(StringComparer.Ordinal);
            var duplicates=new HashSet<string>(StringComparer.Ordinal);
            if(Scripts!=null)foreach(var target in Scripts)
            {
                if(!target||target==this||!target.gameObject.scene.IsValid()||!target.gameObject.scene.isLoaded)continue;
                var id=ScriptMethodResolver.ScriptId(target.GetType());
                if(byType.TryGetValue(id,out var previous))
                {
                    if(previous!=target)duplicates.Add(id);
                }
                else byType.Add(id,target);
            }
            foreach(var pair in byType)
                if(!duplicates.Contains(pair.Key)&&ScriptMethodResolver.Methods(pair.Value.GetType()).Length>0)result.Add(pair.Value);
            result.Sort((a,b)=>string.CompareOrdinal(ScriptMethodResolver.ScriptId(a.GetType()),ScriptMethodResolver.ScriptId(b.GetType())));
            warning=duplicates.Count==0?"":"Multiple instances of the same script type registered. Those types are excluded until only one instance remains.";
            return result;
        }
        public void Refresh()
        {
            registered.Clear();
            var scripts=UniqueScripts(out var warning);
            foreach(var target in scripts)
            {
                var entry=new RegisteredScript{Target=target};
                foreach(var method in ScriptMethodResolver.Methods(target.GetType()))
                {
                    try
                    {
                        var parameters=method.GetParameters();
                        var binding=new RegisteredMethod{Method=method,Parameters=parameters};
                        if(parameters.Length==0)binding.NoArguments=Delegate.CreateDelegate(typeof(Action),target,method,false) as Action;
                        entry.Methods.Add(ScriptActionArguments.Signature(method),binding);
                    }
                    catch(Exception ex){Debug.LogWarning("Could not bind "+target.GetType().Name+"."+method.Name+": "+ex.Message,this);}
                }
                registered.Add(ScriptMethodResolver.ScriptId(target.GetType()),entry);
            }
            initialized=true;
            if(!string.IsNullOrEmpty(warning))Debug.LogWarning(warning,this);
        }
        public bool TryInvoke(string scriptId,string method)=>TryInvoke(scriptId,method,method+"()",Array.Empty<string>());
        public bool TryInvoke(string scriptId,string method,string signature,IReadOnlyList<string> values)
        {
            if(!Application.isPlaying||!isActiveAndEnabled||!ScriptMethodResolver.ValidReference(scriptId,method)||
                string.IsNullOrEmpty(signature)||signature.Length>256||(values?.Count??0)>ScriptActionArguments.MaxParameters)return false;
            if(!initialized)Refresh();
            if(!registered.TryGetValue(scriptId,out var entry)||!entry.Target||!entry.Target.gameObject.activeInHierarchy||
                !entry.Methods.TryGetValue(signature,out var binding)||binding.Method.Name!=method)
            {
                Debug.LogWarning("Registered script action unavailable: "+scriptId+" / "+method,this);
                return false;
            }
            // Ensure a removed or replaced component cannot be invoked through a stale cache.
            if(Scripts==null||!Scripts.Contains(entry.Target))return false;
            foreach(var target in Scripts)
                if(target&&target!=entry.Target&&target.GetType()==entry.Target.GetType())return false;
            if((values?.Count??0)!=binding.Parameters.Length)
            {Debug.LogWarning("Wrong number of arguments for "+signature,this);return false;}
            try
            {
                if(binding.NoArguments!=null){binding.NoArguments();return true;}
                var arguments=new object[binding.Parameters.Length];
                for(int i=0;i<arguments.Length;i++)
                {
                    if(!ScriptActionArguments.TryBox(binding.Parameters[i].ParameterType,values[i],out arguments[i]))
                    {Debug.LogWarning("Invalid argument "+binding.Parameters[i].Name+" for "+signature,this);return false;}
                }
                binding.Method.Invoke(entry.Target,arguments);
                return true;
            }
            catch(TargetInvocationException ex){Debug.LogException(ex.InnerException??ex,entry.Target);return false;}
            catch(Exception ex){Debug.LogException(ex,entry.Target);return false;}
        }
    }
}
