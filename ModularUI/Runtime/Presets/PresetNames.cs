using System;
using System.Collections.Generic;
namespace ModularUIEffects
{
    public static class PresetNames
    {
        static readonly Dictionary<string,string> aliases = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            {"RoyalGold","GoldMetallic"},
            {"RoyalSilver","SilverMetallic"},
            {"RoyalPurple","PurpleMetallic"},
            {"RoyalGoldBezel","GoldBezel"},
            {"LegacyMetallicGold","GoldMetallicClassic"},
            {"PlayerTurn","GoldPulsingOutline"},
            {"WinnerGold","GoldRadiantOutline"},
            {"Offline","GrayDimmed"},
            {"Thulla_Amethyst_Background","AmethystBackground"},
            {"Thulla_Amethyst_DangerButton","RubyDangerButton"},
            {"Thulla_Amethyst_InputField","AmethystInputField"},
            {"Thulla_Amethyst_PopupBody","AmethystPanel"},
            {"Thulla_Amethyst_PopupHeading","AmethystHeader"},
            {"Thulla_Amethyst_PrimaryButton","AmethystPrimaryButton"},
            {"Thulla_Amethyst_ProfileBar","AmethystBar"},
            {"Thulla_Amethyst_PurchaseButton","EmeraldButton"},
            {"Thulla_Amethyst_SecondaryButton","AmethystSecondaryButton"},
            {"Thulla_Amethyst_UtilityButton","AmethystUtilityButton"},
            {"Thulla_ChampagneGoldText","ChampagneGoldText"},
            {"Thulla_RoyalBurgundyButton","BurgundyButton"},
            {"Thulla_RoyalPurpleButton","PurpleButton"},
            {"Thulla_RoyalPurpleHeading","PurpleHeading"},
            {"Thulla_RoyalPurplePanel","PurplePanel"},
            {"Generic_Gray_RoyalPanel","Generic_Gray_FramedPanel"},
            {"Generic_Gray_RoyalInput","Generic_Gray_ThinOutline"},
            {"Generic_Gray_RoyalButton","Generic_Gray_SoftBevelButton"},
        };
        public static string Canonical(string name) => name!=null && aliases.TryGetValue(name,out var replacement) ? replacement : name;
    }
}
