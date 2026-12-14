using SoMRandomizer.config.settings;using SoMRandomizer.processing.common;using SoMRandomizer.processing.openworld;
// Captures the real production pipeline; never removes processors or installs diagnostics.
public sealed class WeaponCraftingProductionGenerator:OpenWorldGenerator
{
 public RandoContext Context;
 protected override void generate(byte[] original,byte[] output,string seed,RandoSettings settings,RandoContext context){Context=context;base.generate(original,output,seed,settings,context);}
}
