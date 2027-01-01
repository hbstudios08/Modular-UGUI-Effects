using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class ModularUIAppController
    {
        static readonly HashSet<ModularUIAppController> referenceApps=new HashSet<ModularUIAppController>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetReferenceApps()=>referenceApps.Clear();
        void RegisterReferences()=>referenceApps.Add(this);
        void UnregisterReferences()=>referenceApps.Remove(this);
        public bool ReferencesReady=>project!=null&&isActiveAndEnabled;
        public string ReferenceProjectId=>project?.Id;
        // Multiple instances: explicitly bind the desired controller instead of guessing.
        public static ModularUIAppController FindReferenceApp(string projectId)
        {
            ModularUIAppController found=null;
            foreach(var app in referenceApps)
                if(app&&app.ReferencesReady&&app.ReferenceProjectId==projectId)
                {if(found)return null;found=app;}
            return found;
        }
        public string ResolveScreenReference(string name)
        {
            if(project==null||string.IsNullOrEmpty(name))return null;
            if(project.Find(name)!=null)return name;
            string id=null;
            foreach(var s in project.Screens)
                if(s.Layout.Reference?.Matches(name)==true||s.Layout.Reference?.Enabled!=true&&s.Name==name)
                {if(id!=null)return null;id=s.Id;}
            return id;
        }
        public UIElementReference GetReference(string screen,string element)
        {
            var id=ResolveScreenReference(screen);if(id==null)return null;
            var view=FindBuiltScreen(id);
            var elementId=view?.ResolveReference(element);
            if(elementId==null&&view==null)
            {
                // Name resolution still works before first navigation; handle is not built yet.
                var layout=project.Find(id)?.Layout;
                if(layout!=null)foreach(var e in layout.Elements)
                    if(e.Id==element||e.Reference?.Matches(element)==true){elementId=e.Id;break;}
            }
            return elementId==null?null:new UIElementReference(()=>this,id,elementId);
        }
        public GameObject Get(string screen,string element)=>GetReference(screen,element)?.GameObject;
        public T Get<T>(string screen,string element) where T:Component=>GetReference(screen,element)?.Get<T>();
        public bool SetVisible(string screen,string element,bool visible)=>GetReference(screen,element)?.SetActive(visible)??false;
        public bool ShowScreen(string screen)
        {
            var id=ResolveScreenReference(screen);
            var entry=project?.Find(id);
            if(entry==null)return false;
            switch(entry.Role)
            {
                case AppScreenRole.Screen:return Navigate(id);
                case AppScreenRole.Modal:return OpenModal(id);
                case AppScreenRole.Popup:return OpenPopup(id);
                default:return false;
            }
        }
    }
}
