using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;
using SoMRandomizer.processing.openworld;

// Diagnostic-only assignments and supplies. Never compiled into production.
public sealed class SpellPolishDiagnostic : SpellShuffleTestGenerator
{
    public bool PalettePrototype;
    sealed class Palettes : RandoProcessor{readonly SpellPolishDiagnostic owner;public Palettes(SpellPolishDiagnostic p){owner=p;}protected override string getName(){return "Diagnostic spell palettes";}protected override bool process(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c){if(owner.PalettePrototype)SoMRandomizer.processing.hacks.openworld.SpellShuffle.InstallElementPalettePrototype(r,c);return owner.PalettePrototype;}}
    public static readonly int[][] Examples={new[]{1,0,12},new[]{1,6,18},new[]{1,12,6},new[]{1,18,1},new[]{1,24,11},new[]{1,30,19},new[]{1,36,40},new[]{0,39,38},new[]{1,31,5}};
    sealed class Assign : RandoProcessor
    {
        protected override string getName(){return "Representative spell animation diagnostics";}
        protected override bool process(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
        {
            var locked=new HashSet<int>();
            foreach(var example in Examples)
            {
                int slot=example[0],destination=example[1],actual=example[2];
                int[][] rows=Enumerable.Range(0,3).Select(i=>SpellShuffleAssignments.getRow(c,i)).ToArray();
                if(rows[slot][destination]!=actual)
                {
                    bool found=false;
                    for(int owner=0;owner<3&&!found;owner++)
                    foreach(int id in SpellShuffleAssignments.getShuffleableSpellIds(c.workingData.get(new[]{"boyClass","girlClass","spriteClass"}[owner])))
                        if(rows[owner][id]==actual&&!locked.Contains(owner*64+id))
                        {rows[owner][id]=rows[slot][destination];rows[slot][destination]=actual;found=true;break;}
                    if(!found)throw new Exception("Missing native spell instance");
                    for(int i=0;i<3;i++)c.workingData.setIntArray(SpellShuffleAssignments.ROW_PREFIX+i,rows[i]);
                }
                locked.Add(slot*64+destination);
            }
            return true;
        }
    }
    public SpellPolishDiagnostic()
    {
        var steps=(List<RandoProcessor>)typeof(RomGenerator).GetField("modeSpecificHacks",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(this);
        steps.Insert(steps.FindIndex(p=>p is SpellShuffleAssignments)+1,new Assign());
        steps.Insert(steps.FindIndex(p=>p is SoMRandomizer.processing.hacks.openworld.SpellShuffle)+1,new Palettes(this));
    }
    static void Guide(byte[] o,byte[] r,int map,int slot,int x,int y,int ev)
    {
        var npc=VanillaMapUtil.getObjects(o,91)[0];npc.setAlwaysVisible();npc.setLayer2Collision(false);npc.setFrozen(true);npc.setXpos((byte)x);npc.setYpos((byte)y);npc.setEvent((ushort)ev);VanillaMapUtil.putObject(r,npc,map,slot);
    }
    protected override void generate(byte[] o,byte[] r,string seed,RandoSettings s,RandoContext c)
    {
        base.generate(o,r,seed,s,c);BossArenaGeometry.RequireUnusedEvents(o,c,0x6AC,0x6AD,0x6AE);
        var entry=new EventScript();entry.SetFlag(EventFlags.EARTHPALACE_FLAG,2);entry.Jump(0x23B);entry.End();c.replacementEvents[0x6AC]=entry;
        var refresh=new EventScript();refresh.Add(0x2F,0x44);for(byte n=1;n<=3;n++){refresh.Add(0x39,n,0x86,99);refresh.Add(0x39,n,0x87,99);}refresh.AddDialogueBox("HP and MP restored.\nTo the normal enemy field.\nThe nearby guide returns here.");refresh.Door(0x39);refresh.End();c.replacementEvents[0x6AD]=refresh;
        var back=new EventScript();back.Door(0x194);back.End();c.replacementEvents[0x6AE]=back;
        Guide(o,r,92,0,21,38,0x6AC);Guide(o,r,92,1,23,40,0x6AD);
        // Native field entry39 is42,101. Reuse its immediately northern
        // enemy record at42,100 as a return guide, retaining all other enemies.
        var field=VanillaMapUtil.getObjects(o,16);if(field.Count<=20||field[20].getXpos()!=42||field[20].getYpos()!=100||field[20].getSpecies()>=0x57)throw new Exception("Normal-field guide ownership changed");
        Guide(o,r,16,20,42,100,0x6AE);
        var ready=c.replacementEvents[0x103];DirectDiagnosticProfile.AddSupplies(ready);ready.RemoveRange(ready.Count-3,2);DoppelgangerManualProfile.ApplyEquipment(r);
        var access=new EventScript();access.SetFlag(EventFlags.EARTHPALACE_FLAG,2);access.Door(0x194);ready.InsertRange(ready.Count-1,access);
    }
}
