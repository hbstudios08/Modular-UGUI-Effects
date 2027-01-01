using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class ModularUIRuntimeDesigner
    {
        const string ScalePreference="ModularUI.RuntimeDesigner.UiScale";
        bool scaleDirty;
        float frameScale;
        Rect frameSafeArea;

        void LoadDesignerScale()
        {
            UiScale=Mathf.Clamp(Finite(PlayerPrefs.GetFloat(ScalePreference,UiScale),1),.5f,3f);
            frameScale=0;
        }
        void SaveDesignerScale()
        {
            if(!scaleDirty)return;
            PlayerPrefs.SetFloat(ScalePreference,UiScale);
            PlayerPrefs.Save();
            scaleDirty=false;
        }
        static float MaxScale(Rect safe)=>Mathf.Clamp(Mathf.Min(safe.width/320f,safe.height/210f),.5f,3f);
        float DesignerScaleForFrame(out Rect safe)
        {
            if(frameScale<=0||Event.current.type==EventType.Layout)
            {
                frameSafeArea=Screen.safeArea;
                if(frameSafeArea.width<=0||frameSafeArea.height<=0)frameSafeArea=new Rect(0,0,Screen.width,Screen.height);
                frameScale=Mathf.Clamp(Finite(UiScale,1),.5f,MaxScale(frameSafeArea));
            }
            safe=frameSafeArea;
            return frameScale;
        }
        void SetDeviceScale(float value,Rect safe)
        {
            value=Mathf.Clamp(value,.5f,MaxScale(safe));
            if(Mathf.Abs(value-UiScale)<.001f)return;
            UiScale=value;
            scaleDirty=true;
        }
        void DrawScaleFooter(Rect area,float scale,Rect safe)
        {
            bool compact=area.width<632;
            float width=compact?area.width:320;
            float x=area.xMax-width;
            float y=area.y+2;
            var row=new Rect(x,y,width,28);
            float max=MaxScale(safe);
            GUI.Label(new Rect(row.x,row.y,65,row.height),"UI "+Mathf.RoundToInt(scale*100)+"%");
            if(GUI.Button(new Rect(row.x+65,row.y,30,row.height),"−"))SetDeviceScale(scale-.1f,safe);
            bool enabled=GUI.enabled;
            GUI.enabled=enabled&&max>.501f;
            float next=GUI.HorizontalSlider(new Rect(row.x+101,row.y+8,Mathf.Max(1,row.width-195),20),scale,.5f,Mathf.Max(.501f,max));
            GUI.enabled=enabled;
            if(Mathf.Abs(next-scale)>.001f)SetDeviceScale(next,safe);
            if(GUI.Button(new Rect(row.xMax-88,row.y,30,row.height),"+"))SetDeviceScale(scale+.1f,safe);
            if(GUI.Button(new Rect(row.xMax-54,row.y,54,row.height),"Reset"))SetDeviceScale(1,safe);
            GUI.Label(compact?new Rect(area.x,area.y+30,area.width,22):new Rect(area.x+4,area.y+4,Mathf.Max(1,area.width-width-12),25),status);
            if(Event.current.rawType==EventType.MouseUp)SaveDesignerScale();
        }
    }
}
