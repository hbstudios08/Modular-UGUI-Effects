using UnityEngine;

namespace ModularUIEffects
{
    // Authored identity and metadata only. No lifecycle callbacks.
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class ModularUIReferenceTag : MonoBehaviour
    {
        public string ElementId;
        public UIReferenceSettings Reference;
    }
}
