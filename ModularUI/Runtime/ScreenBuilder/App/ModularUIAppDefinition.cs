using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    public enum AppNavigationAction { None, Navigate, Back, Replace, GoHome, OpenModal, CloseModal, SetState, OpenPopup, ClosePopup, CustomScript }
    public enum AppTransition { Instant, Fade, SlideLeft, SlideRight, SlideUp, SlideDown }
    public enum AppTransitionEase { Linear, EaseInOut, EaseOut }
    [Serializable]
    public sealed class AppNavigation
    {
        public AppNavigationAction Action;
        public string TargetScreenId;
        public AppTransition Transition=AppTransition.Fade;
        public float Duration=.3f;
        public AppTransitionEase Easing=AppTransitionEase.EaseInOut;
        public bool ReverseOnBack=true;
        public AppCondition Condition;
        public string ConditionKey="",ConditionValue="";
        public string StateKey="",StateValue="";
        public AppVariableOperation StateOperation;
        public string ScriptTypeId="",ScriptMethod="",ScriptSignature="";
        public List<AppScriptArgument> ScriptArguments=new List<AppScriptArgument>();
        public AppNavigation Copy()
        {
            var copy=(AppNavigation)MemberwiseClone();
            copy.ScriptArguments=ScriptArguments==null?new List<AppScriptArgument>():ScriptArguments.ConvertAll(a=>a?.Copy());
            return copy;
        }
        public bool Valid=>Enum.IsDefined(typeof(AppNavigationAction),Action)&&Enum.IsDefined(typeof(AppTransition),Transition)&&Enum.IsDefined(typeof(AppTransitionEase),Easing)&&
            !float.IsNaN(Duration)&&!float.IsInfinity(Duration)&&Duration>=0&&Duration<=5&&(TargetScreenId?.Length??0)<=128&&Enum.IsDefined(typeof(AppCondition),Condition)&&
            (Condition==AppCondition.Always||AppProjectSettings.ValidKey(ConditionKey))&&(ConditionValue?.Length??0)<=1024&&AppRouteRules.ValidComparison(this)&&
            Enum.IsDefined(typeof(AppVariableOperation),StateOperation)&&(Action!=AppNavigationAction.SetState||AppProjectSettings.ValidKey(StateKey))&&(StateValue?.Length??0)<=1024&&
            (Action!=AppNavigationAction.CustomScript||ScriptActionArguments.Valid(this));
        public static AppTransition Reverse(AppTransition t)
        {
            switch(t){case AppTransition.SlideLeft:return AppTransition.SlideRight;case AppTransition.SlideRight:return AppTransition.SlideLeft;
                case AppTransition.SlideUp:return AppTransition.SlideDown;case AppTransition.SlideDown:return AppTransition.SlideUp;default:return t;}
        }
    }
    [Serializable]
    public sealed class AppScreen
    {
        public string Id,Name,DefinitionId;
        public RuntimeScreenLayout Layout;
        public AppScreenRole Role;
        public bool HideNavigationBar;
    }
    [Serializable]
    public sealed class RuntimeAppProject
    {
        public const int MaxScreens=64;
        public int Version=1;
        public string Id,Name="Modular App",StartupScreenId;
        public List<AppScreen> Screens=new List<AppScreen>();
        public AppProjectSettings Settings=new AppProjectSettings();
        public string ToJson(bool pretty=true)=>JsonUtility.ToJson(this,pretty);
        public static RuntimeAppProject FromJson(string json)
        {
            if(string.IsNullOrWhiteSpace(json)||json.Length>12000000)throw new ArgumentException("Invalid app JSON.");
            var project=JsonUtility.FromJson<RuntimeAppProject>(json);
            if(project==null||project.Version!=1||project.Screens==null)throw new ArgumentException("Unsupported app layout.");
            return project;
        }
        public AppScreen Find(string id)=>Screens.Find(s=>s!=null&&s.Id==id);
        public AppScreen FindNavigationBar()=>Screens.Find(s=>s!=null&&s.Role==AppScreenRole.NavigationBar);
        public bool ShowsNavigationBar(AppScreen screen)=>screen!=null&&screen.Role==AppScreenRole.Screen&&!screen.HideNavigationBar&&FindNavigationBar()!=null;
        public Rect ScreenRect(AppScreen screen)=>screen.Role==AppScreenRole.NavigationBar?Settings.BarRect():Settings.ContentRect(ShowsNavigationBar(screen));
        public void Validate(ModularUIAppDefinition definition)
        {
            if(!definition||string.IsNullOrEmpty(Id)||Id.Length>128||Screens==null||Screens.Count<1||Screens.Count>MaxScreens||(Name?.Length??0)>256)
                throw new ArgumentException("App needs 1–64 screens and a valid project ID.");
            if(Settings==null)Settings=new AppProjectSettings();Settings.Validate();
            definition.ValidateBackground(Settings.Background);
            var ids=new HashSet<string>(StringComparer.Ordinal);int bars=0;
            foreach(var s in Screens)
            {
                if(s==null||string.IsNullOrEmpty(s.Id)||s.Id.Length>128||!ids.Add(s.Id)||(s.Name?.Length??0)>256||
                    !definition.FindDefinition(s.DefinitionId)||s.Layout==null||s.Layout.Version!=1||s.Layout.Elements==null||
                    s.Layout.DefinitionId!=s.DefinitionId||s.Layout.Elements.Count>RuntimeScreenInstance.MaxElements)
                    throw new ArgumentException("Invalid app screen or missing screen definition.");
                if(!Enum.IsDefined(typeof(AppScreenRole),s.Role))throw new ArgumentException("Invalid screen role.");
                if(s.Role==AppScreenRole.NavigationBar&&++bars>1)throw new ArgumentException("Only one persistent navigation bar is supported.");
            }
            UIReferenceNames.Validate(Screens.ConvertAll(s=>s.Layout.Reference));
            foreach(var screen in Screens)UIReferenceNames.Validate(screen.Layout.Elements.ConvertAll(e=>e?.Reference));
            if(!ids.Contains(StartupScreenId??"")||Find(StartupScreenId).Role!=AppScreenRole.Screen)throw new ArgumentException("Select a valid startup screen.");
            foreach(var s in Screens)foreach(var e in s.Layout.Elements)
            {
                if(e==null)throw new ArgumentException("Invalid app element.");
                if(e.DataBindings!=null&&e.DataBindings.Count>0)
                {
                    var prototypeForData=definition.FindDefinition(s.DefinitionId).Prototypes?.Find(p=>p!=null&&p.Id==e.TemplateId);
                    if(prototypeForData==null)throw new ArgumentException("Missing bound control: "+e.Name);
                    AppDataBinding.Validate(e.DataBindings,prototypeForData.Kind,Settings,s.Name+" / "+e.Name);
                }
                e.ScrollList?.ValidateVariables(Settings,e.Name);
                var a=e.Navigation;if(a==null||a.Action==AppNavigationAction.None)continue;
                AppVariableRoutes.Validate(a,Settings,s.Name+" / "+e.Name);
                if(a.Action!=AppNavigationAction.None)
                {
                    var prototypes=definition.FindDefinition(s.DefinitionId).Prototypes;
                    var prototype=prototypes?.Find(p=>p!=null&&p.Id==e.TemplateId);
                    if(prototype==null||!prototype.Prefab||!ScrollListSettings.Clicks(e.ScrollList)&&!(e.OverrideButtonInteraction?e.ButtonInteractionEnabled:ModularUIComposite.ButtonEnabled(prototype.Prefab)))
                        throw new ArgumentException("Navigation requires an enabled button: "+s.Name+" / "+e.Name+".");
                }
                if(!a.Valid||(AppRouteRules.HasTarget(a.Action)&&(!ids.Contains(a.TargetScreenId??"")||!AppRouteRules.TargetAllowed(a.Action,Find(a.TargetScreenId).Role))))
                    throw new ArgumentException("Invalid navigation target on "+s.Name+" / "+e.Name+".");
            }
        }
    }
    [CreateAssetMenu(menuName="Modular UI/App Definition",fileName="AppDefinition")]
    public sealed class ModularUIAppDefinition : ScriptableObject
    {
        public List<ModularUIScreenDefinition> Catalog=new List<ModularUIScreenDefinition>();
        public RuntimeAppProject Project=new RuntimeAppProject();
        public List<Sprite> BackgroundSprites=new List<Sprite>();
        public void ValidateBackground(ScreenBackgroundSettings data)
        {
            if(data==null)return;
            if(!data.Valid||data.Mode==ScreenBackgroundMode.SharedBackground)throw new ArgumentException("Invalid app background.");
            if(data.Mode==ScreenBackgroundMode.CustomSprite&&(BackgroundSprites==null||data.SpriteIndex<0||data.SpriteIndex>=BackgroundSprites.Count||!BackgroundSprites[data.SpriteIndex]))
                throw new ArgumentException("Choose a sprite from the app background catalog.");
        }
        public GameObject CreateBackground(RectTransform parent,ScreenBackgroundSettings data)
        {
            ValidateBackground(data);
            if(data==null||!data.HasVisual||data.Opacity<=0)return null;
            var node=new GameObject("Shared App Background",typeof(RectTransform));
            node.layer=parent.gameObject.layer;node.transform.SetParent(parent,false);node.transform.SetAsFirstSibling();
            try
            {
                RuntimeScreenInstance.SetRect((RectTransform)node.transform,new Rect(0,0,1,1));
                ModularUIScreenBackground.Create((RectTransform)node.transform,data,data.Mode==ScreenBackgroundMode.CustomSprite?BackgroundSprites[data.SpriteIndex]:null);
                return node;
            }
            catch{node.SetActive(false);Destroy(node);throw;}
        }
        public ModularUIScreenDefinition FindDefinition(string id)=>string.IsNullOrEmpty(id)||Catalog==null?null:Catalog.Find(d=>d&&d.DefinitionId==id);
        public RuntimeAppProject CopyProject()=>RuntimeAppProject.FromJson(Project.ToJson(false));
    }
}
