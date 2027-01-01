using UnityEngine;
namespace ModularUIEffects
{
    internal static partial class ScreenTemplates
    {
        static void Settings(ScreenLayout l,Rect a)
        {
            var rows=ScreenLayout.In(a,.06f,.02f,.88f,.76f);
            Setting(l,ScreenLayout.Cell(rows,0,1,3,.055f),"Music",ScreenElementKind.Slider);
            Setting(l,ScreenLayout.Cell(rows,1,1,3,.055f),"Sound",ScreenElementKind.Slider);
            Setting(l,ScreenLayout.Cell(rows,2,1,3,.055f),"Notifications",ScreenElementKind.Toggle);
            l.Item(ScreenElementKind.Button,"Save","Save Settings",a,.29f,.83f,.42f,.15f);
        }
    }
}
