using UnityEngine;
namespace ModularUIEffects
{
    internal static partial class ScreenTemplates
    {
        static void Profile(ScreenLayout l,Rect a,bool portrait)
        {
            var card=ScreenLayout.In(a,portrait? .07f:.2f,.045f,portrait? .86f:.6f,.91f);
            l.Add(ScreenElementKind.Panel,"Content","Profile Card","",card);
            l.Item(ScreenElementKind.Title,"Player Name","Player name",card,.08f,.06f,.84f,.2f);
            l.Item(ScreenElementKind.Label,"Level","Level 1",card,.08f,.3f,.84f,.14f);
            l.Item(ScreenElementKind.Label,"Statistics","Wins: 0    |    Games: 0",card,.08f,.49f,.84f,.17f);
            l.Item(ScreenElementKind.Button,"Edit Profile","Edit Profile",card,.22f,.76f,.56f,.16f);
        }
    }
}
