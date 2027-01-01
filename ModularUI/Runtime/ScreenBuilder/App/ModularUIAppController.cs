using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace ModularUIEffects
{
    [DisallowMultipleComponent,RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("UI/Modular UI App Controller")]
    public sealed partial class ModularUIAppController : MonoBehaviour
    {
        public ModularUIAppDefinition Definition;
        public bool BuildOnEnable=true;
        // Populated only by Editor Static generation. Runtime preview can prebuild without scene bindings.
        public bool UseAuthoredHierarchy;
        public List<StaticAppScreen> StaticScreens=new List<StaticAppScreen>();
        public GameObject StaticBackground;
        bool ownsSharedBackground;
        sealed class RouteListener { public Button Button;public UnityAction Action; }
        sealed class View
        {
            public RectTransform Wrapper;
            public CanvasGroup Group;
            public RuntimeScreenInstance Instance;
            public bool Authored;
            public List<RouteListener> Listeners;
            public List<Action> DataCleanup;
        }
        sealed class HistoryEntry { public string Id;public AppNavigation Route; }
        readonly Dictionary<string,View> views=new Dictionary<string,View>(StringComparer.Ordinal);
        readonly List<HistoryEntry> history=new List<HistoryEntry>();
        RuntimeAppProject project;
        View current,outgoing;
        Coroutine transition;
        GameObject inputShield,sharedBackground;
        bool busy;
        public bool Busy=>busy;
        public string CurrentScreenId {get;private set;}
        public RuntimeScreenInstance CurrentScreen=>current?.Instance;
        public RuntimeScreenInstance FindBuiltScreen(string screenId)=>!string.IsNullOrEmpty(screenId)&&views.TryGetValue(screenId,out var view)?view.Instance:null;
        public event Action<string> ScreenChanged;
        void OnEnable()
        {
            RegisterReferences();
            if(Application.isPlaying&&BuildOnEnable&&Definition&&project==null)
                try{Initialize(Definition);}catch(Exception e){Debug.LogException(e,this);}
        }
        public void Initialize(ModularUIAppDefinition definition,RuntimeAppProject source=null)
        {
            if(!Application.isPlaying||!definition||!isActiveAndEnabled)throw new InvalidOperationException("Open an app in Play Mode on an active UI root.");
            var next=source==null?definition.CopyProject():RuntimeAppProject.FromJson(source.ToJson(false));
            next.Validate(definition);
            // Stage every static view (existing objects or runtime-prebuilt views) before replacing the active app.
            bool authored=UseAuthoredHierarchy||(StaticScreens!=null&&StaticScreens.Count>0);
            if(authored&&(source!=null||next.Settings.GenerationMode!=AppGenerationMode.Static))
                throw new InvalidOperationException("An authored static app uses its scene hierarchy. Generate a new app to change its layout definition.");
            var staged=new Dictionary<string,View>(StringComparer.Ordinal);
            var bar=next.FindNavigationBar();GameObject nextBackground=null;
            try
            {
                if(authored)
                {
                    if(StaticScreens==null||StaticScreens.Count!=next.Screens.Count)throw new InvalidOperationException("Missing static screen bindings.");
                    var roots=new HashSet<RectTransform>();
                    foreach(var binding in StaticScreens)
                    {
                        if(binding==null||string.IsNullOrEmpty(binding.ScreenId)||!binding.Root||binding.Root.parent!=transform||!roots.Add(binding.Root)||staged.ContainsKey(binding.ScreenId))
                            throw new InvalidOperationException("Invalid or duplicate static screen binding.");
                        var screen=next.Find(binding.ScreenId);
                        if(screen==null)throw new InvalidOperationException("Unknown static screen.");
                        staged.Add(screen.Id,AdoptView(definition,screen,binding));
                    }
                    if(StaticBackground&&StaticBackground.transform.parent!=transform)throw new InvalidOperationException("Shared background must belong to this app.");
                    nextBackground=StaticBackground;
                }
                else if(next.Settings.GenerationMode==AppGenerationMode.Static)
                {
                    foreach(var screen in next.Screens)staged.Add(screen.Id,BuildView(definition,screen,next));
                }
                else
                {
                    staged.Add(next.StartupScreenId,BuildView(definition,next.Find(next.StartupScreenId),next));
                    if(bar!=null)staged.Add(bar.Id,BuildView(definition,bar,next));
                }
                if(!authored)nextBackground=definition.CreateBackground((RectTransform)transform,next.Settings.Background);
            }
            catch
            {
                foreach(var view in staged.Values)DisposeView(view,false);
                if(nextBackground&&!authored)Destroy(nextBackground);
                throw;
            }
            ClearViews();
            sharedBackground=nextBackground;ownsSharedBackground=!authored;
            if(sharedBackground)sharedBackground.transform.SetAsFirstSibling();
            Definition=definition;project=next;CurrentScreenId=next.StartupScreenId;RegisterReferences();
            foreach(var pair in staged)views.Add(pair.Key,pair.Value);
            current=views[CurrentScreenId];navigationBar=bar==null?null:views[bar.Id];
            LoadVariables(next.Settings);
            foreach(var screen in next.Screens)if(views.TryGetValue(screen.Id,out var dataView))AttachViewData(dataView,screen);
            foreach(var view in views.Values)if(view!=current&&view!=navigationBar)ResetPose(view,false);
            ResetPose(current,true);
            ApplyBarVisibility();RaiseLayers();
            ScreenChanged?.Invoke(CurrentScreenId);
        }
        View AdoptView(ModularUIAppDefinition definition,AppScreen screen,StaticAppScreen binding)
        {
            var group=binding.Root.GetComponent<CanvasGroup>();
            if(!group)throw new InvalidOperationException("Static screen is missing its CanvasGroup: "+screen.Name);
            var instance=RuntimeScreenInstance.Adopt(definition.FindDefinition(screen.DefinitionId),screen.Layout,binding);
            var view=new View{Wrapper=binding.Root,Group=group,Instance=instance,Authored=true,Listeners=new List<RouteListener>()};
            try
            {
                // Use the actual scene components, so manually edited routes and other OnClick events survive.
                foreach(var link in binding.Root.GetComponentsInChildren<ModularUINavigationBinding>(true))
                {
                    var route=link.Navigation;var button=link.GetComponent<Button>();
                    if(!button||route==null||route.Action==AppNavigationAction.None||!route.Valid)continue;
                    var captured=route.Copy();UnityAction action=()=>Follow(captured);
                    button.onClick.AddListener(action);view.Listeners.Add(new RouteListener{Button=button,Action=action});
                }
                return view;
            }
            catch{DisposeView(view,false);throw;}
        }
        View BuildView(ModularUIAppDefinition definition,AppScreen screen,RuntimeAppProject config)
        {
            var node=new GameObject(screen.Name??"Screen",typeof(RectTransform),typeof(CanvasGroup));
            node.SetActive(false);node.layer=gameObject.layer;node.transform.SetParent(transform,false);
            var rect=(RectTransform)node.transform;RuntimeScreenInstance.SetRect(rect,config.ScreenRect(screen));
            var group=node.GetComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
            RuntimeScreenInstance instance=null;
            try
            {
                instance=RuntimeScreenInstance.Build(definition.FindDefinition(screen.DefinitionId),rect,screen.Layout,false,true,true);
                foreach(var element in screen.Layout.Elements)
                {
                    var route=element.Navigation;
                    if(ScrollListSettings.Clicks(element.ScrollList))continue;
                    if(route==null||route.Action==AppNavigationAction.None)continue;
                    var control=instance.Find(element.Id);var button=control?control.GetComponent<Button>():null;
                    if(!button)throw new InvalidOperationException("Navigation requires a Button: "+element.Name);
                    var captured=route.Copy();button.onClick.AddListener(()=>Follow(captured));
                }
                var built=new View{Wrapper=rect,Group=group,Instance=instance};
                if(config==project)AttachViewData(built,screen);
                return built;
            }
            catch{instance?.Dispose();Destroy(node);throw;}
        }
        public bool Navigate(string id)=>Follow(new AppNavigation{Action=AppNavigationAction.Navigate,TargetScreenId=id});
        public bool Back()=>Follow(new AppNavigation{Action=AppNavigationAction.Back});
        public bool GoHome()=>Follow(new AppNavigation{Action=AppNavigationAction.GoHome});
        public bool Follow(AppNavigation route)
        {
            if(busy||!isActiveAndEnabled||project==null||route==null||!route.Valid||route.Action==AppNavigationAction.None)return false;
            if(!AppVariableRoutes.Matches(route,project.Settings,state))return false;
            if(route.Action==AppNavigationAction.CustomScript)return FollowScriptAction(route);
            if(route.Action==AppNavigationAction.SetState)return ModifyVariable(route.StateKey,route.StateOperation,route.StateValue);
            if(route.Action==AppNavigationAction.OpenModal)return OpenModal(route.TargetScreenId);
            if(route.Action==AppNavigationAction.OpenPopup)return OpenPopup(route.TargetScreenId);
            if(route.Action==AppNavigationAction.CloseModal)return CloseModal();
            if(route.Action==AppNavigationAction.ClosePopup)return ClosePopup();
            if(route.Action==AppNavigationAction.Back&&modal!=null)return CloseOverlay();
            string destination=route.TargetScreenId;var motion=route.Copy();
            if(route.Action==AppNavigationAction.Back)
            {
                if(history.Count==0)return false;
                var entry=history[history.Count-1];destination=entry.Id;
                if(route.ReverseOnBack){motion=entry.Route.Copy();motion.Transition=AppNavigation.Reverse(motion.Transition);}
            }
            else if(route.Action==AppNavigationAction.GoHome)destination=project.StartupScreenId;
            var screen=project.Find(destination);
            if(screen==null||screen.Role!=AppScreenRole.Screen)return false;
            if(destination==CurrentScreenId){if(route.Action==AppNavigationAction.GoHome)history.Clear();return modal!=null&&CloseOverlay();}
            busy=true;
            View next;
            try
            {
                if(!views.TryGetValue(destination,out next)){next=BuildView(Definition,screen,project);views.Add(destination,next);}
            }
            catch(Exception e){busy=false;Debug.LogException(e,this);return false;}
            if(route.Action==AppNavigationAction.Navigate)
            {
                if(history.Count>=128)history.RemoveAt(0);
                history.Add(new HistoryEntry{Id=CurrentScreenId,Route=motion.Copy()});
            }
            else if(route.Action==AppNavigationAction.Back)history.RemoveAt(history.Count-1);
            else if(route.Action==AppNavigationAction.GoHome)history.Clear();
            if(modal!=null){DismissModal();OverlayChanged?.Invoke(null);}
            outgoing=current;current=next;CurrentScreenId=destination;
            outgoing.Group.interactable=outgoing.Group.blocksRaycasts=false;
            outgoing.Wrapper.SetAsLastSibling();current.Wrapper.SetAsLastSibling();
            current.Group.interactable=current.Group.blocksRaycasts=false;current.Wrapper.gameObject.SetActive(true);
            ApplyBarVisibility();if(navigationBar!=null)navigationBar.Group.interactable=navigationBar.Group.blocksRaycasts=false;RaiseLayers();
            if(motion.Transition==AppTransition.Instant||motion.Duration<=0){FinishTransition();return true;}
            ShowInputShield();transition=StartCoroutine(Animate(motion));return true;
        }
        void ShowInputShield()
        {
            if(!inputShield)
            {
                inputShield=new GameObject("Transition Input Shield",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                inputShield.layer=gameObject.layer;inputShield.transform.SetParent(transform,false);
                RuntimeScreenInstance.SetRect((RectTransform)inputShield.transform,new Rect(0,0,1,1));
                var image=inputShield.GetComponent<Image>();image.color=Color.clear;image.raycastTarget=true;
            }
            inputShield.transform.SetAsLastSibling();inputShield.SetActive(true);
        }
        IEnumerator Animate(AppNavigation motion)
        {
            float elapsed=0;
            while(elapsed<motion.Duration)
            {
                float t=Mathf.Clamp01(elapsed/motion.Duration);
                if(motion.Easing==AppTransitionEase.EaseInOut)t=t*t*(3-2*t);
                else if(motion.Easing==AppTransitionEase.EaseOut)t=1-(1-t)*(1-t);
                Pose(motion.Transition,t);
                yield return null;elapsed+=Time.unscaledDeltaTime;
            }
            FinishTransition();
        }
        void Pose(AppTransition style,float t)
        {
            if(current==null||outgoing==null)return;
            if(style==AppTransition.Fade){current.Group.alpha=t;outgoing.Group.alpha=1-t;return;}
            var size=current.Wrapper.rect.size;Vector2 offset=Vector2.zero;
            switch(style){case AppTransition.SlideLeft:offset=new Vector2(size.x,0);break;case AppTransition.SlideRight:offset=new Vector2(-size.x,0);break;
                case AppTransition.SlideUp:offset=new Vector2(0,-size.y);break;case AppTransition.SlideDown:offset=new Vector2(0,size.y);break;}
            current.Wrapper.anchoredPosition=offset*(1-t);outgoing.Wrapper.anchoredPosition=-offset*t;
        }
        static void ResetPose(View view,bool active)
        {
            if(view==null||!view.Wrapper)return;
            view.Wrapper.anchoredPosition=Vector2.zero;view.Group.alpha=1;view.Group.interactable=view.Group.blocksRaycasts=active;
            view.Wrapper.gameObject.SetActive(active);
        }
        void FinishTransition()
        {
            if(inputShield)inputShield.SetActive(false);
            ResetPose(outgoing,false);outgoing=null;ResetPose(current,true);ApplyBarVisibility();RaiseLayers();transition=null;busy=false;
            ScreenChanged?.Invoke(CurrentScreenId);
        }
        void OnDisable(){UnregisterReferences();FlushVariables();if(transition!=null){StopCoroutine(transition);FinishTransition();}}
        void ClearViews()
        {
            FlushVariables();
            if(transition!=null)StopCoroutine(transition);transition=null;busy=false;
            foreach(var view in views.Values)DisposeView(view);
            ClearAppLayers();
            if(sharedBackground&&ownsSharedBackground){sharedBackground.SetActive(false);Destroy(sharedBackground);}
            sharedBackground=null;ownsSharedBackground=false;
            if(inputShield){inputShield.SetActive(false);Destroy(inputShield);inputShield=null;}
            views.Clear();history.Clear();current=outgoing=null;project=null;CurrentScreenId=null;
        }
        void OnDestroy(){UnregisterReferences();ClearViews();}
    }
}
