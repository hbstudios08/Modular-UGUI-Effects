using UnityEngine;
namespace ModularUIEffects
{
    internal static partial class ScreenTemplates
    {
        static void MainMenu(ScreenLayout l,Rect a,bool portrait)
        {
            l.Item(ScreenElementKind.Title,"Welcome","Welcome",a,.10f,.015f,.8f,.17f);
            var area=ScreenLayout.In(a,portrait? .12f:.17f,.22f,portrait? .76f:.66f,.72f);
            var names=new[]{"Play","Multiplayer","Profile","Settings"};
            for(int i=0;i<names.Length;i++)
                l.Add(ScreenElementKind.Button,"Content",names[i],names[i],ScreenLayout.Cell(area,i,portrait?1:2,portrait?4:2,.08f));
        }
    }
}
