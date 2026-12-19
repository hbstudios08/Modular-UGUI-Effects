using UnityEditor;

namespace ModularUIEffects
{
    public static class ModularUITextMenu
    {
        [MenuItem("GameObject/Modular UI/Text (TMP)", false, 23)]
        public static void CreateText(MenuCommand command)
        {
            ModularUICreateMenu.TextMenu(command);
        }
    }
}
