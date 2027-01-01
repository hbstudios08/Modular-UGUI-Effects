using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    // A reusable handle. Resolves the current screen instance by ID, never creates a view.
    public sealed class UIElementReference
    {
        readonly Func<ModularUIAppController> app;
        readonly string screenId,elementId;
        GameObject cachedObject;
        readonly Dictionary<Type,Component> components=new Dictionary<Type,Component>();
        public UIElementReference(Func<ModularUIAppController> controller,string screenId,string elementId)
        {app=controller;this.screenId=screenId;this.elementId=elementId;}
        RuntimeScreenInstance Screen=>app()?.FindBuiltScreen(screenId);
        public GameObject GameObject=>Screen?.Find(elementId);
        public bool IsBuilt=>GameObject!=null;
        public string Id=>elementId;
        public T Get<T>() where T:Component
        {
            var go=GameObject;
            if(cachedObject!=go||!go){components.Clear();cachedObject=go;}
            if(!go)return null;
            if(components.TryGetValue(typeof(T),out var value)&&value)return (T)value;
            var result=go.GetComponent<T>();if(result)components[typeof(T)]=result;
            return result;
        }
        public T GetChild<T>() where T:Component
        {var go=GameObject;return go?go.GetComponentInChildren<T>(true):null;}
        public GameObject FindChild(string path){var go=GameObject;var child=go?go.transform.Find(path):null;return child?child.gameObject:null;}
        public RectTransform RectTransform=>Get<RectTransform>();
        public Button Button=>Get<Button>();
        public Image Image=>Get<Image>();
        public TMP_Text Text=>GetChild<TMP_Text>();
        public TMP_InputField Input=>Get<TMP_InputField>();
        public TMP_Dropdown Dropdown=>Get<TMP_Dropdown>();
        public Slider Slider=>Get<Slider>();
        public Toggle ToggleControl=>Get<Toggle>();
        public ModularUIImage ModularImage=>Get<ModularUIImage>();
        public ModularUIAnimator Animator=>Get<ModularUIAnimator>();
        public ModularUIScrollList List=>Get<ModularUIScrollList>();
        public bool SetActive(bool active)
        {
            var screen=Screen;if(screen==null||!screen.Find(elementId))return false;
            screen.SetVisible(elementId,active);return true;
        }
        public bool Show()=>SetActive(true);
        public bool Hide()=>SetActive(false);
        public bool SetText(string text){var screen=Screen;if(screen==null||!screen.Find(elementId))return false;screen.SetText(elementId,text);return true;}
        public bool Toggle(){var go=GameObject;return go&&SetActive(!go.activeSelf);}
        public Button GetItem(int index){var list=List;return list?list.GetItem(index):null;}
        public T GetItem<T>(int index) where T:Component{var list=List;return list?list.GetItem<T>(index):null;}
        public bool SetItemActive(int index,bool active){var list=List;return list&&list.SetItemActive(index,active);}
    }
}
