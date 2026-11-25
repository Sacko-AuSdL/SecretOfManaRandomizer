using System;
using System.Linq;
using SoMRandomizer.processing.common;

// Native contact execution, not a visual-distance approximation. The native
// routine ORs X/Y movement inhibits into E029; it does not freeze controls.
public static class SlimeContactBoundaryChecks
{
    static void Check(bool b,string message){if(!b)throw new Exception(message);}
    static int Probe(byte[] rom,int map,int context,int width,int height,int x,int y,int direction)
    {
        var m=new SpellShuffleMachine(rom){P=0,DB=0x7E,DP=0xF00,X=0xE200};
        m.Write(0x7E00DC,map,2);m.Write(0x7ECFE4,context,1);
        int d=0x7E0F00;
        foreach(var v in new[]{new[]{0x46,192},new[]{0x48,width},new[]{0x4E,192},new[]{0x50,height},new[]{0x56,x},new[]{0x58,8},new[]{0x5A,direction},new[]{0x5E,y},new[]{0x60,3},new[]{0x95,0xE200}})m.Write(d+v[0],v[1],2);
        m.Write(0x7EE229,0xA4,1);m.Run(0xC212E2,true);
        Check((m.Read(0x7EE229,1)&0xFC)==0xA4,"Contact changed unrelated actor flags");
        Check(m.Read(0x7E00DC,2)==map&&m.Read(0x7ECFE4,1)==context,"Contact changed encounter ownership");
        return m.Read(0x7EE229,1)&3;
    }
    static int[] Growth(byte[] rom,int hp,int max)
    {
        var m=new SpellShuffleMachine(rom){P=0,DB=0x7E,DP=0xF00,X=0xE600,EmulateMathHardware=true};
        m.Write(0x7E0F87,0xE600,2);m.Write(0x7EE782,hp,2);m.Write(0x7EE784,max,2);m.Write(0x7EE6B4,0x200,2);
        m.Run(0xC287C1,true);
        return new[]{m.Read(0x7EE61E,2),m.Read(0x7E02B8,2)};
    }
    public static string Run(byte[] original,byte[] repeated)
    {
        foreach(var span in new[]{new[]{0x2125B,0x2133F},new[]{0x197F09,0x197F29},new[]{0x287C1,0x28817}})
            Check(original.Skip(span[0]).Take(span[1]-span[0]).SequenceEqual(repeated.Skip(span[0]).Take(span[1]-span[0])),"Native slime contact code/table changed");
        Check(original.Skip(VanillaMapUtil.getObjectOffset(original,488)).Take(8).SequenceEqual(repeated.Skip(VanillaMapUtil.getObjectOffset(repeated,502)).Take(8)),"Shared Dread header differs from native");
        var native=VanillaMapUtil.getObjects(original,488).Single();var copy=VanillaMapUtil.getObjects(repeated,502).Single();
        Check(native.getXpos()==copy.getXpos()&&native.getYpos()==copy.getYpos()&&native.getSpecies()==copy.getSpecies()&&native.getLayer2Collision()==copy.getLayer2Collision(),"Shared Dread spawn/species/collision layer changed");
        Check(VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(original,488)).SequenceEqual(VanillaMapUtil.makeMapPieceReference(VanillaMapUtil.getMapPieceReference(repeated,502))),"Shared Dread scenery/collision references changed");
        int cases=0;
        foreach(int max in new[]{1450,5000})foreach(int percent in new[]{100,75,50,25,10,1}){
            int hp=Math.Max(1,max*percent/100);int[] nativeGrowth=Growth(original,hp,max),sharedGrowth=Growth(repeated,hp,max);
            Check(nativeGrowth.SequenceEqual(sharedGrowth),"Shared slime changed native HP/maxHP growth calculation");
            Check(nativeGrowth[0]>=12&&nativeGrowth[0]<=15,"Unexpected native Dread collision tier");
        }
        foreach(int percent in new[]{100,75,50,25,10,1}){
            int[] scaled=Growth(repeated,Math.Max(1,1450*percent/100),1450),vanilla=Growth(original,5000*percent/100,5000);
            Check(scaled[0]==vanilla[0]&&Math.Abs(scaled[1]-vanilla[1])<=1,"Scaled HP changed growth tier rather than preserving native HP percentage");
        }
        foreach(var tier in new[]{new[]{15,48,32},new[]{14,96,48},new[]{13,192,96},new[]{12,255,255}}){
            int at=0x197F09+tier[0]*2,w=tier[1],h=tier[2];Check(original[at]==w&&original[at+1]==h,"Native Dread tier changed");
            foreach(int context in new[]{1,3})foreach(int map in new[]{488,502})
            foreach(int dx in new[]{-w-9,-w-8,-w,-1,0,1,w,w+8,w+9})
            foreach(int dy in new[]{-h-4,-h-3,0,h+3,h+4})
            foreach(int direction in new[]{0x0002,0x0082,0x0200,0x8200}){
                int a=Probe(original,map,context,w,h,192+dx,192+dy,direction);
                int b=Probe(repeated,map,context,w,h,192+dx,192+dy,direction);
                Check(a==b,"Redirect differs from vanilla native contact result");cases++;
            }
            Check((Probe(repeated,502,1,w,h,192,192+h+3,0x8200)&2)==2,"Native south edge must inhibit approach");
            Check((Probe(repeated,502,1,w,h,192,192+h+3,0x0200)&2)==0,"Native south edge must permit retreat");
            Check(Probe(repeated,502,3,w,h,192,192+h+4,0x8200)==0,"Native contact extends beyond the table plus player extent");
        }
        return "PASS "+cases+" native instruction contact comparisons across4 growth tiers, both shared contexts and native/shared maps; native HP/maxHP growth at6 health ratios and both scaled/native HP totals; unchanged vanilla code/table, header, map pieces and actor geometry; approach inhibited at native edge while retreat remains free. This does not claim a full vanilla emulator playthrough.";
    }
}
