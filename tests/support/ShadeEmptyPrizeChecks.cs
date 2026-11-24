using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.openworld.randomization;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.openworld.events;

public static class ShadeEmptyPrizeChecks
{
    static void Check(bool b,string why){if(!b)throw new Exception(why);}
    static int Long(byte[] r,int at){return r[at]|r[at+1]<<8|r[at+2]<<16;}
    static byte[] Event(byte[] r,int id,int n){int t=Long(r,0x1E7A3)-0xC00000;return r.Skip(Long(r,t+id*3)-0xC00000).Take(n).ToArray();}
    sealed class PrizeRun
    {
        public byte[] Flags=new byte[256];public int Gold,Nothing,Already;readonly byte[] rom;readonly byte[] body;readonly byte[] emptyText;
        public PrizeRun(byte[] r,byte[] e,byte[] text){rom=r;body=e;emptyText=text;Flags[0x95]=1;}
        public void Run(){int pc=0;for(int steps=0;steps<2000;steps++){
            if(pc+emptyText.Length<=body.Length&&body.Skip(pc).Take(emptyText.Length).SequenceEqual(emptyText)){Nothing++;pc+=emptyText.Length;continue;}
            int op=body[pc++];if(op==0)return;
            if(op==0x42){int flag=body[pc++],range=body[pc++];if(Flags[flag]<(range>>4)||Flags[flag]>(range&15))pc+=2;}
            else if(op==0x13&&body[pc++]==0x96){Already++;return;}
            else if(op==0x11){pc++;return;}
            else if(op==0x30){int flag=body[pc++];Flags[flag]=body[pc++];}
            else if(op==0x29)Flags[body[pc++]]++;
            else if(op==0x36){Gold+=body[pc]|body[pc+1]<<8;pc+=2;}
            else if(op==0x28)pc++;
            else if(op==0x0B){
                int target=Long(rom,0x1EAA4);var m=new SpellShuffleMachine(rom){P=0x20,DB=0x7E};Array.Copy(body,0,m.Memory,0x7F8000,body.Length);m.Write(0x7E00D1,0x7F8000+pc-1,3);m.Run(target);pc=m.Read(0x7E00D1,3)-0x7F8000;
            }else if(op==0x50||op==0x51||op==0x52||op>=0x7F){}else throw new Exception("Unknown Shade test command "+op.ToString("X2"));
        }throw new Exception("Shade event did not end.");}
    }
    public static string Prizes(byte[] fix4,byte[] fix5)
    {
        byte[] old=Event(fix4,0x586,52);int split=Array.IndexOf(old,(byte)0x52);byte[] text=old.Skip(6).Take(split-8).ToArray();
        var empty=new PrizeItem("nothing","",text,"nothing",0,0.1);var real=new PrizeItem("GP","",old.Skip(split+1).Take(old.Length-split-5).ToArray(),"gold",0x7C,0.4);
        byte[] next=ShadeEmptyPrizeGuard.Build(old,empty,real).ToArray();Check(Event(fix5,0x586,next.Length).SequenceEqual(next),"Generated Shade event differs from production builder.");
        var original=new PrizeRun(fix4,old,text);original.Run();original.Run();Check(original.Gold==1000&&original.Nothing==2&&original.Already==1,"Original repeated-empty failure not reproduced.");
        var normal=new PrizeRun(fix5,next,text);normal.Run();Check(normal.Gold==1000&&normal.Nothing==1,"Fresh genuine/empty prizes changed.");
        // Save/reentry copies native persistent event flags, not event-PC state.
        var loaded=new PrizeRun(fix5,next,text);Array.Copy(normal.Flags,loaded.Flags,256);for(int i=0;i<4;i++)loaded.Run();Check(loaded.Gold==0&&loaded.Nothing==0&&loaded.Already==4,"Reload/reentry replayed empty/genuine reward.");
        var legacy=new PrizeRun(fix5,next,text);legacy.Flags[0x7C]=1;legacy.Run();Check(legacy.Nothing==0&&legacy.Gold==0&&legacy.Already==1,"Existing saves do not immediately report Already.");
        var partial=new PrizeRun(fix5,next,text);partial.Flags[ShadeEmptyPrizeGuard.EmptyCollectedFlag]=1;partial.Run();Check(partial.Nothing==0&&partial.Gold==1000,"Collected-empty state skipped a still-available genuine reward.");
        byte[] both=old.Take(6).Concat(text).Concat(new byte[]{0x28,0,0x52}).Concat(text).Concat(new byte[]{0x28,0,0x51,0}).ToArray();
        var none=new PrizeRun(fix5,ShadeEmptyPrizeGuard.Build(both,empty,empty).ToArray(),text);none.Run();none.Run();Check(none.Nothing==2&&none.Already==1&&none.Gold==0,"Two independent empty checks replayed or invented a reward.");
        var locked=new PrizeRun(fix5,next,text);locked.Flags[0x95]=0;locked.Run();Check(locked.Gold==0&&locked.Nothing==0&&locked.Flags[ShadeEmptyPrizeGuard.EmptyCollectedFlag]==0,"Dark Seed prerequisite bypassed.");
        var context=new RandoContext();context.workingData.set("openWorldGoalShortName","manabeast");
        context.workingData.setInt(StartingWeaponRandomizer.BOY_START_WEAPON_INDEX,0);context.workingData.setInt(StartingWeaponRandomizer.GIRL_START_WEAPON_INDEX,0);context.workingData.setInt(StartingWeaponRandomizer.SPRITE_START_WEAPON_INDEX,0);
        // Use the production metadata path as well as the serialized control.
        var placements=new Dictionary<PrizeLocation,PrizeItem>();
        placements.Add(new PrizeLocation("shade spells",0x586,0,new string[0],new string[0],0.4),empty);
        placements.Add(new PrizeLocation("shade seed",0x586,1,new string[0],new string[0],0.4),real);
        context.replacementEvents[0x586]=old.ToList();ShadeEmptyPrizeGuard.Apply(placements,context);
        Check(context.replacementEvents[0x586].SequenceEqual(next),"Placement metadata selected the wrong Shade prizes.");
        var template=old.Take(5).ToList();PrizeEvents.injectReplacementPattern(template,0);PrizeEvents.injectReplacementPattern(template,1);template.Add(0);
        context.replacementEvents[0x586]=template;
        OpenWorldResultInjector.injectRandomization(new byte[0x400000],placements,new OpenWorldSettings(new CommonSettings()),context);
        Check(context.replacementEvents[0x586].SequenceEqual(next),"Production injector does not emit the verified Shade event.");
        foreach(var first in new[]{real})foreach(var second in new[]{empty,real}){
            var other=new Dictionary<PrizeLocation,PrizeItem>();other.Add(placements.Keys.Single(p=>p.eventReplacementIndex==0),first);other.Add(placements.Keys.Single(p=>p.eventReplacementIndex==1),second);
            context.replacementEvents[0x586]=old.ToList();ShadeEmptyPrizeGuard.Apply(other,context);Check(context.replacementEvents[0x586].SequenceEqual(old),"Genuine first-prize seed changed.");
        }
        Check(!EventFlags.OPENWORLD_ORB_FLAGS.Contains(ShadeEmptyPrizeGuard.EmptyCollectedFlag)&&!EventFlags.OPENWORLD_GOLD_FLAGS.Contains(ShadeEmptyPrizeGuard.EmptyCollectedFlag),"Empty collection flag collides with an existing prize pool.");
        foreach(string goal in new[]{"xmas2020","xmas2020b"}){context.workingData.set("openWorldGoalShortName",goal);context.replacementEvents[0x586]=old.ToList();ShadeEmptyPrizeGuard.Apply(placements,context);Check(context.replacementEvents[0x586].SequenceEqual(old),"Christmas event/flag ownership changed.");}
        return "PASS Shade586 actual Nothing+1000GP control reproduced; first collection, repeated interaction, legacy collected saves, partially collected empty state, two empties, seed gate and flag save/reentry. Actual generated jump-ahead machine code executed; no item rerolls.";
    }
}
