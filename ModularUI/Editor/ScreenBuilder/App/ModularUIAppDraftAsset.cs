using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    [Serializable]
    internal sealed class AppDraftScreen
    {
        public string Id;
        public ScreenLayout Layout;
        public AppScreenRole Role;
        public bool HideNavigationBar;
    }
    [Serializable]
    internal sealed class AppBuilderDraft
    {
        public string Id,Name="Modular App",StartupScreenId;
        public List<AppDraftScreen> Screens=new List<AppDraftScreen>();
        public AppProjectSettings Settings=new AppProjectSettings();
        public Sprite BackgroundSprite;
        public AppDraftScreen Find(string id)=>Screens.Find(s=>s!=null&&s.Id==id);
        public AppBuilderDraft Copy()=>JsonUtility.FromJson<AppBuilderDraft>(JsonUtility.ToJson(this));
        public void Validate()
        {
            if(string.IsNullOrWhiteSpace(Id)||Id.Length>128||string.IsNullOrWhiteSpace(Name)||Name.Length>256||Screens==null||Screens.Count<1||Screens.Count>RuntimeAppProject.MaxScreens||Find(StartupScreenId)==null)
                throw new InvalidOperationException("Choose a startup screen and create at least one screen.");
            if(Settings==null)Settings=new AppProjectSettings();Settings.Validate();
            if(Settings.Background!=null&&Settings.Background.Mode==ScreenBackgroundMode.CustomSprite&&!BackgroundSprite)throw new InvalidOperationException("Assign an app background sprite in Shared.");
            if(Find(StartupScreenId).Role!=AppScreenRole.Screen)throw new InvalidOperationException("Startup must be a normal screen.");
            int bars=0;var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var screen in Screens)
                if(screen==null||screen.Layout==null||string.IsNullOrEmpty(screen.Id)||!ids.Add(screen.Id)||string.IsNullOrWhiteSpace(screen.Layout.Name)||screen.Layout.Name.Length>256)
                    throw new InvalidOperationException("Each screen needs a valid name and unique ID.");
            foreach(var item in Screens)if(!Enum.IsDefined(typeof(AppScreenRole),item.Role)||(item.Role==AppScreenRole.NavigationBar&&++bars>1))throw new InvalidOperationException("Choose valid roles and at most one navigation bar.");
            UIReferenceNames.Validate(System.Linq.Enumerable.Select(Screens,s=>s.Layout.Reference));
            foreach(var screen in Screens)
            {
                UIReferenceNames.Validate(System.Linq.Enumerable.Select(screen.Layout.Elements,e=>e.Reference));
                var elementIds=new HashSet<string>(StringComparer.Ordinal);
                foreach(var e in screen.Layout.Elements)if(!string.IsNullOrEmpty(e.ReferenceId)&&!elementIds.Add(e.ReferenceId))throw new InvalidOperationException("Duplicate script element identity: "+e.Name);
            }
            foreach(var screen in Screens)foreach(var element in screen.Layout.Elements)
            {
                AppDataBinding.Validate(element.DataBindings,element.Kind,Settings,screen.Layout.Name+" / "+element.Name);
                element.ScrollList?.ValidateVariables(Settings,element.Name);
                var nav=element.Navigation;
                if(nav==null||nav.Action==AppNavigationAction.None)continue;
                AppVariableRoutes.Validate(nav,Settings,screen.Layout.Name+" / "+element.Name);
                if(!nav.Valid||(!ScrollListSettings.Clicks(element.ScrollList)&&!ScreenChildImages.ButtonEnabled(element))||(AppRouteRules.HasTarget(nav.Action)&&(!ids.Contains(nav.TargetScreenId??"")||!AppRouteRules.TargetAllowed(nav.Action,Find(nav.TargetScreenId).Role))))
                    throw new InvalidOperationException("Invalid navigation on "+screen.Layout.Name+" / "+element.Name+". Check the target and Enable Button.");
            }
        }
    }
    // Authoring asset, separate from the generated runtime definition.
    public sealed class ModularUIAppDraftAsset : ScriptableObject
    {
        [SerializeField] internal AppBuilderDraft Draft;
    }
}
