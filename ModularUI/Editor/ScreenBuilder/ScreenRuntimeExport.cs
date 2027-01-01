using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    internal static class ScreenRuntimeExport
    {
        const string Folder="Assets/ModularUIRuntimeScreens";
        public static bool CanExport(GameObject root)=>ScreenEditSession.CanLoad(root);
        // Capture actual authored controls. Asset creation is explicit and never overwrites existing exports.
        internal static ModularUIScreenDefinition Export(GameObject root,ScreenLayout draft=null,bool toolbox=false,string exportFolder=null,List<StaticAppElement> sceneElements=null)
        {
            if(!CanExport(root))throw new InvalidOperationException("Select a generated screen root below an active Canvas.");
            var session=ScreenEditSession.Capture(root,true);
            if(session.Skipped>0)throw new InvalidOperationException("The screen contains unsupported or inactive branches. Export a generated Screen Builder screen without unsupported branches.");
            if(session.Bindings.Count>RuntimeScreenInstance.MaxElements)throw new InvalidOperationException("Screen needs 1–512 supported controls.");
            var paths=session.Bindings.Select(b=>PathTo(root.transform,b.Target.transform)).ToArray();
            var destination=string.IsNullOrEmpty(exportFolder)?Folder:exportFolder;
            if(!AssetDatabase.IsValidFolder(destination)){if(destination==Folder)AssetDatabase.CreateFolder("Assets","ModularUIRuntimeScreens");else throw new IOException("Missing app export folder.");}
            string safe=string.Concat(root.name.Select(c=>Path.GetInvalidFileNameChars().Contains(c)||c=='/'||c=='\\'?'_':c)).Trim();
            if(string.IsNullOrEmpty(safe)||safe=="."||safe=="..")safe="Runtime Screen";
            string directory=AssetDatabase.GenerateUniqueAssetPath(destination+"/"+safe);
            string guid=AssetDatabase.CreateFolder(destination,Path.GetFileName(directory));
            directory=AssetDatabase.GUIDToAssetPath(guid);
            if(string.IsNullOrEmpty(directory))throw new IOException("Could not create runtime screen folder.");
            try
            {
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,directory+"/Controls.prefab");
                if(!prefab)throw new InvalidOperationException("Could not bake control prototypes.");
                var definition=ScriptableObject.CreateInstance<ModularUIScreenDefinition>();
                definition.DefinitionId=Guid.NewGuid().ToString("N");
                definition.DesignSize=draft!=null?draft.Size:session.Draft.Size;
                var rt=(RectTransform)root.transform;
                definition.FullScreen=draft!=null?draft.IsScreen:rt.anchorMin==Vector2.zero&&rt.anchorMax==Vector2.one;
                definition.SourcePrefab=prefab;
                definition.Fonts=prefab.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(x=>x.font).Where(x=>x).Distinct().ToList();
                definition.ChildSprites=prefab.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                    .Where(IsChildSprite)
                    .Select(x=>x.sprite).Distinct().ToList();
                definition.BackgroundSprites=definition.ChildSprites.Where(x=>x).Distinct().ToList();
                var background=session.Draft.Background??new ScreenBackgroundSettings();
                if(session.Draft.BackgroundSprite&&!definition.BackgroundSprites.Contains(session.Draft.BackgroundSprite))definition.BackgroundSprites.Add(session.Draft.BackgroundSprite);
                if(!toolbox)
                {
                    definition.Layout.Background=background.Copy();
                    definition.Layout.Background.SpriteIndex=session.Draft.BackgroundSprite?definition.BackgroundSprites.IndexOf(session.Draft.BackgroundSprite):-1;
                }
                else definition.Layout.Background=new ScreenBackgroundSettings{Mode=ScreenBackgroundMode.Transparent};
                var animator=root.GetComponent<ModularUIAnimator>();
                definition.EntranceAnimation=animator&&animator.enabled&&animator.Trigger==UIAnimationTrigger.OnEnable;
                if(animator)definition.EntrancePreset=animator.Preset;
                definition.Layout.DefinitionId=definition.DefinitionId;definition.Layout.Name=root.name;definition.Layout.Reference=draft?.Reference?.Copy();
                if(!toolbox)definition.Layout.Containers=session.Draft.Containers.ConvertAll(c=>c.Copy());
                for(int i=0;i<session.Bindings.Count;i++)
                {
                    var e=session.Bindings[i].Original;
                    var prototype=AtPath(prefab.transform,paths[i]);
                    if(!prototype)throw new InvalidOperationException("Exported control mapping changed.");
                    string id=string.IsNullOrEmpty(e.ReferenceId)?"element_"+(i+1).ToString("D3"):e.ReferenceId;
                    if(sceneElements!=null)sceneElements.Add(new StaticAppElement{Id=id,Target=session.Bindings[i].Target});
                    var authored=draft?.Elements.Find(x=>x.Name==e.Name);
                    definition.Prototypes.Add(new RuntimeScreenPrototype{Id=id,Kind=authored!=null?authored.Kind:e.Kind,Prefab=prototype.gameObject,DefaultBounds=ScreenAppearance.Clamp(e.Bounds),DefaultText=e.Text});
                    // Keep the actual authored text from the prototype; JSON may override it later.
                    if(!toolbox)definition.Layout.Elements.Add(new RuntimeScreenElement{Id=id,TemplateId=id,Name=e.Name,Text=e.Text,Reference=e.Reference?.Copy(),OverrideText=false,Bounds=string.IsNullOrEmpty(e.ContainerId)?ScreenAppearance.Clamp(e.Bounds):e.Bounds,ContainerId=e.ContainerId,ContainerLocalBounds=e.ContainerLocalBounds,Visible=true,Palette=authored?.Palette??BakedPalette.Custom,CustomPalette=authored?.CustomPalette?.Copy(),IconPalette=authored?.IconPreset??BakedPalette.Custom,IconCustomPalette=authored?.IconCustomPalette?.Copy(),ScrollList=prototype.GetComponent<ModularUIScrollList>()?.Settings.Copy(),DataBindings=AppDataBinding.CopyList(prototype.GetComponent<ModularUINavigationBinding>()?.DataBindings),Navigation=prototype.GetComponent<ModularUINavigationBinding>()?.Navigation?.Copy()??new AppNavigation()});
                }
                if(toolbox)definition.Layout.Name="Untitled Screen";
                AssetDatabase.CreateAsset(definition,directory+"/ScreenDefinition.asset");
                File.WriteAllText(directory+"/Layout.json",definition.Layout.ToJson());
                EditorUtility.SetDirty(definition);AssetDatabase.SaveAssets();AssetDatabase.ImportAsset(directory+"/Layout.json");
                return definition;
            }
            catch
            {
                AssetDatabase.DeleteAsset(directory);throw;
            }
        }
        static bool IsChildSprite(UnityEngine.UI.Image image)
        {
            if(!image||!image.sprite)return false;
            if(image.name=="Material Symbol")return true;
            var parent=image.transform.parent;
            var owner=parent?parent.GetComponent<ModularUIComposite>():null;
            return owner&&owner.ChildImages!=null&&owner.ChildImages.Contains(image);
        }
        static int[] PathTo(Transform root,Transform node)
        {
            var path=new List<int>();
            while(node!=root)
            {if(!node)throw new InvalidOperationException("Control is outside screen.");path.Add(node.GetSiblingIndex());node=node.parent;}
            path.Reverse();return path.ToArray();
        }
        static Transform AtPath(Transform root,int[] indices)
        {foreach(int index in indices){if(index<0||index>=root.childCount)return null;root=root.GetChild(index);}return root;}
    }
}
