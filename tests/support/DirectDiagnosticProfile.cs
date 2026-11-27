using System.Collections.Generic;
using SoMRandomizer.config.settings;

// Future direct-combat diagnostics only. Existing accepted ROM recipes retain
// their original profile and hashes; production never compiles this helper.
public static class DirectDiagnosticProfile
{
    public static void Configure(RandoSettings settings)
    {
        settings.set("opStartChar","girl");settings.set("opCharacters","startboth");
        settings.set("opStartLevel","20");settings.set("opStartGold","65535");
    }
    public static void AddSupplies(List<byte> ready)
    {
        DoppelgangerManualProfile.AddSupplies(ready,false);
        // Final native per-element proficiency nibbles, distinct from the
        // C8..CF spell-ownership attributes. Address every physical player.
        var levels=new List<byte>();
        for(byte selector=1;selector<=3;selector++)for(byte attribute=0xC0;attribute<=0xC7;attribute++)
            levels.AddRange(new byte[]{0x39,selector,attribute,0x88});
        ready.InsertRange(ready.Count-3,levels); // Keep the existing final access-door slot replaceable.
    }
}
