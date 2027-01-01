using UnityEngine;

namespace ModularUIEffects
{
    // Data marker used to transfer exact button identity through native prefab export.
    // It never invokes navigation by itself; the app controller owns listeners.
    [DisallowMultipleComponent]
    public sealed class ModularUINavigationBinding : MonoBehaviour
    {
        public AppNavigation Navigation=new AppNavigation();
        public System.Collections.Generic.List<AppDataBinding> DataBindings=new System.Collections.Generic.List<AppDataBinding>();
    }
}
