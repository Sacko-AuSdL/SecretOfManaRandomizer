using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.openworld.randomization;
using SoMRandomizer.config.settings;
using SoMRandomizer.processing.openworld.events;

public static class WallFix5Checks
{
    static void Check(bool b,string s){if(!b)throw new Exception(s);}
    static int Long(byte[] r,int a){return r[a]|r[a+1]<<8|r[a+2]<<16;}
    static void Stop(SpellShuffleMachine m,int at,int end){m.Stops.Add(end);m.Run(at,true);m.Stops.Clear();m.S=0x1FF;}
    static byte[] Event(byte[] r,int id,int length){int table=Long(r,0x1E7A3)-0xC00000;return r.Skip(Long(r,table+id*3)-0xC00000).Take(length).ToArray();}
    static byte[] Definitions(byte[] r){var m=new SpellShuffleMachine(r){P=0x30,DB=0x7F};m.Write(0x7E00DC,489,2);m.Write(0x7E009C,32,1);m.Write(0x7E009D,28,1);Stop(m,0xC0D03E,0xC0D044);return m.Memory.Skip(0x7FC000).Take(1536).ToArray();}
    public static byte[] Diagnostic(byte[] fix4)
    {
        Check(fix4.Skip(0xE6A5).Take(6).SequenceEqual(new byte[]{0x22,0,2,0xFF,0xEA,0xEA}),"Unexpected Fix4 render owner.");
        Check(fix4.Skip(0x3F0400).All(v=>v==0),"Fix5 expanded allocation is already owned.");
        byte[] r=(byte[])fix4.Clone();var c=new RandoContext();c.workingOffset=0x3F0400;
        Array.Copy(new byte[]{0xBD,2,0,0x99,2,8},0,r,0xE6A5,6);
        int render=WallForegroundPriority.Install(r,c,489,Definitions(fix4),true,true);
        int targets=WallForegroundPriority.InstallEyeTargets(r,c,489);
        byte[] old=Event(fix4,0x586,52);Check(old[5]==0x50&&old[old.Length-4]==0x28&&old.Last()==0,"Shade control event changed.");
        int split=Array.IndexOf(old,(byte)0x52);Check(split>6&&old[split+1]==0x42&&old[split+2]==0x7C,"Shade reward split changed.");
        var empty=new PrizeItem("nothing","",old.Skip(6).Take(split-8).ToArray(),"nothing",0,0.1);
        var gold=new PrizeItem("GP diagnostic","",old.Skip(split+1).Take(old.Length-split-5).ToArray(),"some gold",0x7C,0.4);
        byte[] next=ShadeEmptyPrizeGuard.Build(old,empty,gold).ToArray();
        int eventAt=c.workingOffset;Array.Copy(next,0,r,eventAt,next.Length);c.workingOffset+=next.Length;
        int table=Long(r,0x1E7A3)-0xC00000,pointer=table+0x586*3,cpu=eventAt+0xC00000;
        for(int i=0;i<3;i++)r[pointer+i]=(byte)(cpu>>(8*i));
        for(int i=0;i<r.Length;i++)if(!(i>=0xE6A5&&i<0xE6AB||i>=0x21E12&&i<0x21E17||i>=pointer&&i<pointer+3||i>=0x3F0400&&i<c.workingOffset))Check(r[i]==fix4[i],"Unexpected Fix5 ROM mutation "+i.ToString("X6"));
        Console.WriteLine("PASS exact Fix4 retained outside render hook, scoped eye-box hook, Shade586 pointer and ROM3F0400.."+(c.workingOffset-1).ToString("X6")+". Render="+render.ToString("X6")+" eye="+targets.ToString("X6")+" Shade="+cpu.ToString("X6"));
        return r;
    }
    static void Wall(SpellShuffleMachine m,int map,int species,int y){m.Write(0x7E00DC,map,2);m.Write(0x7E0029,9,1);m.Write(0x7E0021,0x17,1);m.Write(0x7E0E60,1,1);m.Write(0x7EE68E,0x7AF4,2);m.Write(0x7EE61E,6,2);m.Write(0x7EE780,species,2);m.Write(0x7EE632,y,2);}
    static void Fixture(SpellShuffleMachine m,int owner,int depth)
    {
        Array.Clear(m.Memory,0x7E0000,0x20000);m.P=0;m.DB=0x7E;m.DP=0;m.S=0x1FF;Wall(m,489,0x61,128);
        int a=0x7EE000+owner;m.Write(0x7E0014,owner,2);m.Write(a+4,128+depth,2);m.Write(a+0x20,74,2);m.Write(a+0x22,84,2);m.Write(a+0x74,0x8E,1);m.Write(a+0x83,2,1);m.Write(a+0x84,1,1);
        byte[] body={0xF9,0xF0,0xC8,0x25,0xF8,0,0xCA,0x25},weapon={0xFC,0xFB,0x68,0xA1};
        Array.Copy(body,0,m.Memory,a+0x90,body.Length);Array.Copy(weapon,0,m.Memory,a+0xD0,4);m.Write(0x7E0059,1,1);
    }
    static void Emit(SpellShuffleMachine m,int owner,bool weapon)
    {
        m.S=0x1FF;m.P=weapon?0:0x20;m.X=owner;m.Write(0x7E0014,owner,2);
        if(weapon){m.Y=0xE0D0+owner;m.Write(0x7E0002,m.Read(0x7EE084+owner,1)&15,2);m.Run(0xC0E5F5,true);}else m.Run(0xC0E5CE,true);
        Check(m.S==0x1FF&&m.DB==0x7E&&m.DP==0,"Actor OAM emitter ABI changed.");
    }
    public static string Oam(byte[] fix4,byte[] fix5)
    {
        var a=new SpellShuffleMachine(fix4);var b=new SpellShuffleMachine(fix5);int cases=0;
        foreach(int owner in new[]{0,0x200,0x400})foreach(int depth in new[]{39,44,56})foreach(int mode in new[]{0,1,2,3,4,5}){
            foreach(var m in new[]{a,b}){Fixture(m,owner,depth);
                if(mode==1)m.Write(0x7EE0D0+owner,70,1); // no overlap
                if(mode==2)m.Write(0x7EE060+owner,0x40,1); // status animation, not normal weapon
                if(mode==3)m.Write(0x7EE116+owner,1,1); // spell/charge packet
                if(mode==4)m.Write(0x7EE083+owner,0,1); // no visible body
                if(mode==5)m.Write(0x7E00DC,490,2);
                Emit(m,owner,true);if(mode!=4)Emit(m,owner,false);
            }
            int count=a.Read(0x7E007C,2)/4;Check(count==b.Read(0x7E007C,2)/4,"OAM count changed.");
            for(int i=0;i<count;i++){
                int p=0x7E0800+i*4,old=a.Read(p+2,2),now=b.Read(p+2,2);bool changed=i==0&&mode==0&&depth>=40;
                Check(a.Read(p,2)==b.Read(p,2)&&now==(changed?old|0x3000:old),"Coherent actor output scope failed.");
            }
            for(int p=0x7EE000;p<0x7EE600;p++)Check(a.Memory[p]==b.Memory[p],"Render hook changed actor/weapon/attack state.");
            cases++;
        }
        return "PASS "+cases+" actual normal-weapon + body emitter cases; all physical slots, near/far, inactive/status/spell/no-body/no-overlap exclusions; only overlapping weapon priority changes.";
    }
    static int[] Decode(SpellShuffleMachine m,byte[] r,int species,bool right,int animation,int map=489)
    {
        m.P=0;m.DB=0x7E;m.DP=0x200;m.S=0x1FF;Wall(m,map,species,128);m.X=right?0xEA00:0xE800;int at=0x7E0000+m.X;
        m.Write(0x7E0287,m.X,2);m.Write(0x7E0289,0xF800,2);m.Write(at+0x8E,right?0x8009:0x7EC3,2);m.Write(at+0xB0,0xE600,2);m.Write(at+0x98,right?0x1841:0x1801,2);
        m.A=animation;m.Run(0xC21394,true);m.Write(0x7E0278,0xC1,1);m.X=right?0xEA00:0xE800;m.Run(0xC213EB,true);m.X=right?0xEA00:0xE800;m.Run(0xC21C37,true);
        int n=m.Read(0x7EF800,1),lo=999,hi=-999;for(int i=0;i<n;i++){int x=(sbyte)m.Read(0x7EF801+i*4,1);lo=Math.Min(lo,x);hi=Math.Max(hi,x+16);}
        return new[]{(int)(sbyte)m.Read(at+0xC8,1),(int)(sbyte)m.Read(at+0xC9,1),m.Read(at+0xCA,1),m.Read(at+0xCB,1),(lo+hi)/2};
    }
    static int[] Sword(byte[] r)
    {
        // Native WEAPON decoder and its C0/C2 attack rectangle. C0:F645 decodes
        // the CHARACTER hurtbox (C8/CA), not a Sword attack; do not use that as
        // a melee reach test. Sword's native D4 table is 31E2, upward tip frame102.
        var m=new SpellShuffleMachine(r){P=0,DB=0x7E,X=0x200};
        m.Write(0x7E0014,0x200,2);m.Write(0x7E0012,0xD4,1);m.Write(0x7EE26A,0x31E2,2);m.Write(0x7EE226,102*2,2);m.Write(0x7EE26C,0x1000,2);m.Write(0x7EE274,0x8E,1);m.Run(0xC0F227,true);
        int[] box={(sbyte)m.Read(0x7EE2C0,1),(sbyte)m.Read(0x7EE2C1,1),m.Read(0x7EE2C2,1),m.Read(0x7EE2C3,1)};
        Check(box.SequenceEqual(new[]{-4,-30,8,8}),"Native Sword asset/attack rectangle changed.");return box;
    }
    static bool Contact(byte[] r,int[] weapon,int x,int y,int targetX,int targetY,int[] target)
    {
        var m=new SpellShuffleMachine(r){P=0,DB=0x7E};m.Write(0x7E0006,targetX<x?128:0,1);m.Write(0x7E0007,targetY<y?128:0,1);m.Write(0x7E000A,Math.Abs(targetX-x),1);m.Write(0x7E000B,Math.Abs(targetY-y),1);
        for(int i=0;i<4;i++){m.Write(0x7E0010+i,weapon[i],1);m.Write(0x7E0014+i,target[i],1);}m.Run(0xC1D42A,true);return (m.P&1)==0;
    }
    public static string Targets(byte[] fix4,byte[] fix5)
    {
        var a=new SpellShuffleMachine(fix4);var b=new SpellShuffleMachine(fix5);int cases=0;int[] sword=Sword(fix5);
        foreach(int species in new[]{0x58,0x61})foreach(bool right in new[]{false,true})foreach(int frame in new[]{0x118,0x119,0x11A}){
            int[] old=Decode(a,fix4,species,right,frame),now=Decode(b,fix5,species,right,frame);
            Check(old[0]==(right?-16:16)&&now[0]==now[4]&&now[0]==(right?-24:24),"Eye target/art center mismatch.");
            Check(now[1]==old[1]&&now[2]==8&&now[3]==8,"Eye dimensions/Y changed.");
            int eye=right?256:128,x=eye+now[0]+4,y=144+30;
            Check(Contact(fix5,sword,x,y,eye,144,now),"Native Sword cannot contact displayed eye center.");
            Check(!Contact(fix4,sword,x,y,eye,144,old),"Displaced eye negative control did not reproduce.");cases++;
        }
        // Original rooms and unrelated actors remain outside this patch.
        foreach(int map in new[]{166,407,377,488}){
            var m=new SpellShuffleMachine(fix5){P=0,DB=0x7E,DP=0x200,X=0xE800,Y=2};Wall(m,map,0x61,128);m.Write(0x7EE88E,0x7EC3,2);m.Write(0x7EE8B0,0xE600,2);m.Write(0x7EE8CA,0x0808,2);m.Write(0x7E0279,0x7F9000,3);m.Write(0x7F9002,16,2);Stop(m,0xC21E12,0xC21E17);Check(m.Read(0x7EE8C8,2)==16,"Eye fix escaped diagnostic map.");
        }
        return "PASS "+cases+" native eye animation/frame/mirroring cases for both walls; +/-16 -> +/-24 matches actual visible iris centers, 8x8 retained; real native Sword C0/C2 decode + C1D42A contact and displaced-box negatives; native/other maps unchanged.";
    }
    public static string FrostTargets(byte[] control)
    {
        byte[] r=(byte[])control.Clone();var c=new RandoContext();c.workingOffset=0x3F0400;
        Check(r.Skip(c.workingOffset).Take(1024).All(v=>v==0),"Frost test allocation occupied.");
        WallForegroundPriority.InstallEyeTargets(r,c,364);
        foreach(int species in new[]{0x58,0x61})foreach(bool right in new[]{false,true})foreach(int frame in new[]{0x118,0x119,0x11A}){
            int[] before=Decode(new SpellShuffleMachine(control),control,species,right,frame,364),after=Decode(new SpellShuffleMachine(r),r,species,right,frame,364);
            Check(after[0]==after[4]&&after.Skip(1).SequenceEqual(before.Skip(1)),"Frost eye correction altered frame geometry.");
        }
        for(int i=0;i<r.Length;i++)if(!(i>=0x21E12&&i<0x21E17||i>=0x3F0400&&i<c.workingOffset))Check(r[i]==control[i],"Accepted Frost position/scene/events changed.");
        return "PASS Frost in-memory eye adapter: both species, both eyes, three frames; accepted anchor, graphics, collision and events unchanged. Preserved Frost ROM not rewritten.";
    }

