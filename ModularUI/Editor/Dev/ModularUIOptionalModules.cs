using System.Reflection;
using UnityEngine;

namespace ModularUIEffects
{
    // Core cannot have hard references to optional editor types.
    internal static class ModularUIOptionalModules
    {
        static System.Type Find(string name)=>typeof(ModularUIOptionalModules).Assembly.GetType(name);
        internal static bool Has(string name)=>Find(name)!=null;
        internal static void Validate(string name)
        {
            var method=Find(name)?.GetMethod("Validate",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic,null,System.Type.EmptyTypes,null);
            if(method==null){Debug.LogWarning("Optional ModularUI validation module is not installed.");return;}
            try{method.Invoke(null,null);}
            catch(TargetInvocationException ex){Debug.LogException(ex.InnerException??ex);}
        }
    }
}
