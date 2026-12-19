using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

namespace ModularUIEffects
{
    internal sealed partial class ModularUICreateMenu
    {
        static GameObject BuildDropdown(Transform parent,Assets a,BakedPalette p)
        {
            GameObject go;Image image;
            go=Attach(TMP_DefaultControls.CreateDropdown(TMPResources(a)),parent,new Vector2(240,48));
            var dropdown=go.GetComponent<TMP_Dropdown>();image=go.GetComponent<Image>();Style(image,a,"InputField",p,"Input");SelectableStyle(dropdown,image);
            var template=dropdown.template.GetComponent<Image>();
            if(template)
            {
                bool wasActive=template.gameObject.activeSelf;
                Undo.RecordObject(template.gameObject,"Configure Dropdown Template");
                template.gameObject.SetActive(true);
                try{Style(template,a,"SoftPanel",p,"Panel");}
                finally{template.gameObject.SetActive(wasActive);}
            }
            foreach(var t in go.GetComponentsInChildren<TMP_Text>(true)){Undo.RecordObject(t,"Style Dropdown Text");t.font=TMP_Settings.defaultFontAsset;t.color=TextColor(p);t.raycastTarget=false;}
            var itemBackground=dropdown.template.Find("Viewport/Content/Item/Item Background");if(itemBackground){var bg=itemBackground.GetComponent<Image>();if(bg)Plain(bg,a.Normal("Rectangle"),Color.Lerp(Accent(p),Color.black,.75f),true);}
            var checkmark=dropdown.template.Find("Viewport/Content/Item/Item Checkmark");if(checkmark && checkmark.TryGetComponent<Image>(out var checkImage)){Undo.RecordObject(checkImage,"Style Checkmark");checkImage.color=Accent(p);}
            var arrow=go.transform.Find("Arrow");if(arrow && arrow.TryGetComponent<Image>(out var arrowImage)){Undo.RecordObject(arrowImage,"Style Arrow");arrowImage.color=TextColor(p);arrowImage.raycastTarget=false;}
            foreach(var bar in dropdown.template.GetComponentsInChildren<Scrollbar>(true))StyleScrollbar(bar,a,p);
            Undo.RecordObject(dropdown,"Configure Dropdown Options");
            dropdown.ClearOptions();dropdown.AddOptions(new System.Collections.Generic.List<string>{"Option 1","Option 2","Option 3"});dropdown.SetValueWithoutNotify(0);dropdown.RefreshShownValue();return go;
        }
    }
}
