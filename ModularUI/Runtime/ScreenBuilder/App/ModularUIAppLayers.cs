using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    public sealed partial class ModularUIAppController
    {
        readonly Dictionary<string,string> state=new Dictionary<string,string>(StringComparer.Ordinal);
        View navigationBar,modal;
        GameObject modalBackdrop;
        public string CurrentOverlayId {get;private set;}
        AppScreenRole overlayRole;
        public string CurrentModalId=>overlayRole==AppScreenRole.Modal?CurrentOverlayId:null;
        public string CurrentPopupId=>overlayRole==AppScreenRole.Popup?CurrentOverlayId:null;
        public RuntimeScreenInstance NavigationBar=>navigationBar?.Instance;
        public RuntimeScreenInstance CurrentModal=>CurrentModalId!=null?modal?.Instance:null;
        public RuntimeScreenInstance CurrentPopup=>CurrentPopupId!=null?modal?.Instance:null;
        public List<AppStateEntry> StateSnapshot()
        {
            var result=new List<AppStateEntry>();
            foreach(var pair in state)
            {
                var definition=project?.Settings.FindVariable(pair.Key);
                var entry=definition?.Copy()??new AppStateEntry{Key=pair.Key};
                entry.Value=pair.Value;result.Add(entry);
            }
            return result;
        }
        public event Action<string,string> StateChanged;
        public event Action<string> OverlayChanged;
        public bool TryGetState(string key,out string value)=>state.TryGetValue(key??"",out value);
        public string GetState(string key,string fallback="")=>TryGetState(key,out var value)?value:fallback;
        public bool SetState(string key,string value)
        {
            if(project==null||!AppProjectSettings.ValidKey(key)||(value?.Length??0)>1024||state.Count>=128&&!state.ContainsKey(key))return false;
            var variable=project.Settings.FindVariable(key);
            value=value??"";
            if(variable!=null&&!AppVariableValue.Normalize(variable.Type,value,out value))return false;
            if(state.TryGetValue(key,out var old)&&old==value)return true;
            state[key]=value;StoreVariable(variable,value);StateChanged?.Invoke(key,value);return true;
        }
        public bool OpenModal(string id)=>OpenOverlay(id,AppScreenRole.Modal);
        public bool OpenPopup(string id)=>OpenOverlay(id,AppScreenRole.Popup);
        bool OpenOverlay(string id,AppScreenRole role)
        {
            if(busy||!isActiveAndEnabled||project==null)return false;
            var screen=project.Find(id);if(screen==null||screen.Role!=role||id==CurrentOverlayId)return false;
            View next;
            try{if(!views.TryGetValue(id,out next)){next=BuildView(Definition,screen,project);views.Add(id,next);}}
            catch(Exception e){Debug.LogException(e,this);return false;}
            if(modal!=null)DismissModal();
            if(role==AppScreenRole.Modal&&!modalBackdrop)
            {
                modalBackdrop=new GameObject("Modal Backdrop",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));
                modalBackdrop.layer=gameObject.layer;modalBackdrop.transform.SetParent(transform,false);
                RuntimeScreenInstance.SetRect((RectTransform)modalBackdrop.transform,new Rect(0,0,1,1));
                var image=modalBackdrop.GetComponent<Image>();image.raycastTarget=true;
                var button=modalBackdrop.GetComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.None;
                button.onClick.AddListener(()=>{if(project!=null&&project.Settings.CloseOnBackdrop)CloseModal();});
            }
            if(role==AppScreenRole.Modal)
            {
                modalBackdrop.GetComponent<Image>().color=new Color(0,0,0,project.Settings.ModalDim);modalBackdrop.SetActive(true);
                current.Group.interactable=current.Group.blocksRaycasts=false;
                if(navigationBar!=null)navigationBar.Group.interactable=navigationBar.Group.blocksRaycasts=false;
            }
            modal=next;CurrentOverlayId=id;overlayRole=role;
            ResetPose(modal,true);RaiseLayers();OverlayChanged?.Invoke(id);return true;
        }
        public bool CloseModal()=>CurrentModalId!=null&&CloseOverlay();
        public bool ClosePopup()=>CurrentPopupId!=null&&CloseOverlay();
        public bool CloseOverlay()
        {
            if(busy||modal==null)return false;
            DismissModal();OverlayChanged?.Invoke(null);return true;
        }
        void DismissModal()
        {
            ResetPose(modal,false);modal=null;CurrentOverlayId=null;
            if(modalBackdrop)modalBackdrop.SetActive(false);
            ResetPose(current,true);ApplyBarVisibility();RaiseLayers();
        }
        void ApplyBarVisibility()
        {
            if(navigationBar==null||project==null)return;
            ResetPose(navigationBar,project.ShowsNavigationBar(project.Find(CurrentScreenId)));
        }
        void RaiseLayers()
        {
            if(navigationBar!=null&&navigationBar.Wrapper)navigationBar.Wrapper.SetAsLastSibling();
            if(modal!=null)
            {
                if(modalBackdrop&&modalBackdrop.activeSelf)modalBackdrop.transform.SetAsLastSibling();
                modal.Wrapper.SetAsLastSibling();
            }
        }
        void DisposeView(View view,bool deactivateAuthored=true)
        {
            if(view==null)return;
            if(view.DataCleanup!=null){foreach(var cleanup in view.DataCleanup)cleanup();view.DataCleanup.Clear();}
            if(view.Listeners!=null)foreach(var listener in view.Listeners)if(listener.Button)listener.Button.onClick.RemoveListener(listener.Action);
            view.Instance?.Dispose();
            if(view.Wrapper)
            {
                if(!view.Authored){view.Wrapper.gameObject.SetActive(false);Destroy(view.Wrapper.gameObject);}
                else if(deactivateAuthored)view.Wrapper.gameObject.SetActive(false);
            }
        }
        void ClearAppLayers()
        {
            navigationBar=modal=null;CurrentOverlayId=null;state.Clear();
            if(modalBackdrop){modalBackdrop.SetActive(false);Destroy(modalBackdrop);modalBackdrop=null;}
        }
    }
}
