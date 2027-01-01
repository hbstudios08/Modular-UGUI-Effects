using UnityEngine;
namespace ModularUIEffects
{
    internal static partial class ScreenTemplates
    {
        static void Leaderboard(ScreenLayout l,Rect a)
        {
            for(int i=0;i<5;i++)
                Row(l,ScreenLayout.Cell(a,i,1,5,.035f),(i+1)+". Player","View");
        }
    }
}
