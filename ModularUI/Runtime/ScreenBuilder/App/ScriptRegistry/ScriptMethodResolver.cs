using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ModularUIEffects
{
    public static class ScriptMethodResolver
    {
        static readonly Dictionary<Type,MethodInfo[]> cache=new Dictionary<Type,MethodInfo[]>();
        static readonly HashSet<string> callbacks=new HashSet<string>(StringComparer.Ordinal)
        {
            "Awake","Start","Update","FixedUpdate","LateUpdate","Reset","OnEnable","OnDisable","OnDestroy",
            "OnValidate","OnGUI","OnApplicationQuit","OnTransformChildrenChanged","OnTransformParentChanged",
            "OnBeforeTransformParentChanged","OnRectTransformDimensionsChange","OnCanvasGroupChanged",
            "OnDidApplyAnimationProperties","OnBecameVisible","OnBecameInvisible","OnDrawGizmos",
            "OnDrawGizmosSelected","OnPreCull","OnPreRender","OnPostRender","OnRenderObject","OnWillRenderObject",
            "OnParticleSystemStopped","OnConnectedToServer","OnDisconnectedFromServer","OnServerInitialized",
            "OnMouseDown","OnMouseUp","OnMouseUpAsButton","OnMouseEnter","OnMouseExit","OnMouseOver","OnMouseDrag",
            "OnControllerColliderHit","OnAnimatorMove","OnAnimatorIK","OnAudioFilterRead","OnCollisionEnter",
            "OnCollisionStay","OnCollisionExit","OnCollisionEnter2D","OnCollisionStay2D","OnCollisionExit2D",
            "OnTriggerEnter","OnTriggerStay","OnTriggerExit","OnTriggerEnter2D","OnTriggerStay2D","OnTriggerExit2D",
            "OnApplicationFocus","OnApplicationPause","OnJointBreak","OnJointBreak2D","OnParticleCollision",
            "OnParticleTrigger","OnBeforeSerialize","OnAfterDeserialize","OnCanvasHierarchyChanged","OnParticleUpdateJobScheduled"
        };
        public static string ScriptId(Type type)=>type.Assembly.GetName().Name+":"+type.FullName;
        public static bool Eligible(MethodInfo method)
        {
            if(method==null||!method.IsPublic||method.IsStatic||method.IsAbstract||method.IsGenericMethod||
                method.ContainsGenericParameters||method.IsSpecialName||method.ReturnType!=typeof(void)||
                (method.CallingConvention&CallingConventions.VarArgs)!=0||callbacks.Contains(method.Name)||method.Name.Length>128)return false;
            var parameters=method.GetParameters();
            if(parameters.Length>ScriptActionArguments.MaxParameters)return false;
            foreach(var parameter in parameters)
                if(parameter.IsOut||parameter.ParameterType.IsByRef||!ScriptActionArguments.TryType(parameter.ParameterType,out _))return false;
            return true;
        }
        public static MethodInfo[] Methods(Type type)
        {
            if(type==null||!typeof(MonoBehaviour).IsAssignableFrom(type)||type.IsGenericType||type==typeof(ModularUIScriptRegistry))
                return Array.Empty<MethodInfo>();
            if(!cache.TryGetValue(type,out var methods))
            {
                var list=new List<MethodInfo>();
                foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly))
                    if(Eligible(method))list.Add(method);
                list.Sort((a,b)=>string.CompareOrdinal(ScriptActionArguments.Signature(a),ScriptActionArguments.Signature(b)));
                cache[type]=methods=list.ToArray();
            }
            return methods;
        }
        internal static bool ValidReference(string scriptId,string method)=>!string.IsNullOrWhiteSpace(scriptId)&&scriptId.Length<=512&&
            !string.IsNullOrWhiteSpace(method)&&method.Length<=128;
    }
}
