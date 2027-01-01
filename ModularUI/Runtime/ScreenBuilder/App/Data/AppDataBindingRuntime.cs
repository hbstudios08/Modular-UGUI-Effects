using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ModularUIEffects
{
    public sealed partial class ModularUIAppController
    {
        void AttachViewData(View view,AppScreen screen)
        {
            if(view==null||view.DataCleanup!=null)return;
            view.DataCleanup=new List<Action>();
            foreach(var element in screen.Layout.Elements)
            {
                var go=view.Instance.Find(element.Id);
                if(!go)continue;
                if(go.TryGetComponent<ModularUIScrollList>(out var list)&&list.Settings.Enabled)
                    AttachScrollList(view,element,list);
                if(element.DataBindings==null||element.DataBindings.Count==0)continue;
                foreach(var binding in element.DataBindings)
                    AttachDataBinding(view,go,binding);
            }
        }
        void AttachScrollList(View view,RuntimeScreenElement element,ModularUIScrollList list)
        {
            var s=list.Settings;
            // Static authored routes use the actual scene component, same as native buttons.
            var link=view.Authored?list.GetComponent<ModularUINavigationBinding>():null;
            var route=(link?link.Navigation:element.Navigation)?.Copy();
            Action<string,string> change=(key,value)=>
            {
                if(!list||!int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out var number))return;
                if(key==s.CapacityKey)list.SetCapacity(number);
                if(key==s.CountKey)list.SetCount(number);
            };
            StateChanged+=change;view.DataCleanup.Add(()=>StateChanged-=change);
            if(!string.IsNullOrEmpty(s.CapacityKey))change(s.CapacityKey,GetState(s.CapacityKey));
            if(!string.IsNullOrEmpty(s.CountKey))change(s.CountKey,GetState(s.CountKey));
            Action<int,string> clicked=(index,label)=>
            {
                if(!string.IsNullOrEmpty(s.SelectedIndexKey))SetState(s.SelectedIndexKey,index.ToString(CultureInfo.InvariantCulture));
                if(!string.IsNullOrEmpty(s.SelectedLabelKey))SetState(s.SelectedLabelKey,label);
                if(route!=null&&route.Action!=AppNavigationAction.None)Follow(route);
            };
            list.ItemClicked+=clicked;view.DataCleanup.Add(()=>{if(list)list.ItemClicked-=clicked;});
        }
        void AttachDataBinding(View view,GameObject go,AppDataBinding binding)
        {
            var variable=project.Settings.FindVariable(binding.Key);
            if(variable==null)return;
            Action<string> read=null;
            Action<string> write=value=>SetState(binding.Key,value);
            bool reads=binding.Mode!=AppBindingMode.Write,writes=binding.Mode!=AppBindingMode.Read;
            if(binding.Property==AppBindingProperty.Visible)read=value=>{if(go&&bool.TryParse(value,out bool b))go.SetActive(b);};
            else if(binding.Property==AppBindingProperty.Interactable)
            {
                var control=go.GetComponent<Selectable>();
                if(control)read=value=>{if(control&&bool.TryParse(value,out bool b))control.interactable=b;};
            }
            else if(binding.Property==AppBindingProperty.Text)
            {
                var label=go.GetComponent<TMP_Text>();
                if(!label)label=RuntimeScreenInstance.ButtonLabel(go) as TMP_Text;
                if(label)read=value=>{if(label)label.text=value;};
            }
            else if(go.TryGetComponent<TMP_InputField>(out var input))
            {
                read=value=>{if(input)input.SetTextWithoutNotify(value);};
                if(writes)
                {
                    UnityAction<string> listener=value=>
                    {
                        bool valid=SetState(binding.Key,value);
                        if(reads&&!valid&&input)input.SetTextWithoutNotify(GetState(binding.Key));
                    };
                    input.onEndEdit.AddListener(listener);
                    view.DataCleanup.Add(()=>{if(input)input.onEndEdit.RemoveListener(listener);});
                }
            }
            else if(go.TryGetComponent<Toggle>(out var toggle))
            {
                read=value=>{if(toggle&&bool.TryParse(value,out bool b))toggle.SetIsOnWithoutNotify(b);};
                if(writes){UnityAction<bool> listener=value=>write(value?"true":"false");toggle.onValueChanged.AddListener(listener);view.DataCleanup.Add(()=>{if(toggle)toggle.onValueChanged.RemoveListener(listener);});}
            }
            else if(go.TryGetComponent<TMP_Dropdown>(out var dropdown))
            {
                read=value=>{if(dropdown&&int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out int i))dropdown.SetValueWithoutNotify(Mathf.Clamp(i,0,Mathf.Max(0,dropdown.options.Count-1)));};
                if(writes){UnityAction<int> listener=value=>write(value.ToString(CultureInfo.InvariantCulture));dropdown.onValueChanged.AddListener(listener);view.DataCleanup.Add(()=>{if(dropdown)dropdown.onValueChanged.RemoveListener(listener);});}
            }
            else if(go.TryGetComponent<Slider>(out var slider))
            {
                read=value=>{if(slider&&float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out float f)){slider.SetValueWithoutNotify(f);var range=slider.GetComponent<ModularUIRangeControl>();if(range)range.RefreshGeometry();}};
                if(writes)
                {
                    UnityAction<float> listener=value=>write(variable.Type==AppVariableType.Integer?Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture):value.ToString("R",CultureInfo.InvariantCulture));
                    slider.onValueChanged.AddListener(listener);view.DataCleanup.Add(()=>{if(slider)slider.onValueChanged.RemoveListener(listener);});
                }
            }
            if(reads&&read!=null)
            {
                Action<string,string> listener=(key,value)=>{if(key==binding.Key)read(value);};
                StateChanged+=listener;
                view.DataCleanup.Add(()=>StateChanged-=listener);
                read(GetState(binding.Key));
            }
        }
    }
}
