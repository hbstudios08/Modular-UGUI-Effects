using UnityEngine;
namespace ModularUIEffects
{
    internal static partial class ScreenTemplates
    {
        static void Login(ScreenLayout l,Rect a,bool portrait)
        {
            var card=ScreenLayout.In(a,portrait? .06f:.25f,.02f,portrait? .88f:.5f,.96f);
            l.Add(ScreenElementKind.Panel,"Content","Login Panel","",card);
            l.Item(ScreenElementKind.Title,"Sign In Title","Sign in",card,.09f,.035f,.82f,.16f);
            l.Item(ScreenElementKind.Input,"Email","Email address",card,.09f,.23f,.82f,.16f);
            l.Item(ScreenElementKind.Password,"Password","Password",card,.09f,.43f,.82f,.16f);
            l.Item(ScreenElementKind.Button,"Sign In","Sign in",card,.09f,.64f,.82f,.16f);
            l.Item(ScreenElementKind.Button,"Forgot Password","Forgot password?",card,.18f,.83f,.64f,.13f);
        }
    }
}
