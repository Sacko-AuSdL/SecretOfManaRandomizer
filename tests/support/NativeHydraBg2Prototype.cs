using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;

public sealed class NativeHydraBg2Prototype : SpellShuffleTestGenerator
{
    public bool Manual;
    public bool Prototype=true;
    protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
    {
        if(Prototype)typeof(RandoContext).GetField("nativeSlimeArenaManualMask",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(c,65536);
        base.generate(o,r,seed,s,c);if(!Manual)return;
        BossArenaGeometry.RequireUnusedEvents(o,c,0x6AC,0x6AD,0x6AE);
        var entry=new EventScript();entry.SetFlag(0x40,2);entry.Door(0x31A);entry.End();c.replacementEvents[0x6AC]=entry;
        var cleared=new EventScript();cleared.Door(0x31A);cleared.End();c.replacementEvents[0x6AD]=cleared;
        var back=new EventScript();back.Door(0x194);back.End();c.replacementEvents[0x6AE]=back;
        var npc=VanillaMapUtil.getObjects(o,91)[0];npc.setAlwaysVisible();npc.setLayer2Collision(false);npc.setFrozen(true);npc.setXpos(21);npc.setYpos(38);npc.setEvent(0x6AC);VanillaMapUtil.putObject(r,npc,92,0);
        var ready=c.replacementEvents[0x103];DirectDiagnosticProfile.AddSupplies(ready);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);var access=new EventScript();access.SetFlag(0x40,2);access.Door(0x194);ready.InsertRange(ready.Count-1,access);
    }
    static ArenaVramCapture Load(byte[] r,int phase){return (ArenaVramCapture)typeof(NativeHydraBg2SceneChecks).GetMethod("Load",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{r,phase});}
    static void Require(bool yes,string message){if(!yes)throw new Exception(message);}
 public static string VerifyFullscreen(byte[] rom,int map,bool composed) {
  var capture=NativeHydraBg2SceneChecks.LoadMap(rom,map,map==434?2:0);var m=capture.Cpu;
  if(composed)Require(rom[0x1FFE4]==0x22,"Full-screen return bypasses packed scene restore");
  var expected=(byte[])capture.Vram.Clone();var memory=m.Memory.Skip(0x7F0000).Take(0x10000).ToArray();
  for(int n=0;n<0x6000;n++)capture.Vram[n]^=0x5A;var damaged=(byte[])capture.Vram.Clone();capture.Written.Clear();
  var palette=m.Memory.Skip(0x7E0600).Take(512).ToArray();for(int n=0;n<512;n++)m.Write(0x7E0600+n,palette[n]^0x5A,1);m.Writes.Clear();
  m.P=0x20;m.DB=0x7E;m.A=0x1357;m.X=0x2468;m.Y=0x3579;m.S=0x1FF;m.Stops.Add(0x01E0D7);m.Run(0xC1FFE4,true);
  Require(m.PC==0x01E0D7,"Native object loader not reached");Require(m.A==0x1357&&m.X==0x2468&&m.Y==0x3579&&m.DB==0x7E&&m.P==0x20,"Restore wrapper changed loader ABI");
  Require(memory.SequenceEqual(m.Memory.Skip(0x7F0000).Take(0x10000)),"Full-screen upload changed map/collision cache");
  var colors=m.Writes.Where(a=>a>=0x7E0600&&a<0x7E0800).ToArray();Require(composed?colors.Length>0:colors.Length==0,"Packed palette restore missing or outside owner scope");
  for(int n=0;n<512;n++)Require(m.Read(0x7E0600+n,1)==(colors.Contains(0x7E0600+n)?palette[n]:palette[n]^0x5A),"Owned palette not restored or foreign colors overwritten");
  Require(!m.Writes.Any(a=>a>=0x7E0000&&a<0x7F0000&&!(a>=0x7E0100&&a<0x7E0200)&&!(a>=0x7E0600&&a<0x7E0800)),"Restore changed actors, event flags, palette-cycle timers or save state");
  if(composed){int upload=rom[0xBC28]|rom[0xBC29]<<8|rom[0xBC2A]<<16;Require(m.Visits.Contains(upload),"Existing scene upload not reused");}
  Require(composed?capture.Written.Count>0:capture.Written.Count==0,"Incorrect scene ownership scope");
  foreach(int n in capture.Written)Require(n<0x6000&&capture.Vram[n]==expected[n],"Packed CHR not restored or foreign VRAM overwritten");
  for(int n=0;n<capture.Vram.Length;n++)if(!capture.Written.Contains(n))Require(capture.Vram[n]==damaged[n],"Unowned VRAM changed");
  return "PASS map "+map+": "+capture.Written.Count+" scene bytes and "+colors.Length+" palette bytes restored; native loader/ABI and map/collision cache preserved; no foreign VRAM/palette writes.";
 }
    public static string Verify(byte[] original,byte[] r,NativeHydraBg2Prototype g,byte[] control,NativeHydraBg2Prototype reference,int boss)
    {
        if(!NativeSlimeArenaRendering.Has(g.LastContext,434)||NativeSlimeArenaRendering.Species(g.LastContext,434)!=boss||g.LastContext.generatedMaps.ContainsKey(434))throw new Exception("Hydra native execution ownership");
        var binding=g.LastContext.bossEncounters.Bindings.Single(b=>b.DestinationMap==434);
        if(binding.Execution!=BossExecutionKind.Direct||binding.PhysicalMap!=434||binding.DestinationCompletionEvent!=0x59B||binding.EncounterCompletionEvent!=0x59B||!binding.EntryDoors.SequenceEqual(new[]{0x31A}))throw new Exception("Hydra production binding/entry/reward ownership");
        var actor=VanillaMapUtil.getObjects(r,434);var before=VanillaMapUtil.getObjects(control,434);
        if(actor.Count!=4||actor[3].getSpecies()!=boss||actor[3].getXpos()!=15||actor[3].getYpos()!=23||actor[3].getLayer2Collision()!=VanillaDoorUtil.getDoor(r,0x31A).getLayer2Collision()||actor[3].getEvent()!=0x59B||actor[3].getEventVisFlag()!=0x40||actor[3].getEventVisMaximum()!=2)throw new Exception("Hydra parent/layer/event ownership");
        for(int i=0;i<3;i++){var a=new byte[8];var b=new byte[8];actor[i].put(a,0);before[i].put(b,0);if(!a.SequenceEqual(b))throw new Exception("Hydra NPC overwritten");}
        if(!r.Skip(0x83000).Take(0x5000).SequenceEqual(control.Skip(0x83000).Take(0x5000)))throw new Exception("Hydra native doors/piece/trigger pointers changed");
        foreach(var e in g.LastContext.replacementEvents)if(!reference.LastContext.replacementEvents.ContainsKey(e.Key)||!e.Value.SequenceEqual(reference.LastContext.replacementEvents[e.Key]))throw new Exception("Hydra reward/progression event changed "+e.Key.ToString("X3"));
        foreach(int phase in new[]{2,3,4})
        {
            var cap=Load(r,phase);var native=Load(control,phase);var scene=NativeSlimeArenaScene.Create(original,434,phase,true,1);
            for(int y=0;y<scene.Height;y++)for(int x=0;x<scene.Width;x++)for(int plane=0;plane<2;plane++)
            {int a=cap.Cpu.Read(0x7F0000+plane*0x4000+y*128+x,1),b=native.Cpu.Read(0x7F0000+plane*0x4000+y*128+x,1);for(int n=0;n<4;n++)if(cap.Cpu.Read(0x7FB800+plane*1024+a*4+n,1)!=native.Cpu.Read(0x7FB800+plane*1024+b*4+n,1))throw new Exception("Hydra native collision differs phase="+phase+" cell="+x+","+y+" plane="+plane);}
            if(cap.Cpu.Memory.Skip(0x7FC800).Take(1536).Where((v,n)=>n%2==0?v!=0:v!=3).Any())throw new Exception("Hydra FG definitions remain on boss canvas");
        }
        var battle=Load(r,2);byte[] scenery=battle.Vram.Take(0x4000).ToArray();
        foreach(int resource in boss==0x79?new[]{0x17,0x26}:boss==0x6E?new[]{9,10}:new[]{1,2})
        {var m=battle.Cpu;m.P=0;m.DB=0x7E;m.DP=0x200;m.S=0x1FF;m.A=resource;battle.Written.Clear();m.Run(0xC22614,true);bool body=boss==0x79||resource==1||resource==10;if(battle.Written.Count==0||!battle.Written.All(p=>body?p>=0x4000&&p<0x7000:p>=0xC000)||!battle.Vram.Take(0x4000).SequenceEqual(scenery))throw new Exception("Hydra native boss resource overlaps scenery");}
        foreach(int site in new[]{0xC3A4,0xC3D6})foreach(int map in new[]{434,495})foreach(int target in new[]{0,0x4A0,2959,2960,0x2000,0x6000})
        {
            var m=new SpellShuffleMachine(r);m.P=0x10;m.DB=0;m.DP=0;m.S=0x1FF;m.A=0x7777;m.X=0x10;m.Y=7;
            m.Write(0x7E00DC,map,2);m.Write(0x7F821C,target,2);int native=0xC00000+site+4;m.Stops.Add(native);m.Stops.Add(0xC0C35F);m.Run(0xC00000+site,true);
            bool skip=map==434&&target<2960;
            if(m.PC!=(skip?0xC0C35F:native)||m.S!=0x1FD||m.X!=0x10||m.Y!=7||(skip?m.P!=0x30:(m.P&0x30)!=0x10||m.A!=target))throw new Exception("Hydra scenery animation ownership/ABI map="+map+" target="+target+" PC="+m.PC.ToString("X6")+" S="+m.S.ToString("X4")+" P="+m.P.ToString("X2")+" X="+m.X+" Y="+m.Y+" A="+m.A);
        }
        int init=0x10000+(original[0x20046+boss*2]|original[0x20047+boss*2]<<8);if(!r.Skip(init).Take(16).SequenceEqual(original.Skip(init).Take(16)))throw new Exception("Native boss initializer changed");
        return "PASS production Hydra "+boss.ToString("X2")+": native arena/entry layer, three NPCs retained, 59B reward/flags/doors identical, phase2/3/4 collision and foreground retirement, separate native CHR, scoped scenery-animation ownership/ABI, unchanged AI initializer.";
    }
}
