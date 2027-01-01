using System;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    // Editor-only drawing state. No scene objects, components, serialized poses or callbacks.
    internal sealed class ScreenDesignerAnimationPreview : IDisposable
    {
        internal struct Pose
        {
            public float Scale,Alpha,Rotation;
            public Vector2 Offset;
            public static Pose Identity=>new Pose{Scale=1,Alpha=1};
            public Matrix4x4 Matrix(Vector2 pivot,float canvasScale)
            {
                // Runtime UI coordinates are Y-up; IMGUI is Y-down.
                var shift=new Vector2(Offset.x,-Offset.y)*canvasScale;
                return Matrix4x4.Translate(new Vector3(pivot.x+shift.x,pivot.y+shift.y,0))*
                    Matrix4x4.TRS(Vector3.zero,Quaternion.Euler(0,0,-Rotation),new Vector3(Scale,Scale,1))*
                    Matrix4x4.Translate(new Vector3(-pivot.x,-pivot.y,0));
            }
        }

        ScreenLayout layout;
        ScreenElement target; // null means entire screen
        ScreenElementEffects settings;
        Action repaint;
        double started,nextRepaint;
        public bool Playing=>settings!=null;
        public bool ScreenPlaying=>Playing&&target==null;
        public bool Targets(ScreenElement element)=>Playing&&ReferenceEquals(target,element);
        static float Finite(float value,float fallback)=>float.IsNaN(value)||float.IsInfinity(value)?fallback:value;

        public void Start(ScreenLayout draft,ScreenElement element,ScreenElementEffects fx,Action redraw)
        {
            Stop();
            if(draft==null||fx==null||EditorApplication.isPlayingOrWillChangePlaymode)return;
            layout=draft;target=element;settings=fx.Copy();repaint=redraw;
            settings.Duration=Mathf.Max(.01f,Finite(settings.Duration,.3f));
            settings.Delay=Mathf.Max(0,Finite(settings.Delay,0));
            settings.LoopInterval=Mathf.Max(0,Finite(settings.LoopInterval,.3f));
            settings.StartScale=Mathf.Clamp(Finite(settings.StartScale,.8f),0,2);
            settings.PulseAmount=Mathf.Clamp(Finite(settings.PulseAmount,.1f),0,.8f);
            settings.ShakeAmount=Mathf.Max(0,Finite(settings.ShakeAmount,12));
            settings.ShakeCycles=Mathf.Clamp(settings.ShakeCycles,1,10);
            settings.RotationAngle=Finite(settings.RotationAngle,-20);
            settings.SlideOffset=new Vector2(Finite(settings.SlideOffset.x,0),Finite(settings.SlideOffset.y,-80));
            started=EditorApplication.timeSinceStartup;nextRepaint=started;
            EditorApplication.update+=Tick;repaint?.Invoke();
        }
        public void Validate(ScreenLayout draft,int selected)
        {
            if(!Playing)return;
            if(!ReferenceEquals(layout,draft)||(target!=null&&(selected<0||selected>=draft.Elements.Count||
                !ReferenceEquals(target,draft.Elements[selected])||target.Effects==null||
                target.Effects.Animation==ScreenEffectMode.Disable||
                (target.Effects.Animation==ScreenEffectMode.Keep&&(!target.Effects.HadAnimator||!target.Effects.AnimatorEnabled)))))
                Stop();
        }
        void Tick()
        {
            if(!Playing)return;
            double now=EditorApplication.timeSinceStartup;
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||
                (!settings.Loop&&now-started>=settings.Delay+settings.Duration))
            {Stop();return;}
            // Repaint only while playing, at most 60 times per second.
            if(now>=nextRepaint){nextRepaint=now+1.0/60;repaint?.Invoke();}
        }
        public void Stop()
        {
            EditorApplication.update-=Tick;
            var redraw=repaint;
            layout=null;target=null;settings=null;repaint=null;
            redraw?.Invoke();
        }
        public void Dispose()=>Stop();
        public Pose Current()
        {
            if(!Playing)return Pose.Identity;
            double elapsed=Math.Max(0,EditorApplication.timeSinceStartup-started-settings.Delay);
            if(settings.Loop)elapsed%=(double)settings.Duration+Math.Max(1.0/60,settings.LoopInterval);
            return Sample(settings,Mathf.Clamp01((float)(elapsed/settings.Duration)));
        }
        // Mirrors ModularUIAnimator.Apply for a forward animation.
        internal static Pose Sample(ScreenElementEffects fx,float progress)
        {
            float t=Mathf.Clamp01(progress), eased=ModularUIAnimator.EvaluateEase(fx.Ease,t);
            var pose=Pose.Identity;
            switch(fx.AnimationPreset)
            {
                case UIAnimationPreset.Scale:pose.Scale=Mathf.Lerp(fx.StartScale,1,eased);break;
                case UIAnimationPreset.Pop:pose.Scale=Mathf.LerpUnclamped(fx.StartScale,1,BackOut(t));break;
                case UIAnimationPreset.Bounce:pose.Scale=Mathf.Lerp(fx.StartScale,1,BounceOut(t));break;
                case UIAnimationPreset.Pulse:pose.Scale=1+fx.PulseAmount*Mathf.Sin(Mathf.PI*t);break;
                case UIAnimationPreset.Slide:pose.Offset=fx.SlideOffset*(1-eased);break;
                case UIAnimationPreset.Shake:pose.Offset=Vector2.right*(fx.ShakeAmount*Mathf.Sin(t*fx.ShakeCycles*2*Mathf.PI)*Mathf.Sin(t*Mathf.PI));break;
                case UIAnimationPreset.Rotate:pose.Rotation=fx.RotationAngle*(1-eased);break;
            }
            bool feedback=fx.AnimationPreset==UIAnimationPreset.Pulse||fx.AnimationPreset==UIAnimationPreset.Shake;
            if(fx.AnimationPreset==UIAnimationPreset.Fade||(fx.FadeWithMotion&&!feedback))pose.Alpha=eased;
            return pose;
        }
        static float BackOut(float t)
        {
            if(t<=0||t>=1)return Mathf.Clamp01(t);
            float x=t-1;return 1+2.70158f*x*x*x+1.70158f*x*x;
        }
        static float BounceOut(float t)
        {
            const float n=7.5625f,d=2.75f;
            if(t<1/d)return n*t*t;
            if(t<2/d){t-=1.5f/d;return n*t*t+.75f;}
            if(t<2.5f/d){t-=2.25f/d;return n*t*t+.9375f;}
            t-=2.625f/d;return n*t*t+.984375f;
        }
        public void DrawControls(ScreenLayout draft,ScreenElement element,ScreenElementEffects fx,Action redraw)
        {
            EditorGUILayout.BeginHorizontal();
            using(new EditorGUI.DisabledScope(draft==null||EditorApplication.isPlayingOrWillChangePlaymode))
                if(GUILayout.Button(element==null?"Preview Screen Entrance":"Play Preview"))Start(draft,element,fx,redraw);
            using(new EditorGUI.DisabledScope(!Playing))
                if(GUILayout.Button("Stop Preview"))Stop();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Preview only · scene and layout stay unchanged",EditorStyles.wordWrappedMiniLabel);
        }
    }
}
