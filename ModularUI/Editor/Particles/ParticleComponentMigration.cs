using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    internal static class ParticleComponentMigration
    {
        [MenuItem("GameObject/Modular UI/Separate Legacy Particles", false, 84)]
        static void MoveSelected() => Move(Selection.gameObjects.Select(go=>go.GetComponent<UISpriteEffects>()).Where(e=>e!=null).ToArray());

        [MenuItem("GameObject/Modular UI/Separate Legacy Particles", true)]
        static bool CanMoveSelected() => !Application.isPlaying && Selection.gameObjects.Any(go=>go.GetComponent<UISpriteEffects>()?.Get<ParticleEffect>()!=null);

        internal static void Move(UISpriteEffects[] selection)
        {
            if(Application.isPlaying){EditorUtility.DisplayDialog("Separate Particles","Exit Play Mode first.","OK");return;}
            int moved=0,skipped=0;
            Undo.IncrementCurrentGroup();
            int undo=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Separate Modular UI Particles");
            try
            {
                foreach(var legacy in selection.Distinct())
                {
                    if(legacy==null || EditorUtility.IsPersistent(legacy) || legacy.GetComponent<ModularUIParticles>()!=null ||
                       legacy.modules==null || legacy.modules.Count(m=>m is ParticleEffect)!=1)
                    { skipped++;continue; }
                    var module=legacy.Get<ParticleEffect>();
                    if(module?.settings==null){skipped++;continue;}
                    // Copy before removing the serialized managed reference. Keep the old
                    // texture field and startup preset for API/JSON compatibility.
                    var settings=JsonUtility.FromJson<ParticleSettings>(JsonUtility.ToJson(module.settings));
                    bool wasEnabled=module.enabled && legacy.enabled && !legacy.IsBaked;
                    var standalone=Undo.AddComponent<ModularUIParticles>(legacy.gameObject);
                    if(standalone==null){skipped++;continue;}
                    Undo.RecordObject(standalone,"Copy particle settings");
                    Undo.RecordObject(legacy,"Remove legacy particle module");
                    standalone.settings=settings;
                    standalone.textureOverride=legacy.particleTextureOverride;
                    standalone.playOnEnable=true;
                    standalone.previewInEditor=legacy.previewInEditor && legacy.animateInEditor;
                    standalone.enabled=wasEnabled;
                    legacy.modules.Remove(module);
                    legacy.Refresh();
                    standalone.Refresh();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(legacy);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(standalone);
                    EditorUtility.SetDirty(legacy);EditorUtility.SetDirty(standalone);
                    moved++;
                }
            }
            finally{Undo.CollapseUndoOperations(undo);}
            EditorUtility.DisplayDialog("Separate Particles",
                moved+" object(s) migrated. "+skipped+" skipped (existing standalone component, missing settings, or prefab asset).\n"+
                "Other image effects were not changed. Undo is available.","OK");
        }
    }
}
