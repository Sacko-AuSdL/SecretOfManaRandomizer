using System;
using System.Collections.Generic;
using System.Linq;
using SoMRandomizer.processing.common;

namespace SoMRandomizer.processing.openworld
{
    // Shared policy for the native Watts/runtime implementation. No seed RNG,
    // weapon-upgrade price setting, equipped form, or character role owns this data.
    public static class WeaponCraftingRules
    {
        public const int WeaponCount=8, AttributeCount=5, PointLimit=5;
        public const int InfusionPrice=5000, AttributeCap=99;
        public const int PayloadLength=48, SaveOffset=0x2D0, SaveLength=64;
        public static int AttributePrice(int alreadyAllocated)
        {
            switch(alreadyAllocated){case 0:return 500;case 1:return 1000;case 2:return 2000;case 3:return 3000;case 4:return 5000;default:throw new ArgumentOutOfRangeException("alreadyAllocated");}
        }
        // Spell-family order, not menu order or weapon-element bit order.
        public static byte SeedFlag(byte element)
        {
            switch(element){case 0x81:return EventFlags.EARTH_SEED;case 0x82:return EventFlags.WATER_SEED;case 0x83:return EventFlags.FIRE_SEED;case 0x84:return EventFlags.LIGHT_SEED;case 0x85:return EventFlags.WIND_SEED;case 0x86:return EventFlags.DARK_SEED;case 0x87:return EventFlags.MOON_SEED;case 0x88:return EventFlags.DRYAD_SEED;default:throw new ArgumentOutOfRangeException("element");}
        }
        public static byte ElementBit(byte element)
        {
            switch(element){case 0:return 0;case 0x81:return 1;case 0x82:return 4;case 0x83:return 8;case 0x84:return 32;case 0x85:return 2;case 0x86:return 16;case 0x87:return 64;case 0x88:return 128;default:throw new ArgumentOutOfRangeException("element");}
        }
        // Call only from the opt-in runtime stage, after WeaponRandomizer has
        // published its optional permanent-element table. Preserve type flags,
        // species damage, power, accuracy, unrelated status and other table bytes.
        public static void PrepareNativeTables(byte[] rom,int generatedElementTable=-1)
        {
            const int start=0x101000,length=8*9*12;
            if(rom==null||rom.Length<start+length||generatedElementTable < -1 ||
                generatedElementTable>=0&&(generatedElementTable<0x200000||generatedElementTable>rom.Length-72))
                throw new ArgumentException("Invalid crafting table ownership.");
            for(int form=0;form<72;form++){
                int at=start+form*12;rom[at+1]=0;rom[at+2]&=0xFC;
                // Native weapon status payload, not the temporary Saber status.
                // Remove elemental slow/stun/stone/snowman/poison/engulf only.
                // Confusion and independent weapon accuracy/species/type fields survive.
                int status=(rom[at+9]|rom[at+10]<<8)&~0x6454;
                rom[at+9]=(byte)status;rom[at+10]=(byte)(status>>8);
            }
            if(generatedElementTable>=0)Array.Clear(rom,generatedElementTable,72);
        }
        public static ushort WorldFingerprint(ushort nativeChecksum,byte slotGeneration,byte latestGeneration)
        {return unchecked((ushort)(nativeChecksum-slotGeneration-latestGeneration));}
        public enum Result { Success, InvalidSelection, NoPoints, InsufficientGold, SeedNotSealed, NoSurvivingSpell, NothingToReset, Unchanged }
        public sealed class Weapon
        {
            readonly byte[] points=new byte[AttributeCount];
            public byte Element {get;private set;}
            public int Points(int attribute){if(attribute<0||attribute>=AttributeCount)throw new ArgumentOutOfRangeException("attribute");return points[attribute];}
            public int Allocated {get{return points.Sum(p=>(int)p);}}
            public int Remaining(int forgedRank){if(forgedRank<0||forgedRank>8)throw new ArgumentOutOfRangeException("forgedRank");return Math.Max(0,Math.Min(PointLimit,forgedRank)-Allocated);}
            // Checks precede either mutation. Cancellation is represented by not
            // executing a transaction, never by charging then attempting rollback.
            public Result Add(int attribute,int forgedRank,ref int gold)
            {
                if(attribute<0||attribute>=AttributeCount||forgedRank<0||forgedRank>8)return Result.InvalidSelection;
                if(Remaining(forgedRank)==0)return Result.NoPoints;
                int price=AttributePrice(Allocated);if(gold<price)return Result.InsufficientGold;
                points[attribute]++;gold-=price;return Result.Success;
            }
            public Result Infuse(byte element,bool seedSealed,bool survivingJoinedSpell,ref int gold)
            {
                if(element<0x81||element>0x88)return Result.InvalidSelection;
                if(Element==element)return Result.Unchanged;
                if(!seedSealed)return Result.SeedNotSealed;
                if(!survivingJoinedSpell)return Result.NoSurvivingSpell;
                if(gold<InfusionPrice)return Result.InsufficientGold;
                Element=element;gold-=InfusionPrice;return Result.Success;
            }
            public int Apply(int freshlyCalculatedAttribute,int attribute){return Math.Max(1,Math.Min(AttributeCap,freshlyCalculatedAttribute+Points(attribute)));}
            public byte AttackElement(byte temporarySaber){return temporarySaber!=0?temporarySaber:ElementBit(Element);}
            internal void Read(byte[] data,int at){Array.Copy(data,at,points,0,AttributeCount);Element=data[at+5];}
            internal void Write(byte[] data,int at){Array.Copy(points,0,data,at,AttributeCount);data[at+5]=Element;}
        }
        public sealed class State
        {
            readonly Weapon[] weapons=Enumerable.Range(0,WeaponCount).Select(n=>new Weapon()).ToArray();
            public Weapon this[int weapon]{get{if(weapon<0||weapon>=WeaponCount)throw new ArgumentOutOfRangeException("weapon");return weapons[weapon];}}
            public byte[] Payload(){var data=new byte[PayloadLength];for(int w=0;w<WeaponCount;w++)weapons[w].Write(data,w*6);return data;}
            public static State FromPayload(byte[] data)
            {
                if(data==null||data.Length!=PayloadLength)throw new ArgumentException("Invalid crafting payload length.");
                for(int w=0;w<WeaponCount;w++){
                    int sum=0;for(int a=0;a<5;a++){int n=data[w*6+a];if(n>PointLimit)throw new ArgumentException("Invalid crafting point.");sum+=n;}
                    byte element=data[w*6+5];if(sum>PointLimit||element!=0&&(element<0x81||element>0x88))throw new ArgumentException("Invalid crafting state.");
                }
                var result=new State();for(int w=0;w<WeaponCount;w++)result[w].Read(data,w*6);return result;
            }
        }
        // The planned runtime must compile this surviving-entry API into learned-bit
        // tests. The runtime caller must check current recruitment, not whether
        // a character can eventually be found somewhere in the seed.
        public static bool CanInfuse(RandoContext c,byte element,IEnumerable<int> joined,IEnumerable<string> spirits,bool manaMagicUnlocked)
        {SeedFlag(element);return joined.Any(slot=>slot>=0&&slot<3&&SpellAvailability.CanCastElement(c,slot,element,spirits,manaMagicUnlocked));}
        // Native +$000..$2BB and music +$2BC..$2C5 remain untouched. This codec
        // validates an independent world fingerprint and a seed-specific tag.
        public static byte[] Encode(State state,ushort worldFingerprint,uint seedTag)
        {
            var bytes=new byte[SaveLength];bytes[0]=0x57;bytes[1]=0x43;bytes[2]=1;
            Array.Copy(state.Payload(),0,bytes,4,PayloadLength);
            bytes[52]=(byte)worldFingerprint;bytes[53]=(byte)(worldFingerprint>>8);
            for(int i=0;i<4;i++)bytes[54+i]=(byte)(seedTag>>(i*8));
            ushort crc=Crc(bytes,58);bytes[58]=(byte)crc;bytes[59]=(byte)(crc>>8);bytes[60]=(byte)~bytes[58];bytes[61]=(byte)~bytes[59];return bytes;
        }
        public static State Decode(byte[] bytes,ushort worldFingerprint,uint seedTag)
        {
            if(bytes==null||bytes.Length!=SaveLength||bytes[0]!=0x57||bytes[1]!=0x43||bytes[2]!=1||bytes[3]!=0||bytes[62]!=0||bytes[63]!=0)return new State();
            if(bytes[52]!=(byte)worldFingerprint||bytes[53]!=(byte)(worldFingerprint>>8))return new State();
            for(int i=0;i<4;i++)if(bytes[54+i]!=(byte)(seedTag>>(i*8)))return new State();
            ushort crc=Crc(bytes,58);if(bytes[58]!=(byte)crc||bytes[59]!=(byte)(crc>>8)||bytes[60]!=(byte)~bytes[58]||bytes[61]!=(byte)~bytes[59])return new State();
            try{return State.FromPayload(bytes.Skip(4).Take(PayloadLength).ToArray());}catch(ArgumentException){return new State();}
        }
        static ushort Crc(byte[] bytes,int count){ushort crc=0xFFFF;for(int i=0;i<count;i++){crc^=(ushort)(bytes[i]<<8);for(int bit=0;bit<8;bit++)crc=(ushort)((crc&0x8000)!=0?(crc<<1)^0x1021:crc<<1);}return crc;}
    }
}
