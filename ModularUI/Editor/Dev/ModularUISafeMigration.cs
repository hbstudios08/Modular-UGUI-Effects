using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ModularUISprites
{
    internal static class ModularUISafeMigration
    {
        const string AtlasFolder="Assets/ModularUIAtlases";

        static void CopyDirectory(string source,string destination)
        {
            // Do not follow links to other locations while making a backup.
            if((File.GetAttributes(source)&FileAttributes.ReparsePoint)!=0)throw new IOException("Cannot safely back up a linked directory: "+source);
            Directory.CreateDirectory(destination);
            foreach(var file in Directory.GetFiles(source))
            {
                if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new IOException("Cannot safely back up a linked file: "+file);
                string copy=Path.Combine(destination,Path.GetFileName(file));
                File.Copy(file,copy,false);
                if(new FileInfo(copy).Length!=new FileInfo(file).Length)throw new IOException("Incomplete backup: "+file);
            }
            foreach(var directory in Directory.GetDirectories(source))
                CopyDirectory(directory,Path.Combine(destination,Path.GetFileName(directory)));
        }

        internal static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)return;
            int choice=EditorUtility.DisplayDialogComplex("Safe Migration",
                "Back up the existing default atlas folder and matching .meta file outside Assets, then create missing reusable shape masks and register them in the default atlases.\n\nDefault: retain all existing PNGs, scenes, prefabs, custom presets and toolkit scripts. Original mask finishes are automatically recognized in the Inspector from the existing source reference; no scene/prefab rewrite is required. Atlas assets may be updated.\n\nOptional: Migrate + optimize circles also rewrites existing stock circular PNGs at 256 px. Custom edits to those stock PNGs will be replaced, but their paths and metadata are retained and backed up.",
                "Back up and migrate","Cancel","Migrate + optimize circles");
            if(choice==1)return;
            bool optimizeCircles=choice==2;
            string backup=null;
            try
            {
                string project=Path.GetDirectoryName(Application.dataPath);
                string root=Path.Combine(project,"ModularUIBackups");
                if(Directory.Exists(root)&&(File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new IOException("Backup folder is a link.");
                backup=Path.Combine(root,"ShapeStyle_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff")+"_"+Guid.NewGuid().ToString("N").Substring(0,8));
                Directory.CreateDirectory(backup);
                Directory.CreateDirectory(Path.Combine(backup,"Assets"));
                string atlas=Path.Combine(project,AtlasFolder);
                if(Directory.Exists(atlas))CopyDirectory(atlas,Path.Combine(backup,AtlasFolder));
                if(File.Exists(atlas+".meta"))
                {
                    if((File.GetAttributes(atlas+".meta")&FileAttributes.ReparsePoint)!=0)throw new IOException("Atlas folder metadata is a link.");
                    string metaCopy=Path.Combine(backup,AtlasFolder+".meta");
                    File.Copy(atlas+".meta",metaCopy,false);
                    if(new FileInfo(metaCopy).Length!=new FileInfo(atlas+".meta").Length)throw new IOException("Incomplete atlas metadata backup.");
                }
                File.WriteAllText(Path.Combine(backup,"Migration.txt"),
                    "Existing Assets/ModularUIAtlases files and metadata before migration.\n"+
                    "This is an atlas-folder backup, not a complete project backup. To restore, close Unity and restore the saved atlas folder and .meta; do not delete newer sprites that other scenes may reference.\n"+
                    "No scenes or prefabs are edited by the migration.");
            }
            catch(Exception e)
            {
                Debug.LogError("Modular UI migration stopped before changing assets: "+e);
                EditorUtility.DisplayDialog("Safe Migration","Backup failed. No assets were changed.\n"+e.Message,"OK");return;
            }
            DefaultUIAtlasCreator.CreateForMigration(backup,optimizeCircles);
        }
    }
}
