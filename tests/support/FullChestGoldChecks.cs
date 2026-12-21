using System;
using System.Linq;
using System.Reflection;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.hacks.openworld;
public static class FullChestGoldChecks
{
    static void Install(byte[] rom,int offset,int setting,bool vanilla)
    {
        var c=new RandoContext{workingOffset=offset};
        typeof(DropOnlyConsumables).GetMethod("InstallGoldRewards",BindingFlags.NonPublic|BindingFlags.Static)
            .Invoke(null,new object[]{rom,c,setting*50,vanilla});
    }
    static void Check(byte[] rom,int species,int cache,int initial,int reward)
    {
        var m=new SpellShuffleMachine(rom){P=0,A=250,X=species*5,Y=0x44,DB=0x7e,DP=0x300,S=0x1ef,EmulateMathHardware=true};
        m.Write(0x7e0440,cache,1);m.Write(0x7ecc6a,initial,3);m.Write(0x7e03a2,1,1);
        m.Run(0xc8e1de,true);
        int balance=m.Read(0x7ecc6a,3), cap=Math.Min(9999999,initial+reward);
        if(balance!=cap||m.S!=0x1ef||m.Read(0x7e0440,1)!=cache||m.Read(0x7ecf0f,1)!=0)
            throw new Exception(string.Format("Wallet: case species={0:X} cache={1} expected {2} got {3} @ {4:X}",species,cache,cap,balance,m.PC));
        string digits=reward.ToString(System.Globalization.CultureInfo.InvariantCulture);
        int start=0x7efe01;
        for(int i=0;i<digits.Length;i++)
            if(m.Read(start+i,1)!=0xb5+digits[i]-'0')throw new Exception("Banner digit mismatch at "+i+" for "+reward);
        for(int i=0;rom[0x6294+i]!=0;i++)
            if(m.Read(start+digits.Length+i,1)!=rom[0x6294+i])throw new Exception("Native banner suffix changed");
    }
    public static void Run(byte[] stockRom)
    {
        var original = new byte[0x400000];
        Array.Copy(stockRom, original, stockRom.Length);
        int cases = 0;
        foreach (bool vanilla in new[] { true, false })
        foreach (int setting in new[] { 1, 2, 5, 6, 100, 255 })
        {
            var rom = (byte[])original.Clone();
            const int purchaseSelectorSpecies = 0x0B;
            // This generated raw stat differs from the scaled cache. The chest's
            // drop-row index is also the native wallet purchase selector ($0037).
            rom[0x101C00 + 29 * purchaseSelectorSpecies] = 99;
            Install(rom, 0x3C1000, setting, vanilla);
            Check(rom, purchaseSelectorSpecies, vanilla ? 85 : 98, 10000, setting * 50 * 99);
            Check(rom, purchaseSelectorSpecies, vanilla ? 85 : 98, 9999990, setting * 50 * 99);
            Check(rom, 0, vanilla ? 85 : 0, 6, setting * 50);
            cases += 3;
        }

        foreach (int index in new[] { 0, 0x37 })
        {
            var rom = (byte[])original.Clone();
            Install(rom, 0x3C1000, 255, true);
            var m = new SpellShuffleMachine(rom) { P = 0, A = 123, X = index, DP = 0x300 };
            m.Write(0x7ECC6A, 1000, 3);
            m.Run(0xC039CF);
            if (m.Read(0x7ECC6A, 3) != (index == 0 ? 1123 : 877))
                throw new Exception("Native wallet caller changed");
        }
        Console.WriteLine("{0} chest reward and banner assertions passed, plus native purchase and ordinary credit.", cases);
    }
}
