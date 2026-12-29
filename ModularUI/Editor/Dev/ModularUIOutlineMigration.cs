using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ModularUIEffects
{
    // Never open, load, import, or save a closed scene or prefab.
    internal static class ModularUIOutlineMigration
    {
        static void Backup(string project,string destination,string asset)
        {
            string source=Path.GetFullPath(Path.Combine(project,asset));
            if(!File.Exists(source))throw new IOException("Missing asset: "+asset);
            for(var path=source;path!=project;path=Path.GetDirectoryName(path))
            {
                if(string.IsNullOrEmpty(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                    throw new IOException("Cannot back up linked asset: "+asset);
            }
            string target=Path.Combine(destination,asset);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(source,target,false);
            if(new FileInfo(source).Length!=new FileInfo(target).Length)throw new IOException("Incomplete backup: "+asset);
        }

        internal static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            var stage=PrefabStageUtility.GetCurrentPrefabStage();
            var scene=stage!=null?stage.scene:SceneManager.GetActiveScene();
            string path=stage!=null?stage.assetPath:scene.path;
            if(!scene.IsValid()||!scene.isLoaded||string.IsNullOrEmpty(path)||!path.StartsWith("Assets/",StringComparison.Ordinal))
            {
                EditorUtility.DisplayDialog("Optimize Sliced Outlines","Open a saved project scene or prefab first.","OK");return;
            }
            if(scene.isDirty)
            {
                EditorUtility.DisplayDialog("Optimize Sliced Outlines","Save the current scene or prefab first, so its backup reflects your current work.","OK");return;
            }
            if(stage!=null&&!stage.prefabContentsRoot)return;
            var roots=stage!=null?new[]{stage.prefabContentsRoot}:scene.GetRootGameObjects();
            var candidates=new List<UIBakedSprite>();
            foreach(var root in roots)
                foreach(var tint in root.GetComponentsInChildren<UIBakedSprite>(true))
                {
                    if(!tint||PrefabUtility.IsPartOfModelPrefab(tint))continue;
                    var image=tint.GetComponent<Image>();
                    if(image&&image.fillCenter&&tint.CanOptimizeOutlineCenter(image.sprite))candidates.Add(tint);
                }
            if(candidates.Count==0)
            {
                EditorUtility.DisplayDialog("Optimize Sliced Outlines","No eligible outlines with Fill Center enabled in the current "+(stage!=null?"prefab.":"scene."),"OK");return;
            }
            if(!EditorUtility.DisplayDialog("Optimize Sliced Outlines",
                "Check "+candidates.Count+" candidate outline(s) only in:\n"+path+
                "\n\nBack up this asset, verify stock mask centers, and disable Fill Center where safe. No other scene or prefab will be opened. Changes are Undoable. Review before saving (Prefab Mode may have Auto Save enabled).",
                "Back up and optimize","Cancel"))return;

            string project=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            string backup=null;
            try
            {
                string root=Path.Combine(project,"ModularUIBackups");
                if(Directory.Exists(root)&&(File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new IOException("Backup folder is a link.");
                backup=Path.Combine(root,"SlicedOutlines_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff")+"_"+Guid.NewGuid().ToString("N").Substring(0,8));
                Directory.CreateDirectory(backup);
                Backup(project,backup,path);
                if(File.Exists(Path.Combine(project,path+".meta")))Backup(project,backup,path+".meta");
                File.WriteAllText(Path.Combine(backup,"Restore.txt"),"With Unity closed, restore the relevant file from Assets to its matching project path. This is only a backup of the selected scene or prefab before optimization.");
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Optimize Sliced Outlines","Backup failed. No optimization was applied.\n"+e.Message,"OK");return;
            }

            int count=0;
            var verifiedCenters=new Dictionary<Sprite,bool>();
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Optimize Sliced Outlines");
            try
            {
                foreach(var tint in candidates)
                {
                    if(!tint)continue;
                    var image=tint.GetComponent<Image>();
                    if(!image)continue;
                    Undo.RecordObjects(new UnityEngine.Object[]{tint,image},"Optimize Sliced Outline");
                    if(SlicedOutlineOptimizer.TryOptimize(tint,verifiedCenters))count++;
                }
                if(count>0)EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(group);
            }
            catch(Exception e)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Optimize Sliced Outlines","Stopped and reverted recorded changes.\n"+e.Message+"\nBackup: "+backup,"OK");return;
            }
            SceneView.RepaintAll();
            EditorUtility.DisplayDialog("Optimize Sliced Outlines",
                "Optimized "+count+" of "+candidates.Count+" candidate(s) in the current "+(stage!=null?"prefab.":"scene.")+
                "\nNo other assets were opened. Review the result and save if satisfied.\nBackup: "+backup,"OK");
        }
    }
}
