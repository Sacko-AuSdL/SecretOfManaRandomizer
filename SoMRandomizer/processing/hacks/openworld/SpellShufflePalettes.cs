using System;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.hacks.openworld
{
    public sealed partial class SpellShuffle
    {
        public const string PALETTE_ROUTINE="spellShufflePalettePrototypeRoutine";
        public const string PALETTE_CYCLE="spellShufflePalettePrototypeCycle";
        public const string PALETTE_CAPTURE="spellShufflePalettePrototypeCapture";
        public const string PALETTE_TARGET_START="spellShufflePaletteTargetStart";
        public const string PALETTE_CASTER_START="spellShufflePaletteCasterStart";
        public const string PALETTE_TABLE="spellShufflePalettePrototypeTable";
        const int PaletteContext=CustomRamOffsets.SPELL_ANIMATION_PALETTE_CONTEXT;
        const int PendingPaletteContext=PaletteContext+24;

        // Installed for active Spell Shuffle modes after cast ownership is resolved.
        // Retain the public prototype entry point for existing diagnostic callers.
        public static void InstallElementPalettePrototype(byte[] rom,RandoContext context)
        {
            if(context.workingData.hasSetting(PALETTE_ROUTINE)) return;
            if(!context.workingData.hasSetting("spellShuffleAnimationLookup"))
                throw new InvalidOperationException("Palette prototype requires resolved shuffled casts.");
            Require(rom,0xEE7A,0xA7,0x0D,0x99,0x00,0x07);
            Require(rom,0x185B1,0xBF,0x00,0xF6,0xD1);
            Require(rom,0x18D48,0xBD,0x70,0xE1,0x99,0x0A,0xE1);
            Require(rom,0x187C4,0xA9,0x00,0x99,0x21,0xE1);
            Require(rom,0x187A1,0xA9,0xE0,0x99,0x60,0xE0);
            CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset,24576);
            int table=context.workingOffset;
            // Same HSV hue/saturation technique as BossElementRando. Keep
            // native pixel indices, luminance maxima, grayscale and bit15.
            // Family order81..88 differs from native spirit/menu order.
            double[] hues={40,220,20,250,80,280,60,150};
            double[] saturation={150d/255,150d/255,250d/255,150d/250,230d/255,200d/255,250d/255,200d/255};
            for(int family=0;family<8;family++)for(int palette=0;palette<256;palette++)
            {
                var ramp=new ushort[5];for(int c=0;c<5;c++)ramp[c]=(ushort)(rom[0x11F600+palette*10+c*2]|rom[0x11F601+palette*10+c*2]<<8);
                foreach(ushort color in TransformRamp(ramp,hues[family],saturation[family],family==0))
                {rom[context.workingOffset++]=(byte)color;rom[context.workingOffset++]=(byte)(color>>8);}
            }
            int offsets=context.workingOffset;
            for(int family=0;family<8;family++)for(int actual=0;actual<64;actual++)
            {
                int value=actual>=42||SpellShuffleAssignments.getSpiritFamily(actual)==0x81+family?0xFFFF:family*2560;
                rom[context.workingOffset++]=(byte)value;rom[context.workingOffset++]=(byte)(value>>8);
            }
            int lookup=context.workingData.getInt("spellShuffleAnimationLookup");
            // Every target queue, including the deferred path at C1:8D6F.
            // Pending and active contexts must be different: the same effect
            // can be queued from another spirit while its old animation runs.
            int capture=Emit(context,rom,w=>
            {
                w.B(0xBD,0x70,0xE1,0x99,0x0A,0xE1,0x08,0xC2,0x30,0x48,0xDA,0x5A);
                w.B(0x98);w.W(0xC9,0x1800);w.If(0xB0,"done");w.W(0x29,0x1FF);w.If(0xD0,"done");
                w.B(0x98);for(int i=0;i<9;i++)w.B(0x4A);w.B(0xAA,0xE2,0x20,0xA9,255);w.L(0x9F,PendingPaletteContext);w.B(0xC2,0x20);
                w.B(0xA3,0x03,0xA8,0xA3,0x05);w.W(0x29,255);w.L(0x22,lookup);w.W(0x29,255);w.If(0xF0,"done");
                w.B(0x38);w.W(0xE9,0x81);w.B(0x48,0xA3,0x03);for(int i=0;i<9;i++)w.B(0x4A);w.B(0xAA,0x68,0xE2,0x20);w.L(0x9F,PendingPaletteContext);w.B(0xC2,0x20);
                w.Label("done");w.B(0x7A,0xFA,0x68,0x28);w.L(0x5C,0xC18D4E);
            });
            int targetStart=Emit(context,rom,w=>
            {
                // Native target startup consumes the pending record. Native
                // early cancellation also consumes it; no stale scripted reuse.
                w.B(0xA9,0,0x99,0x21,0xE1,0x08,0xC2,0x30,0x48,0xDA,0x5A);
                w.B(0x98);w.W(0xC9,0x1800);w.If(0xB0,"done");w.W(0x29,0x1FF);w.If(0xD0,"done");
                w.B(0x98);for(int i=0;i<9;i++)w.B(0x4A);w.B(0xAA);w.L(0xBF,PendingPaletteContext);w.W(0x29,255);w.B(0x48,0xE2,0x20,0xA9,255);w.L(0x9F,PendingPaletteContext);w.B(0xC2,0x20,0x68);
                w.W(0xC9,8);w.If(0xB0,"invalid");for(int i=0;i<6;i++)w.B(0x0A);w.B(0x48,0xB9,0x0A,0xE1);w.W(0x29,255);w.W(0xC9,42);w.If(0xB0,"popInvalid");w.B(0x03,0x01,0xFA);w.Jump("store");
                w.Label("popInvalid");w.B(0x68);w.Label("invalid");w.W(0xA9,0xFFFF);
                w.Label("store");w.B(0x48,0x98);for(int i=0;i<8;i++)w.B(0x4A);w.B(0xAA,0x68);w.L(0x9F,PaletteContext);
                w.Label("done");w.B(0x7A,0xFA,0x68,0x28);w.L(0x5C,0xC187C9);
            });
            int casterStart=Emit(context,rom,w=>
            {
                w.B(0xA9,0xE0,0x99,0x60,0xE0,0x08,0xC2,0x30,0x48,0xDA,0x5A);
                w.B(0x98);w.W(0xC9,0x1800);w.If(0xB0,"done");w.W(0x29,0x1FF);w.If(0xD0,"done");
                w.B(0xB9,0x70,0xE1);w.W(0x29,255);w.B(0x48);w.L(0x22,lookup);w.W(0x29,255);w.If(0xF0,"popInvalid");
                w.B(0x38);w.W(0xE9,0x81);for(int i=0;i<6;i++)w.B(0x0A);w.B(0x03,0x01,0xFA);w.Jump("store");
                w.Label("popInvalid");w.B(0x68);w.W(0xA9,0xFFFF);
                w.Label("store");w.B(0x48,0x98);for(int i=0;i<8;i++)w.B(0x4A);w.B(0xAA,0x68);w.L(0x9F,PaletteContext);
                w.Label("done");w.B(0x7A,0xFA,0x68,0x28);w.L(0x5C,0xC187A6);
            });
            int routine=Emit(context,rom,w=>
            {
                // C1:859B already saved the actor and computed paletteID*10.
                // Native E0FA owns exactly FIVE colours within an OBJ bank,
                // not an entire palette. Copy only those same ten bytes.
                w.B(0x08,0xC2,0x30,0xDA,0x5A,0xA3,0x06);w.W(0xC9,0x1800);w.If(0xB0,"native");w.W(0x29,0x1FF);w.If(0xD0,"native");
                w.B(0xA3,0x06,0xAA,0xBD,0xFA,0xE0,0xC3,0x01);w.If(0xD0,"native");
                w.B(0xBD,0x60,0xE0);w.W(0x29,255);w.W(0xC9,0xE0);w.If(0xF0,"active");w.W(0xC9,0xC0);w.If(0xD0,"native");w.Label("active");
                // Both caster and target FX own an ACTIVE immutable record.
                // Subsequent menus/queues update only the pending context.
                w.B(0x8A);for(int i=0;i<8;i++)w.B(0x4A);w.B(0xAA);w.L(0xBF,PaletteContext);
                w.Label("combination");w.W(0xC9,512);w.If(0xB0,"native");w.B(0x0A,0xAA);w.L(0xBF,offsets+0xC00000);w.W(0xC9,0xFFFF);w.If(0xF0,"native");
                w.B(0x18,0x63,0x03,0xAA,0xA3,0x01,0xA8);
                for(int n=0;n<10;n+=2){w.L(0xBF,table+0xC00000+n);w.W(0x99,0x700+n);}w.Jump("return");
                w.Label("native");w.B(0xA3,0x03,0xAA,0xA3,0x01,0xA8);
                for(int n=0;n<10;n+=2){w.L(0xBF,0xD1F600+n);w.W(0x99,0x700+n);}
                w.Label("return");w.B(0x7A,0xFA,0x28);w.L(0x5C,0xC185D4);
            });
            // The common native animation updater reloads successive ramps
            // (Fireball, Freeze, Cure, Thunderbolt and Lucent Beam). Recolour
            // that source too, before native cycling/rotation reaches CGRAM.
            // Never transform an already transformed colour or a global bank.
            int cycle=Emit(context,rom,w=>
            {
                w.B(0x08,0xC2,0x30,0x48,0xDA,0x5A,0x8A);w.W(0xC9,0x1800);w.If(0xB0,"native");w.W(0x29,0x1FF);w.If(0xD0,"native");
                w.B(0x98,0x38,0xFD,0xFA,0xE0);w.W(0xC9,10);w.If(0xB0,"native");w.W(0x29,1);w.If(0xD0,"native");
                w.B(0xBD,0x60,0xE0);w.W(0x29,255);w.W(0xC9,0xE0);w.If(0xF0,"active");w.W(0xC9,0xC0);w.If(0xD0,"native");w.Label("active");
                w.B(0xA5,0x0F);w.W(0x29,255);w.W(0xC9,0xD1);w.If(0xD0,"native");w.B(0xA5,0x0D);w.W(0xC9,0xF600);w.If(0x90,"native");
                w.B(0x8A);for(int j=0;j<8;j++)w.B(0x4A);w.B(0xAA);w.L(0xBF,PaletteContext);w.W(0xC9,512);w.If(0xB0,"native");w.B(0x0A,0xAA);w.L(0xBF,offsets+0xC00000);w.W(0xC9,0xFFFF);w.If(0xF0,"native");
                w.B(0x18,0x65,0x0D,0x38);w.W(0xE9,0xF600);w.B(0xAA);w.L(0xBF,table+0xC00000);w.Jump("value");
                w.Label("native");w.B(0xA7,0x0D);
                w.Label("value");w.B(0x83,0x05,0x7A,0xFA,0x68,0x28);w.W(0x09,0);w.W(0x99,0x700);w.L(0x5C,0xC0EE7F);
            });
            int oldClear=context.workingData.getInt(CLEAR_ROUTINE);
            int clear=Emit(context,rom,w=>
            {
                w.B(0x08,0xC2,0x30,0x48,0xDA);w.W(0xA2,34);w.W(0xA9,0xFFFF);
                w.Label("loop");w.L(0x9F,PaletteContext);w.B(0xCA,0xCA);w.If(0x10,"loop");w.B(0xFA,0x68,0x28);w.L(0x22,oldClear);w.B(0x6B);
            });
            rom[0x185B1]=0x5C;rom[0x185B2]=(byte)routine;rom[0x185B3]=(byte)(routine>>8);rom[0x185B4]=(byte)(routine>>16);
            rom[0x18D48]=0x5C;rom[0x18D49]=(byte)capture;rom[0x18D4A]=(byte)(capture>>8);rom[0x18D4B]=(byte)(capture>>16);rom[0x18D4C]=rom[0x18D4D]=0xEA;
            foreach(var pair in new[]{new[]{0x187C4,targetStart},new[]{0x187A1,casterStart}}){int at=pair[0],pc=pair[1];rom[at]=0x5C;rom[at+1]=(byte)pc;rom[at+2]=(byte)(pc>>8);rom[at+3]=(byte)(pc>>16);rom[at+4]=0xEA;}
            rom[0xEE7A]=0x5C;rom[0xEE7B]=(byte)cycle;rom[0xEE7C]=(byte)(cycle>>8);rom[0xEE7D]=(byte)(cycle>>16);rom[0xEE7E]=0xEA;context.workingData.setInt(PALETTE_CYCLE,cycle);
            context.workingData.setInt("spellShufflePaletteEnd",context.workingOffset);
            Hook(rom,0xBC14,4,clear);context.workingData.setInt(CLEAR_ROUTINE,clear);
            context.workingData.setInt(PALETTE_ROUTINE,routine);context.workingData.setInt(PALETTE_CAPTURE,capture);context.workingData.setInt(PALETTE_TARGET_START,targetStart);context.workingData.setInt(PALETTE_CASTER_START,casterStart);context.workingData.setInt(PALETTE_TABLE,table);
        }

        public static ushort[] TransformRamp(ushort[] ramp,double targetHue,double targetSaturation,bool alignHue=false)
        {
            double x=0,y=0,weight=0,saturation=0;
            foreach(ushort raw in ramp)
            {
                var color=new SnesColor(new[]{(byte)raw,(byte)(raw>>8)});double h,s,v;ColorUtil.rgbToHsv(color.getRed(),color.getGreen(),color.getBlue(),out h,out s,out v);
                double w=s*v;x+=Math.Cos(h*Math.PI/180)*w;y+=Math.Sin(h*Math.PI/180)*w;weight+=v;saturation+=s*v;
            }
            // Earth needs a coherent brown/gold ramp. Fire ramps contain red,
            // orange and yellow phases; merely rotating their average hue keeps
            // the most frequent pixels fiery. Keep native value/highlights and
            // saturation scaling, but align chromatic earth hues consistently.
            var result=(ushort[])ramp.Clone();if(saturation<0.00001)return result;
            double delta=targetHue-Math.Atan2(y,x)*180/Math.PI,scale=targetSaturation/(saturation/weight);
            for(int i=0;i<ramp.Length;i++)
            {
                var color=new SnesColor(new[]{(byte)ramp[i],(byte)(ramp[i]>>8)});double h,s,v;ColorUtil.rgbToHsv(color.getRed(),color.getGreen(),color.getBlue(),out h,out s,out v);
                if(s<0.08)continue;int r,g,b;ColorUtil.hsvToRgb(alignHue?targetHue:(h+delta+720)%360,Math.Min(1,s*scale),v,out r,out g,out b);
                var tinted=new SnesColor(r,g,b,color.getNonColorBit());result[i]=(ushort)(tinted.getRed()/8|(tinted.getGreen()/8)<<5|(tinted.getBlue()/8)<<10|(color.getNonColorBit()?0x8000:0));
            }
            return result;
        }
    }
}
