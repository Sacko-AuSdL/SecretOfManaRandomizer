using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;

namespace SoMRandomizer.processing.hacks.openworld
{
    /// <summary>Install the accepted Watts crafting implementation for opted-in Open World seeds.</summary>
    public sealed class WeaponCrafting : RandoProcessor
    {
        protected override string getName() { return "Weapon Crafting"; }
        protected override bool process(byte[] original, byte[] output, string seed, RandoSettings settings, RandoContext context)
        {
            if (!settings.getBool(OpenWorldSettings.PROPERTYNAME_WEAPON_CRAFTING)) return false;
            WeaponCraftingNative.InstallCrystalRuntime(original, output, seed, settings, context);
            return true;
        }
    }
}
