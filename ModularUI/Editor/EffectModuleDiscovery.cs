using System;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    [InitializeOnLoad]
    static class EffectModuleDiscovery
    {
        static EffectModuleDiscovery()
        {
            foreach(var type in TypeCache.GetTypesDerivedFrom<SpriteEffectModule>())
            {
                if(type.IsAbstract||type.ContainsGenericParameters||type.GetConstructor(Type.EmptyTypes)==null||!type.IsSerializable)continue;
                var selected=type;
                try{SpriteEffectRegistry.Register(()=> (SpriteEffectModule)Activator.CreateInstance(selected));}
                catch(Exception e){Debug.LogWarning("Effect module registration failed for "+selected.FullName+": "+e.Message);}
            }
        }
    }
}
