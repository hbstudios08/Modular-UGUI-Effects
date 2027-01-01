using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ModularUIEffects
{
    internal sealed partial class ModularUICreateMenu
    {
        static Transform PrepareAppScene(GameObject context,Vector2 designSize)
        {
            var scene=context?context.scene:SceneManager.GetActiveScene();
            bool hadCanvas=context||Resources.FindObjectsOfTypeAll<Canvas>().Any(c=>c&&c.gameObject.scene==scene&&c.isRootCanvas&&c.isActiveAndEnabled);
            var target=Parent(context);
            if(!hadCanvas)
            {
                var scaler=target.GetComponent<CanvasScaler>();
                if(scaler){Undo.RecordObject(scaler,"Configure App Canvas");scaler.referenceResolution=new Vector2(Mathf.Max(1,designSize.x),Mathf.Max(1,designSize.y));}
            }
            var camera=Resources.FindObjectsOfTypeAll<Camera>().FirstOrDefault(c=>c&&c.gameObject.scene.IsValid()&&c.gameObject.scene.isLoaded&&c.isActiveAndEnabled);
            if(!camera)
            {
                var node=new GameObject("Main Camera",typeof(Camera));
                SceneManager.MoveGameObjectToScene(node,scene);Undo.RegisterCreatedObjectUndo(node,"Create App Camera");
                node.tag="MainCamera";node.transform.position=new Vector3(0,0,-10);
                camera=node.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=5;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.08f,.08f,.10f,1);
                if(!Resources.FindObjectsOfTypeAll<AudioListener>().Any(a=>a&&a.gameObject.scene.IsValid()&&a.gameObject.scene.isLoaded&&a.isActiveAndEnabled))Undo.AddComponent<AudioListener>(node);
            }
            var canvas=target.GetComponentInParent<Canvas>().rootCanvas;
            if(canvas.renderMode==RenderMode.ScreenSpaceCamera&&!canvas.worldCamera)
            {Undo.RecordObject(canvas,"Assign App Camera");canvas.worldCamera=camera;}
            EnsureEventSystem(scene);
            // The existing scene helper creates correctly configured input modules on new systems.
            // Repair a present system only if it has no input module; keep configured systems intact.
            var system=Resources.FindObjectsOfTypeAll<EventSystem>().FirstOrDefault(x=>x&&x.gameObject.scene.IsValid()&&x.gameObject.scene.isLoaded&&x.isActiveAndEnabled);
            if(system&&system.GetComponents<BaseInputModule>().Length==0)
            {
#if ENABLE_INPUT_SYSTEM
                var inputType=System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if(inputType!=null)
                {
                    var module=Undo.AddComponent(system.gameObject,inputType);
                    inputType.GetMethod("AssignDefaultActions",System.Type.EmptyTypes)?.Invoke(module,null);
                    return target;
                }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
                Undo.AddComponent<StandaloneInputModule>(system.gameObject);
#else
                Debug.LogWarning("Modular UI: assign a compatible EventSystem input module.",system);
#endif
            }
            return target;
        }
    }
}
