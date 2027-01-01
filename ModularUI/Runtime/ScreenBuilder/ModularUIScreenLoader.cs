using UnityEngine;

namespace ModularUIEffects
{
    [DisallowMultipleComponent,RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("UI/Modular UI Screen Loader")]
    public sealed class ModularUIScreenLoader : MonoBehaviour
    {
        public ModularUIScreenDefinition Definition;
        public bool BuildOnEnable=true;
        public RuntimeScreenInstance Instance {get;private set;}
        void OnEnable(){if(Application.isPlaying&&BuildOnEnable&&Instance==null&&Definition)Show();}
        public void Show()=>Load(null);
        public void LoadJson(string json)=>Load(RuntimeScreenLayout.FromJson(json));
        void Load(RuntimeScreenLayout layout)
        {
            if(!Application.isPlaying)return;
            // Validate and construct first; only replace the previous screen after success.
            var next=RuntimeScreenInstance.Build(Definition,(RectTransform)transform,layout);
            Instance?.Dispose();Instance=next;
        }
        public void Clear(){Instance?.Dispose();Instance=null;}
        void OnDestroy()=>Clear();
    }
}
