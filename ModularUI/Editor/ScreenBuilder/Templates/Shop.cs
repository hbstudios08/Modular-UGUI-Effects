using UnityEngine;
namespace ModularUIEffects
{
    internal static partial class ScreenTemplates
    {
        static void Shop(ScreenLayout l,Rect a,bool portrait)
        {
            for(int i=0;i<3;i++)
            {
                var c=ScreenLayout.Cell(a,i,portrait?1:3,portrait?3:1,.045f);
                l.Add(ScreenElementKind.Panel,"Content","Offer "+(i+1),"",c);
                l.Item(ScreenElementKind.Title,"Offer Title",new[]{"Starter","Popular","Premium"}[i],c,.05f,.06f,.9f,.24f);
                l.Item(ScreenElementKind.Label,"Offer Amount",new[]{"500 Coins","1,000 Coins","5,000 Coins"}[i],c,.05f,.34f,.9f,.26f);
                l.Item(ScreenElementKind.Button,"Buy","Buy",c,.12f,.68f,.76f,.25f);
            }
        }
    }
}
