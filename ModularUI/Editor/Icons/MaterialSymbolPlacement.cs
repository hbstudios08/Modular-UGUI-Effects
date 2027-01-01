using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    internal enum MaterialSymbolPosition { Left, Right, Top, IconOnly }
    internal static class MaterialSymbolPlacement
    {
        const string ChildName="Material Symbol";
        internal static bool SceneEditingAllowed=>ModularUICreateMenu.ScreenBuildAllowed;
        internal static bool ValidTarget(GameObject go)=>go && !EditorUtility.IsPersistent(go) && go.scene.IsValid() && go.scene.isLoaded && go.activeInHierarchy && go.GetComponent<RectTransform>() && go.GetComponentInParent<Canvas>();
        internal static Image AddToButton(Button button,Sprite sprite,Color tint,MaterialSymbolPosition position,float fraction,bool arrangeLabel)
        {
            if(!button || !sprite)throw new ArgumentException("Select a button and icon.");
            var parent=(RectTransform)button.transform;
            var existing=parent.Find(ChildName);
            Image image=null;
            if(existing)
            {
                image=existing.GetComponent<Image>();
                if(!image || !image.sprite || !AssetDatabase.GetAssetPath(image.sprite).StartsWith(MaterialSymbolAssets.Folder+"/",StringComparison.Ordinal))
                    throw new InvalidOperationException("A child named Material Symbol already exists and is not a generated icon. Rename it first.");
            }
            if(!image)
            {
                var go=new GameObject(ChildName,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
                Undo.RegisterCreatedObjectUndo(go,"Add Material Symbol");image=go.GetComponent<Image>();
                var group=parent.GetComponent<LayoutGroup>();
                if(group)Undo.AddComponent<LayoutElement>(go).ignoreLayout=true;
            }
            Undo.RecordObjects(new UnityEngine.Object[]{image,image.rectTransform},"Configure Material Symbol");
            image.sprite=sprite;image.color=tint;image.preserveAspect=true;image.raycastTarget=false;image.type=Image.Type.Simple;
            // Relative anchors preserve responsive layouts; preserveAspect keeps the glyph square.
            fraction=Mathf.Clamp(fraction,.2f,.85f);
            float half=fraction*.5f;
            var center=new Vector2(.14f,.5f);
            switch(position)
            {
                case MaterialSymbolPosition.Right:center.x=.86f;break;
                case MaterialSymbolPosition.Top:center=new Vector2(.5f,.73f);break;
                case MaterialSymbolPosition.IconOnly:center=new Vector2(.5f,.5f);break;
            }
            float xHalf=position==MaterialSymbolPosition.Left || position==MaterialSymbolPosition.Right?Mathf.Min(.13f,half):half;
            float yHalf=position==MaterialSymbolPosition.Top?Mathf.Min(.23f,half):half;
            var rect=image.rectTransform;
            rect.anchorMin=center-new Vector2(xHalf,yHalf);rect.anchorMax=center+new Vector2(xHalf,yHalf);
            rect.offsetMin=rect.offsetMax=Vector2.zero;rect.pivot=new Vector2(.5f,.5f);rect.localScale=Vector3.one;
            if(arrangeLabel)
            {
                foreach(var label in button.GetComponentsInChildren<TMP_Text>(true))
                {
                    if(label.transform.parent!=parent)continue; // don't restructure custom nested layouts
                    Undo.RecordObjects(new UnityEngine.Object[]{label,label.rectTransform},"Arrange Button Label");
                    label.enabled=position!=MaterialSymbolPosition.IconOnly;
                    var r=label.rectTransform;
                    r.anchorMin=position==MaterialSymbolPosition.Left?new Vector2(.28f,0):Vector2.zero;
                    r.anchorMax=position==MaterialSymbolPosition.Right?new Vector2(.72f,1):position==MaterialSymbolPosition.Top?new Vector2(1,.47f):Vector2.one;
                    r.offsetMin=new Vector2(3,2);r.offsetMax=new Vector2(-3,-2);
                }
            }
            EditorUtility.SetDirty(image);return image;
        }
        internal static string DefaultForButton(string text)
        {
            switch(text)
            {
                case "Play":return "play_arrow";case "Multiplayer":return "groups";case "Profile":case "Edit Profile":return "person";
                case "Settings":case "Save Settings":return "settings";case "Home":return "home";case "Shop":return "shopping_cart";
                case "Back":return "arrow_back";case "Sign in":return "login";case "Forgot password?":return "lock_reset";
                case "Buy":return "shopping_bag";case "View":return "visibility";default:return null;
            }
        }
    }

    internal sealed partial class ModularUICreateMenu
    {
        internal static GameObject CreateMaterialSymbol(GameObject context,Sprite sprite,Color tint,int size)
        {
            if(!ScreenBuildAllowed || (context && !MaterialSymbolPlacement.ValidTarget(context)))throw new InvalidOperationException("Select an active UI object or leave parent empty.");
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Create Material Symbol");
            try
            {
                var target=Parent(context);var icon=Attach(new GameObject(sprite.name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)),target,new Vector2(size,size));
                var image=icon.GetComponent<Image>();Undo.RecordObject(image,"Configure Material Symbol");
                image.sprite=sprite;image.color=tint;image.preserveAspect=true;image.raycastTarget=false;
                Selection.activeGameObject=icon;EditorSceneManager.MarkSceneDirty(icon.scene);Undo.CollapseUndoOperations(undo);return icon;
            }
            catch{Undo.RevertAllDownToGroup(undo);throw;}
        }
    }
}
