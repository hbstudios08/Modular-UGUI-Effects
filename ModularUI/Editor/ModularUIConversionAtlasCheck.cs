using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    internal static class ModularUIConversionAtlasCheck
    {
        static string Missing()
        {
            bool normal = BakedAtlasPicker.Discover(false).Count > 0;
            bool masks = BakedAtlasPicker.Discover(true).Count > 0;
            if (!normal && !masks) return "Normal sprite and baked mask atlases";
            if (!normal) return "Normal sprite atlas";
            if (!masks) return "Baked mask atlas";
            return null;
        }

        internal static bool Ensure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return false;
            var missing = Missing();
            if (missing == null) return true;
            int choice = EditorUtility.DisplayDialogComplex("Modular UI Atlas Setup",
                missing + " missing or empty. Create the default buttons, panels, circles, fields and outlines (normal sprites and baked masks) before conversion? Existing artwork is preserved.",
                "Create and Convert", "Cancel", "Convert Without Atlases");
            if (choice == 1) return false;
            if (choice == 2) return true;
            var selection = Selection.objects;
            var active = Selection.activeObject;
            bool invoked = false;
            try
            {
                ModularUISprites.DefaultUIAtlasCreator.Create();
                invoked = true;
            }
            finally
            {
                Selection.objects = selection;
                if (active) Selection.activeObject = active;
            }
            missing = Missing();
            if (invoked && missing == null) return true;
            return EditorUtility.DisplayDialog("Atlas Setup Incomplete",
                (invoked ? (missing ?? "Atlas creation could not be confirmed") : "Default atlas creator is unavailable") +
                ". Check the Console or Sprite Generator. Continue conversion without complete atlases?",
                "Convert Anyway", "Cancel");
        }
    }
}