    public static string Prizes(byte[] fix4,byte[] fix5){return ShadeEmptyPrizeChecks.Prizes(fix4,fix5);}

    public static string CapturedState(byte[] fix4,byte[] fix5,byte[] ram,byte[] vram,byte[] ppu)
    {
        Check(ram.Length==0x20000&&vram.Length==65536,"Incomplete native snapshot.");
        int oamAt=-1;for(int i=0;i<=ppu.Length-544;i++)if(Enumerable.Range(0,16).All(j=>ppu[i+j]==ram[0x800+j])){oamAt=i;break;}
        Check(oamAt>=0,"Actual PPU OAM is not the captured WRAM output.");
        for(int i=0;i<512;i++)Check(ppu[oamAt+i]==ram[0x800+i],"PPU/WRAM OAM differs.");
        int girlHead=17,girlTorso=18,weapon=16;
        Check((ram[0x800+girlHead*4+3]&0x30)==0x30&&(ram[0x800+girlTorso*4+3]&0x30)==0x30,"Captured body is not already priority3.");
        Check((ram[0x800+weapon*4+3]&0x30)==0x20,"Captured masking weapon is not priority2.");
        Func<int,int,int,int> pixel=(entry,sx,sy)=>{
            int x=ram[0x800+entry*4],y=ram[0x801+entry*4],tile=ram[0x802+entry*4],attr=ram[0x803+entry*4];
            int dx=sx-x,dy=(sy-y)&255;if(dx<0||dx>=16||dy>=16)return 0;
            if((attr&64)!=0)dx=15-dx;if((attr&128)!=0)dy=15-dy;
            int at=(0xC000+((attr&1)!=0?0x2000:0)+((tile+(dy/8)*16+dx/8)&255)*32)&65535,c=0;
            for(int bit=0;bit<4;bit++)c|=((vram[(at+(dy%8)*2+(bit/2)*16+bit%2)&65535]>>(7-dx%8))&1)<<bit;return c;
        };
        Func<int,int,bool> bg2=(sx,sy)=>{
            int x=(sx+24)&511,y=(sy+8)&255,tx=x/8,ty=y/8,at=0x7000+(tx/32)*0x800+ty*64+(tx%32)*2;
            int tile=vram[at]|vram[at+1]<<8,dx=x%8,dy=y%8;
            if((tile&0x4000)!=0)dx=7-dx;if((tile&0x8000)!=0)dy=7-dy;
            int chr=(tile&1023)*32,color=0;for(int bit=0;bit<4;bit++)color|=((vram[chr+dy*2+(bit/2)*16+bit%2]>>(7-dx))&1)<<bit;
            return color!=0&&(tile&0x2000)!=0;
        };
        int hidden=0;
        foreach(int target in new[]{girlHead,girlTorso}){
            int x=ram[0x800+target*4],y=ram[0x801+target*4];
            for(int yy=y;yy<y+16;yy++)for(int xx=x;xx<x+16;xx++){
                if(pixel(target,xx,yy)==0||!bg2(xx,yy))continue;
                int first=-1;for(int i=0;i<target;i++)if(pixel(i,xx,yy)!=0){first=i;break;}
                if(first>=0&&(ram[0x803+first*4]&0x30)<0x30)hidden++;
            }
        }
        Check(hidden==118,"Actual captured OBJ-selection/BG2 loss did not reproduce the 118 missing body pixels.");
        var a=new SpellShuffleMachine(fix4);var b=new SpellShuffleMachine(fix5);
        foreach(var m in new[]{a,b}){
            Array.Copy(ram,0,m.Memory,0x7E0000,ram.Length);m.S=0x1FF;m.DB=0x7E;m.DP=0;
            foreach(var actor in new[]{new[]{0x400,3},new[]{0,10},new[]{0x200,16}}){m.Write(0x7E007C,actor[1]*4,2);m.Write(0x7E0059,1,1);Emit(m,actor[0],true);Emit(m,actor[0],false);}
        }
        for(int i=0;i<512;i++)Check(a.Memory[0x7E0800+i]==ram[0x800+i],"Native captured replay differs from actual final OAM at "+i);
        int remaining=0;
        foreach(int target in new[]{girlHead,girlTorso}){
            int x=ram[0x800+target*4],y=ram[0x801+target*4];
            for(int yy=y;yy<y+16;yy++)for(int xx=x;xx<x+16;xx++){
                if(pixel(target,xx,yy)==0||!bg2(xx,yy))continue;
                int first=-1;for(int i=0;i<target;i++)if(pixel(i,xx,yy)!=0){first=i;break;}
                if(first>=0&&(b.Read(0x7E0803+first*4,1)&0x30)<0x30)remaining++;
            }
        }
        Check(remaining==0,"Captured lower-priority OBJ still masks body behind BG2.");
        for(int i=0;i<28;i++)Check(a.Read(0x7E0800+i*4,2)==b.Read(0x7E0800+i*4,2),"Captured actor moved.");
        return "PASS actual Fix4 snapshot: 118 opaque Girl body pixels lost through earlier priority2 weapons + high BG2. Actual native actor emission reproduces final hardware OAM exactly; coherent overlapping weapons reduce those losses to zero, with positions/tiles unchanged. This is a captured-frame pixel/priority replay, not a new Fix5 emulator playthrough.";
    }
}
