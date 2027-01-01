using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ModularUIEffects
{
    internal sealed partial class ModularUICreateMenu
    {
        internal static ModularUIAppDefinition GenerateApp(AppBuilderDraft draft,GameObject context,BakedPalette palette,bool projectPalette,bool animate,UIAnimationPreset animation,bool useIcons,MaterialSymbolStyle iconStyle,bool filledIcons,ScreenShape shape,ScreenFinish finish,ModularUIColorPalette custom=null)
        {
            if(!ScreenBuildAllowed||!ValidScreenParent(context))throw new InvalidOperationException("Exit Play/Prefab Mode and choose a valid UI parent.");
            foreach(var screen in draft.Screens)
            {
                if(screen.Layout.Reference==null||!screen.Layout.Reference.Enabled)
                    screen.Layout.Reference=new UIReferenceSettings{Enabled=true,Name=UIReferenceNames.Unique(screen.Layout.Name,draft.Screens.Where(s=>s!=screen).Select(s=>s.Layout.Reference))};
                foreach(var e in screen.Layout.Elements)
                    if(e.Reference?.Enabled==true&&string.IsNullOrEmpty(e.ReferenceId))e.ReferenceId=Guid.NewGuid().ToString("N");
            }
            draft=draft.Copy();
            if(draft.Screens!=null)foreach(var screen in draft.Screens)if(screen!=null)ScreenAppearance.AssignNewPalettes(screen.Layout,palette,projectPalette,custom);
            draft.Validate();
            UIReferenceGenerator.ValidateDirect(draft);
            bool needsRegistry=draft.Screens.Any(s=>s.Layout.Elements.Any(e=>e.Navigation!=null&&e.Navigation.Action==AppNavigationAction.CustomScript));
            var registryForBuild=ModularUIScriptRegistry.FindActive(out var registryMessage);
            if(registryForBuild&&!ScriptRegistryPreservation.Ensure(registryForBuild)&&needsRegistry)
                throw new InvalidOperationException("Could not prepare registered scripts for Android/IL2CPP.");
            if(!registryForBuild&&needsRegistry)
                Debug.LogWarning("Custom script actions require an active registry when the app runs. "+registryMessage);
            const string folder="Assets/ModularUIApps";
            if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets","ModularUIApps");
            string safe=string.Concat((draft.Name??"App").Select(c=>Path.GetInvalidFileNameChars().Contains(c)||c=='/'||c=='\\'?'_':c)).Trim();
            if(string.IsNullOrEmpty(safe)||safe=="."||safe=="..")safe="App";
            var directory=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(folder,safe));
            if(string.IsNullOrEmpty(directory))throw new IOException("Could not create app folder.");
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Generate Modular App");
            try
            {
                AssetDatabase.CreateFolder(directory,"Screens");var target=PrepareAppScene(context,draft.Find(draft.StartupScreenId).Layout.Size);
                var root=Attach(new GameObject(draft.Name??"Modular App",typeof(RectTransform)),target,new Vector2(1920,1080));
                ScreenBounds((RectTransform)root.transform,new Rect(0,0,1,1));
                var definition=ScriptableObject.CreateInstance<ModularUIAppDefinition>();
                definition.Project.Id=draft.Id;definition.Project.Name=draft.Name;definition.Project.StartupScreenId=draft.StartupScreenId;definition.Project.Settings=draft.Settings.Copy();
                if(draft.BackgroundSprite)
                {
                    definition.BackgroundSprites.Add(draft.BackgroundSprite);
                    if(definition.Project.Settings.Background!=null)definition.Project.Settings.Background.SpriteIndex=0;
                }
                var starter=ScreenRuntimeToolbox.Create(root,palette,projectPalette,iconStyle,filledIcons,directory+"/Screens",custom);
                if(!starter)throw new InvalidOperationException("Could not build shared starter controls.");
                bool staticMode=draft.Settings.GenerationMode==AppGenerationMode.Static;
                var staticScreens=new List<StaticAppScreen>();
                foreach(var screen in draft.Screens)
                {
                    if(screen.Role==AppScreenRole.NavigationBar)
                    {
                        var size=draft.Find(draft.StartupScreenId).Layout.Size;
                        screen.Layout.Size=new Vector2(size.x,Mathf.Max(1,size.y*draft.Settings.BarHeight));
                    }
                    var built=GenerateScreen(screen.Layout,root,palette,projectPalette,animate,animation,useIcons,iconStyle,filledIcons,shape,finish);
                    if(!built)throw new InvalidOperationException("Could not generate "+screen.Layout.Name+".");
                    if(screen.Role==AppScreenRole.NavigationBar)ScreenBounds((RectTransform)built.transform,draft.Settings.BarRect());
                    else if(screen.Role==AppScreenRole.Screen)ScreenBounds((RectTransform)built.transform,draft.Settings.ContentRect(!screen.HideNavigationBar&&draft.Screens.Any(s=>s.Role==AppScreenRole.NavigationBar)));
                    var sceneView=staticMode?new StaticAppScreen{ScreenId=screen.Id,Root=(RectTransform)built.transform}:null;
                    var baked=ScreenRuntimeExport.Export(built,screen.Layout,false,directory+"/Screens",sceneView?.Elements);
                    // Shared starter prefab references keep blank and custom screens editable at runtime.
                    foreach(var prototype in starter.Prototypes)
                        baked.Prototypes.Add(new RuntimeScreenPrototype{Id="starter_"+prototype.Id,Kind=prototype.Kind,Prefab=prototype.Prefab,DefaultText=prototype.DefaultText,DefaultBounds=prototype.DefaultBounds});
                    foreach(var font in starter.Fonts)if(!baked.Fonts.Contains(font))baked.Fonts.Add(font);
                    foreach(var sprite in starter.ChildSprites)if(!baked.ChildSprites.Contains(sprite))baked.ChildSprites.Add(sprite);
                    foreach(var sprite in starter.BackgroundSprites)if(!baked.BackgroundSprites.Contains(sprite))baked.BackgroundSprites.Add(sprite);
                    foreach(var sprite in baked.BackgroundSprites)if(sprite&&!definition.BackgroundSprites.Contains(sprite))definition.BackgroundSprites.Add(sprite);
                    EditorUtility.SetDirty(baked);
                    definition.Catalog.Add(baked);
                    definition.Project.Screens.Add(new AppScreen{Id=screen.Id,Role=screen.Role,HideNavigationBar=screen.HideNavigationBar,Name=screen.Layout.Name,DefinitionId=baked.DefinitionId,Layout=baked.CopyLayout()});
                    if(!staticMode)Undo.DestroyObjectImmediate(built);
                    else
                    {
                        // Screen transitions own the screen wrapper; do not also animate it on activation.
                        var entrance=built.GetComponent<ModularUIAnimator>();
                        if(entrance)Undo.DestroyObjectImmediate(entrance);
                        Undo.AddComponent<CanvasGroup>(built);
                        staticScreens.Add(sceneView);
                        Undo.RecordObject(built,"Set Initial Screen Visibility");built.SetActive(false);
                    }
                }
                definition.Project.Validate(definition);
                AssetDatabase.CreateAsset(definition,directory+"/AppDefinition.asset");
                var authoring=ScriptableObject.CreateInstance<ModularUIAppDraftAsset>();authoring.Draft=draft.Copy();AssetDatabase.CreateAsset(authoring,directory+"/AppProject.asset");
                File.WriteAllText(directory+"/AppLayout.json",definition.Project.ToJson());
                AssetDatabase.ImportAsset(directory+"/AppLayout.json");AssetDatabase.SaveAssets();
                var controller=Undo.AddComponent<ModularUIAppController>(root);
                Undo.RecordObject(controller,"Set App Definition");controller.Definition=definition;
                if(registryForBuild&&registryForBuild.gameObject.scene==root.scene)controller.ScriptRegistry=registryForBuild;
                if(staticMode)
                {
                    controller.UseAuthoredHierarchy=true;controller.StaticScreens=staticScreens;
                    controller.StaticBackground=definition.CreateBackground((RectTransform)root.transform,definition.Project.Settings.Background);
                    if(controller.StaticBackground)Undo.RegisterCreatedObjectUndo(controller.StaticBackground,"Create Shared App Background");
                    var startup=definition.Project.Find(definition.Project.StartupScreenId);
                    foreach(var view in staticScreens)
                    {
                        var screen=definition.Project.Find(view.ScreenId);
                        ScreenBounds(view.Root,definition.Project.ScreenRect(screen));
                        bool visible=screen.Id==startup.Id||screen.Role==AppScreenRole.NavigationBar&&definition.Project.ShowsNavigationBar(startup);
                        Undo.RecordObject(view.Root.gameObject,"Show Initial App Screen");view.Root.gameObject.SetActive(visible);
                    }
                    // Keep the persistent navigation bar over the startup screen.
                    var navView=staticScreens.Find(v=>definition.Project.Find(v.ScreenId).Role==AppScreenRole.NavigationBar);
                    if(navView!=null){Undo.RecordObject(navView.Root,"Order Navigation Bar");navView.Root.SetAsLastSibling();}
                }
                EditorUtility.SetDirty(controller);
                EnsureEventSystem(root.scene);Selection.activeGameObject=root;EditorSceneManager.MarkSceneDirty(root.scene);Undo.CollapseUndoOperations(undo);
                UIReferenceGenerator.Write(definition.Project);
                return definition;
            }
            catch
            {
                Undo.RevertAllDownToGroup(undo);AssetDatabase.DeleteAsset(directory);throw;
            }
        }
    }
}
