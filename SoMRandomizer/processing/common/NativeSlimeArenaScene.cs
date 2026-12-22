using System;
using System.Linq;
using System.Collections.Generic;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;
using SoMRandomizer.util;

namespace SoMRandomizer.processing.common
{
// Exact native crystal scenery for an ordinary boss in a native slime room.
// Built from the supplied ROM; no ROM-derived graphics are embedded.
// Remapped BG IDs retain native collision records and indexed event IDs.
public sealed class NativeSlimeArenaScene
{
    public int Map,Width,Height,GlyphCount,TileCount,PaletteCount,Hook,Start,End;
    public byte[] Bg,Fg,Ids,Definitions,Collisions,ForegroundCollisions,Graphics,Palettes;
    // Kettle Kin animates native colour slots 6/14 in BG1. Preserve its
    // original banks and every native colour index instead of relocating it.
    int paletteBaseOverride,paletteLimitOverride;
    public int PaletteBase {get{return paletteLimitOverride>0?2:paletteBaseOverride==1||Map==46||Map==495?1:2;}}
    internal Dictionary<int,int> IndexedTileAliases {get; private set;}
    public ushort[] Pixels;
    public ushort Backdrop;
    ushort[] ColorSources;
    int[] retainedBanks;
    public int SimplifiedPixels,MaximumColourError,ReducedTileCells;
    public long MaximumTileColourError;public ushort[] UnreducedPixels;public bool[] Coverage;
    static void Check(bool b,string why){if(!b)throw new Exception(why);}
    static ushort Word(byte[] r,int at){return (ushort)(r[at]|r[at+1]<<8);}
    static void Put(byte[] r,int at,int v){r[at]=(byte)v;r[at+1]=(byte)(v>>8);}
    static int WidthFor(byte[] r,int map){return (NativeAdditionalBg2Placements.IsScene(map)||map==361||map==434||map==226||map==495||map==72||map==260||map==79||map==46||map==277||map==317||map==347||map==364||map==100||map==237||map==244)?VanillaMapUtil.getMapPieceReference(r,map).bgPieces.Concat(VanillaMapUtil.getMapPieceReference(r,map).fgPieces).Max(p=>p.xPos+VanillaMapUtil.loadVanillaMapPiece(r,p.pieceIndex).GetLength(0)):map==377?32:24;}
    static int HeightFor(byte[] r,int map){return (NativeAdditionalBg2Placements.IsScene(map)||map==361||map==434||map==226||map==495||map==72||map==260||map==79||map==46||map==277||map==317||map==347||map==364||map==100||map==237||map==244)?VanillaMapUtil.getMapPieceReference(r,map).bgPieces.Concat(VanillaMapUtil.getMapPieceReference(r,map).fgPieces).Max(p=>p.yPos+VanillaMapUtil.loadVanillaMapPiece(r,p.pieceIndex).GetLength(1)):map==377?28:24;}
    public static byte[] Layer(byte[] r,int map,bool foreground,int flag34){
        int w=WidthFor(r,map),h=HeightFor(r,map);var result=new byte[w*h];
        var refs=VanillaMapUtil.getMapPieceReference(r,map);
        foreach(var p in foreground?refs.fgPieces:refs.bgPieces){
            if(p.eventVisibilityFlagId!=0&&!(p.eventVisibilityValueLow==0&&p.eventVisibilityValueHigh==15)){int effective=flag34;if((map==143||map==430)&&NativeAdditionalBg2Placements.SceneFlags(map).Contains(p.eventVisibilityFlagId)){int bit=Array.IndexOf(NativeAdditionalBg2Placements.SceneFlags(map),(int)p.eventVisibilityFlagId);effective=(flag34&(1<<bit))!=0?NativeAdditionalBg2Placements.SceneThreshold(map,bit):0;}Check((map==143||map==430)&&NativeAdditionalBg2Placements.SceneFlags(map).Contains(p.eventVisibilityFlagId)||(NativeAdditionalBg2Placements.IsScene(map)&&p.eventVisibilityFlagId==NativeAdditionalBg2Placements.Flag(map))||(map==434&&p.eventVisibilityFlagId==0x40)||(map==226&&p.eventVisibilityFlagId==0x46)||(map==377&&p.eventVisibilityFlagId==0x34)||(map==347&&p.eventVisibilityFlagId==0x2C)||(map==277&&p.eventVisibilityFlagId==0xA9)||(map==317&&p.eventVisibilityFlagId==0xA4),"Unknown conditional scene.");if(effective<p.eventVisibilityValueLow||effective>p.eventVisibilityValueHigh)continue;}
            var a=VanillaMapUtil.loadVanillaMapPiece(r,p.pieceIndex);
            for(int y=0;y<a.GetLength(1);y++)for(int x=0;x<a.GetLength(0);x++)result[(y+p.yPos)*w+x+p.xPos]=a[x,y];
        }return result;
    }
    static int Index(byte[] raw,int tile,int x,int y){int a=tile*32+y*2;int c=0;for(int b=0;b<4;b++)c|=((raw[a+(b/2)*16+b%2]>>(7-x))&1)<<b;return c;}
    static int Pixel(byte[] raw,ushort tile,int x,int y){return Index(raw,tile&1023,(tile&0x4000)!=0?7-x:x,(tile&0x8000)!=0?7-y:y);}
    static string Key(IEnumerable<ushort> a){return String.Join(",",a.OrderBy(v=>v).Select(v=>v.ToString("X4")).ToArray());}
    static byte[] Encode(byte[] indices){var b=new byte[32];for(int y=0;y<8;y++)for(int x=0;x<8;x++)for(int bit=0;bit<4;bit++)b[y*2+bit/2*16+bit%2]|=(byte)(((indices[y*8+x]>>bit)&1)<<(7-x));return b;}
    public static NativeSlimeArenaScene Create(byte[] r,int map,int flag34=3,bool nativeInitialTiles=false,int paletteBase=0,int paletteLimit=0)
    {
        // Preserve the existing Undine floor edits made by the native slot
        // process. Apply that recipe to a private source copy, never to another
        // production encounter or its objects.
        if(map==434){r=(byte[])r.Clone();VanillaBossMaps.HYDRA.process(r,0x57);}
        if(map==277){r=(byte[])r.Clone();VanillaBossMaps.TONPOLE.process(r,0x71);}
        if(map==290){r=(byte[])r.Clone();VanillaBossMaps.TROPICALLO.process(r,0x57);}
        if(map==325||map==408){r=(byte[])r.Clone();NativeAdditionalBg2Placements.PrepareLayers(r,map,0x57);}
        Check(NativeAdditionalBg2Placements.IsScene(map)||map==361||map==434||map==226||map==495||map==72||map==260||map==79||map==377||map==488||map==489||map==46||map==277||map==317||map==347||map==364||map==100||map==237||map==244,"Unknown native scene.");
        Check(paletteBase==0||paletteBase==1,"Unreviewed background palette base");
        Check(paletteLimit==0||paletteLimit==4,"Unreviewed native wall palette budget");
        var s=new NativeSlimeArenaScene{Map=map,Width=WidthFor(r,map),Height=HeightFor(r,map),paletteBaseOverride=paletteBase,paletteLimitOverride=paletteLimit};
        if(paletteLimit>0||map==325||map==408||map==143||map==430)s.Coverage=new bool[s.Width*16*s.Height*16];
        s.Bg=Layer(r,map,false,flag34);s.Fg=Layer(r,map,true,flag34);s.Pixels=new ushort[s.Width*16*s.Height*16];if(map==237||map==244||map==46)s.ColorSources=new ushort[s.Pixels.Length];
        if(NativeAdditionalBg2Placements.IsScene(map)||map==361||map==434||map==226||map==495||map==72||map==260||map==79||map==377||map==46||map==277||map==317||map==347||map==364||map==100||map==237||map==244){
            int header=VanillaMapUtil.getObjectOffset(r,map),tileset=r[header+2]&63;
            if(map==100||map==237||map==244)s.Backdrop=Word(r,0x80107+r[header+5]*9); // Native C2AA88 display-record backdrop.
            int bgHalf=(r[header+2]&0x40)!=0?192:0,fgHalf=(r[header+2]&0x80)!=0?192:0;
            byte[] v=DecodeNativeBackground(r,map,NativeAdditionalBg2Placements.IsScene(map)||map==361||map==434||map==226||map==495||map==72||map==260||map==79||nativeInitialTiles||map==347||map==46||map==277||map==317);
            var tiles=VanillaTilesetUtil.DecodeTileset16(VanillaTilesetUtil.getCompressedVanillaTileset16(r,tileset));
            var pal=VanillaPaletteUtil.getMapPaletteSet(r,VanillaMapUtil.getHeader(r,map).getPaletteSet());ushort[] colors=new ushort[128];
            for(int p=1;p<8;p++)for(int c=1;c<16;c++)colors[p*16+c]=(ushort)(pal.getColor(p-1,c-1).getRed()/8|pal.getColor(p-1,c-1).getGreen()/8<<5|pal.getColor(p-1,c-1).getBlue()/8<<10);
            // Fire Gigas's stained glass crosses opaque stone glyphs. Flattening
            // both native palettes gives 36 glyphs with more than 16 colours;
            // changing palette-group order cannot encode them in SNES 4bpp.
            // Recolour ONLY that decorative overlay to its underlying stone
            // palette. Native terrain pixels, shapes and both collision planes
            // stay intact. Other arenas retain their accepted exact colours.
            bool additionalScene=NativeAdditionalBg2Placements.IsScene(map);
            var opaque=new Dictionary<ushort,bool>();var decor=new Dictionary<int,ushort>();
            for(int y=0;y<s.Height*16;y++)for(int x=0;x<s.Width*16;x++){
                int cell=y/16*s.Width+x/16,part=(y%16/8)*2+x%16/8; // native TL,TR,BL,BR
                Check(s.Bg[cell]<192&&s.Fg[cell]<192,"Event-coded tiles require a separate adapter.");
                ushort a=tiles.Tiles[bgHalf+s.Bg[cell]].Tiles[part].ToBinary(),b=tiles.Tiles[fgHalf+s.Fg[cell]].Tiles[part].ToBinary();
                int ac=Pixel(v,a,x%8,y%8),bc=Pixel(v,b,x%8,y%8);
                // Mode1 orders BG1 above BG2 at equal priority. The roof's
                // distant landscape is low BG2 behind its opaque low BG1 floor;
                // treating every nonzero BG2 pixel as foreground replaces the roof.
                bool foreground=bc!=0&&((!additionalScene&&map!=434&&map!=226&&map!=495&&map!=72&&map!=260&&map!=79&&map!=100&&map!=237&&map!=244&&map!=347&&map!=277&&map!=317&&map!=46)||ac==0||((b&0x2000)!=0&&(a&0x2000)==0));
                ushort front=colors[((b>>10)&7)*16+bc];
                if((map==226||map==495)&&foreground&&((a>>10)&7)!=0){
                    bool solid;if(!opaque.TryGetValue(a,out solid)){
                        solid=false;for(int yy=0;yy<8;yy++)for(int xx=0;xx<8;xx++)solid|=Pixel(v,a,xx,yy)!=0;
                        opaque[a]=solid;
                    }
                    if(solid)front=FireDecorativeColor(colors,(a>>10)&7,front,decor);
                }
                s.Pixels[y*s.Width*16+x]=foreground?front:ac!=0?colors[((a>>10)&7)*16+ac]:s.Backdrop;
                if(s.Coverage!=null)s.Coverage[y*s.Width*16+x]=foreground||ac!=0;
                if(s.ColorSources!=null)s.ColorSources[y*s.Width*16+x]=(ushort)(foreground?((b>>10)&7)*16+bc:ac!=0?((a>>10)&7)*16+ac:0);
            }
            if(NativeAdditionalBg2Placements.IsScene(map)||paletteLimit>0){
                // Reuse Fire's nearest native scenery-colour mapping, and the
                // fixed-bank packer used by Kettle/fortress palette ownership.
                // No boss, OBJ or gameplay resources enter this compilation.
                s.retainedBanks=Enumerable.Range(1,7).OrderByDescending(bank=>tiles.Tiles.Sum(tile=>tile.Tiles.Count(q=>((q.ToBinary()>>10)&7)==bank))).ThenBy(bank=>bank).Take(paletteLimit>0?paletteLimit:5).ToArray();
                s.ColorSources=new ushort[s.Pixels.Length];
                for(int ty=0;ty<s.Height*16;ty+=8)for(int tx=0;tx<s.Width*16;tx+=8){
                    long best=long.MaxValue;int chosen=0;
                    foreach(int bank in s.retainedBanks){long error=0;for(int yy=0;yy<8;yy++)for(int xx=0;xx<8;xx++){int at=(ty+yy)*s.Width*16+tx+xx;ushort from=s.Pixels[at];if(from==s.Backdrop&&(s.Coverage==null||!s.Coverage[at]))continue;ushort to=FireDecorativeColor(colors,bank,from,decor);int dr=(from&31)-(to&31),dg=((from>>5)&31)-((to>>5)&31),db=((from>>10)&31)-((to>>10)&31);error+=dr*dr+dg*dg+db*db;}if(error<best){best=error;chosen=bank;}}
                    for(int yy=0;yy<8;yy++)for(int xx=0;xx<8;xx++){int i=(ty+yy)*s.Width*16+tx+xx;ushort from=s.Pixels[i];if(from==s.Backdrop&&(s.Coverage==null||!s.Coverage[i]))continue;ushort to=FireDecorativeColor(colors,chosen,from,decor);int dr=(from&31)-(to&31),dg=((from>>5)&31)-((to>>5)&31),db=((from>>10)&31)-((to>>10)&31);s.MaximumColourError=Math.Max(s.MaximumColourError,dr*dr+dg*dg+db*db);if(from!=to)s.SimplifiedPixels++;s.Pixels[i]=to;int index=Enumerable.Range(1,15).First(ii=>colors[chosen*16+ii]==to);s.ColorSources[i]=(ushort)(chosen*16+index);}
                }
            }
        }else        {
            // Native crystal helper animation173 starts with DB:FE78, 18
            // 16x16 OBJ pieces around (192,192). Resource23 supplies IDs40-5F;
            // palette7E normally occupies OBJ6, which Mantis also owns.
            // Baking scenery into BG1 avoids that real OBJ/palette conflict.
            Check(r[0x1BFE78]==18&&r[0x1BFE79]==0,"Native crystal frame changed.");
            var raw=DecodeResource(r,0x23);int pal=0x20000+Word(r,0x10BB24+0x7E*2);
            for(int n=0;n<18;n++){
                int a=0x1BFE7A+4*n,x0=192+(sbyte)r[a],y0=192+(sbyte)r[a+1],tile=r[a+2];
                Check(r[a+3]==12&&tile>=0x40&&tile<=0x44,"Unexpected crystal flip/palette/tile.");
                for(int y=0;y<16;y++)for(int x=0;x<16;x++){
                    int c=Index(raw,(tile&31)+y/8*16+x/8,x%8,y%8);
                    if(c!=0)s.Pixels[(y0+y)*s.Width*16+x0+x]=Word(r,pal+c*2);
                }
            }
        }
        try{s.Pack(r);return s;}
        catch(SceneryPaletteOverflow){
            // Some rooftop foreground/background unions require six exact
            // palettes. Reuse the accepted bounded scenery simplifier only
            // for that overflow; boss/OBJ colours and collision are untouched.
            Check((map==100||map==364)&&paletteLimit==0,"Unexpected scenery fallback owner");
            return Create(r,map,flag34,nativeInitialTiles,paletteBase,4);
        }
    }
    static ushort FireDecorativeColor(ushort[] colors,int bank,ushort source,Dictionary<int,ushort> cache)
    {
        int key=bank*65536+source;ushort result;if(cache.TryGetValue(key,out result))return result;
        int distance=int.MaxValue;result=ushort.MaxValue;
        for(int i=1;i<16;i++){
            ushort candidate=colors[bank*16+i];int red=(source&31)-(candidate&31),green=((source>>5)&31)-((candidate>>5)&31),blue=((source>>10)&31)-((candidate>>10)&31);
            int d=red*red+green*green+blue*blue;
            if(d<distance||d==distance&&candidate<result){distance=d;result=candidate;}
        }
        cache.Add(key,result);return result;
    }
    public static byte[] DecodeNativeBackground(byte[] rom,int map,bool nativeInitialTiles=false)
    {
        int header=VanillaMapUtil.getObjectOffset(rom,map),index=rom[header]&63;
        int begin=0xC0000+Word(rom,0xCE27E+index*2),end=0xC0000+Word(rom,0xCE280+index*2);
        var output=new byte[65536];int dest=0;
        for(int at=begin;at<end;at+=3){
            Check(at+2<end,"Native graphics descriptor bounds changed.");
            int token=Word(rom,at),kind=token>>13,count=rom[at+2]+1,id=token&8191;
            int group=kind<4?0:kind<6?3:kind==6?6:9;
            int baseAt=0xCE270+group,source=rom[baseAt]|rom[baseAt+1]<<8|rom[baseAt+2]<<16;
            int bytes=group==0?16:group==3?24:group==6?32:64;
            source+=id*bytes;
            for(int tile=0;tile<count;tile++){
                Check(source+bytes<=rom.Length&&dest+(group==9?64:32)<=output.Length,"Native graphics source/output bounds changed.");
                if(group>=6){Array.Copy(rom,source,output,dest,bytes);dest+=bytes;}
                else{
                    Array.Copy(rom,source,output,dest,16);dest+=16;
                    if(group==0){for(int y=0;y<8;y++){output[dest++]=(byte)((token&0x4000)!=0?255:0);output[dest++]=(byte)((token&0x2000)!=0?255:0);}}
                    else{for(int y=0;y<8;y++){output[dest++]=rom[source+16+y];output[dest++]=(byte)((token&0x2000)!=0?255:0);}}
                }
                // Native 4bpp/8bpp descriptors use one hardware DMA. Its
                // source offset wraps within the selected 64KiB bank (the
                // Sandship descriptor crosses $DF:FFFF); it never reads the
                // randomizer's expanded-ROM data in the following bank.
                source=group>=6?(source&0xFF0000)|((source+bytes)&0xFFFF):source+bytes;
            }
        }
        if(map==237||map==244||nativeInitialTiles){
            // Native C1F5D0 also loads eight static blocks after the descriptors.
            int table=0x80441+rom[0x80400+rom[header]]*2;
            for(int n=0;n<8;n++)Array.Copy(rom,0x1C8000+(rom[table+n]&63)*0x200,output,0x6C00+n*128,128);
        }
        return output;
    }
    static byte[] DecodeResource(byte[] rom,int id)
    {
        // Native C224C3/C224F1: one MSB-first control byte per eight
        // output bytes; unset bits repeat the byte two positions earlier.
        int at=0x10BC52+id*8,src=(rom[at]<<16)|Word(rom,at+2),length=Word(rom,at+6);
        src-=0xC00000;var data=new byte[length];int pos=0;
        Check(src>=0&&src<rom.Length&&(length&7)==0,"Native crystal resource bounds changed.");
        while(pos<length){int mask=rom[src++];for(int bit=7;bit>=0;bit--){
            data[pos]=(mask&(1<<bit))!=0?rom[src++]:(pos<2?(byte)0:data[pos-2]);pos++;
        }}return data;
    }
    public void ShareAtlas(byte[] original,params NativeSlimeArenaScene[] other){if(Map==325||Map==408){original=(byte[])original.Clone();NativeAdditionalBg2Placements.PrepareLayers(original,Map,0x57);}if(Map==290){original=(byte[])original.Clone();VanillaBossMaps.TROPICALLO.process(original,0x57);}if(Map==434){original=(byte[])original.Clone();VanillaBossMaps.HYDRA.process(original,0x57);}Pack(original,other);}
    sealed class DecorativeTile
    {
        public string Key,Group;public int Cell,Count;public ushort[] Words;
    }
    void ReduceDecorativeTiles(byte[] original,NativeSlimeArenaScene scene,ushort[] words,int sceneryLimit,int firstIndexedTile)
    {
        if(paletteLimitOverride==0&&Map!=325&&Map!=408&&Map!=143&&Map!=430)return;
        int header=VanillaMapUtil.getObjectOffset(original,Map),first=(original[header+2]&63)*384+((original[header+2]&64)!=0?192:0);
        var variants=new Dictionary<string,DecorativeTile>();var cells=new DecorativeTile[Width*Height];
        for(int y=0;y<Height;y++)for(int x=0;x<Width;x++){
            int cell=y*Width+x;
            if(scene.Bg[cell]>=firstIndexedTile)continue;
            int collision=original[0xB0400+first+scene.Bg[cell]];var mask=new byte[32];
            for(int yy=0;yy<16;yy++)for(int xx=0;xx<16;xx++)if(scene.Coverage!=null?scene.Coverage[(y*16+yy)*Width*16+x*16+xx]:scene.Pixels[(y*16+yy)*Width*16+x*16+xx]!=Backdrop)mask[(yy*16+xx)/8]|=(byte)(1<<((yy*16+xx)%8));
            string group=String.Join(",",Enumerable.Range(0,4).Select(n=>original[0xB0000+collision*4+n]))+":"+Convert.ToBase64String(mask);
            ushort[] w={words[y*2*Width*2+x*2],words[y*2*Width*2+x*2+1],words[(y*2+1)*Width*2+x*2],words[(y*2+1)*Width*2+x*2+1]};
            string key=group+":"+String.Join(",",w);DecorativeTile tile;
            if(!variants.TryGetValue(key,out tile)){tile=new DecorativeTile{Key=key,Group=group,Cell=cell,Words=w};variants.Add(key,tile);}tile.Count++;cells[cell]=tile;
        }
        if(variants.Count<=sceneryLimit)return;
        var kept=variants.Values.GroupBy(v=>v.Group).Select(g=>g.OrderByDescending(v=>v.Count).ThenBy(v=>v.Key,StringComparer.Ordinal).First()).ToList();
        Check(kept.Count<=sceneryLimit,"Native collision/silhouette groups exceed 192; no lossy boundary fallback.");
        foreach(var v in variants.Values.OrderByDescending(v=>v.Count).ThenBy(v=>v.Key,StringComparer.Ordinal)){if(kept.Count==sceneryLimit)break;if(!kept.Contains(v))kept.Add(v);}
        var replacements=new Dictionary<DecorativeTile,DecorativeTile>();
        foreach(var v in variants.Values.Where(v=>!kept.Contains(v))){
            long best=long.MaxValue;DecorativeTile chosen=null;int vx=v.Cell%Width,vy=v.Cell/Width;
            foreach(var k in kept.Where(k=>k.Group==v.Group).OrderBy(k=>k.Key,StringComparer.Ordinal)){
                int kx=k.Cell%Width,ky=k.Cell/Width;long error=0;
                for(int yy=0;yy<16;yy++)for(int xx=0;xx<16;xx++){int a=scene.Pixels[(vy*16+yy)*Width*16+vx*16+xx],b=scene.Pixels[(ky*16+yy)*Width*16+kx*16+xx];int dr=(a&31)-(b&31),dg=((a>>5)&31)-((b>>5)&31),db=((a>>10)&31)-((b>>10)&31);error+=dr*dr+dg*dg+db*db;}
                if(error<best){best=error;chosen=k;}
            }
            Check(chosen!=null,"No equivalent decorative collision/silhouette representative.");replacements.Add(v,chosen);scene.MaximumTileColourError=Math.Max(scene.MaximumTileColourError,best);
        }
        if(scene.UnreducedPixels==null)scene.UnreducedPixels=(ushort[])scene.Pixels.Clone();
        // Representatives are never replaced, so copies cannot cascade.
        for(int cell=0;cell<cells.Length;cell++){DecorativeTile k;if(cells[cell]==null||!replacements.TryGetValue(cells[cell],out k))continue;int x=cell%Width,y=cell/Width,kx=k.Cell%Width,ky=k.Cell/Width;
            words[y*2*Width*2+x*2]=k.Words[0];words[y*2*Width*2+x*2+1]=k.Words[1];words[(y*2+1)*Width*2+x*2]=k.Words[2];words[(y*2+1)*Width*2+x*2+1]=k.Words[3];
            for(int yy=0;yy<16;yy++)for(int xx=0;xx<16;xx++){int to=(y*16+yy)*Width*16+x*16+xx,from=(ky*16+yy)*Width*16+kx*16+xx;scene.Pixels[to]=scene.Pixels[from];if(scene.ColorSources!=null)scene.ColorSources[to]=scene.ColorSources[from];}
            scene.ReducedTileCells++;
        }
    }
    ushort[] TileWords(ushort[] words,int x,int y)
    {
        int top=y*4*Width+x*2;
        return new[]{words[top],words[top+1],words[top+2*Width],words[top+2*Width+1]};
    }
    sealed class SceneryPaletteOverflow:Exception{}
    void Pack(byte[] original,params NativeSlimeArenaScene[] other)
    {
        var scenes=new[]{this}.Concat(other).ToArray();
        Check(scenes.All(s=>s.Map==Map&&s.Width==Width&&s.Height==Height),"Shared atlas scene ownership/geometry differs.");
        int width=Width*16;ushort transparent=Backdrop;var sets=new Dictionary<string,HashSet<ushort>>();
        foreach(var scene in scenes)
        for(int y=0;y<Height*2;y++)for(int x=0;x<Width*2;x++){
            var set=new HashSet<ushort>{transparent};for(int yy=0;yy<8;yy++)for(int xx=0;xx<8;xx++)set.Add(scene.Pixels[(y*8+yy)*width+x*8+xx]);sets[Key(set)]=set;
        }
        int[] nativeBanks=retainedBanks??(Map==46?new[]{1,2}:Map==237?new[]{1,2,3,4,7}:Map==244?new[]{1,2,3,4,5}:null);
        var banks=new List<HashSet<ushort>>();ushort[][] colors;
        if(nativeBanks!=null){
            // Preserve each logical cycling group, including duplicate initial
            // RGB values. The native four-colour rotation remains unchanged.
            colors=new ushort[nativeBanks.Length][];var pal=VanillaPaletteUtil.getMapPaletteSet(original,VanillaMapUtil.getHeader(original,Map).getPaletteSet());
            for(int i=0;i<nativeBanks.Length;i++){colors[i]=new ushort[16];for(int n=1;n<16;n++){var c=pal.getColor(nativeBanks[i]-1,n-1);colors[i][n]=(ushort)(c.getRed()/8|c.getGreen()/8<<5|c.getBlue()/8<<10);}banks.Add(new HashSet<ushort>(colors[i]));}
        }else{
            foreach(var item in sets.OrderByDescending(p=>p.Value.Count).ThenBy(p=>p.Key,StringComparer.Ordinal)){
                if(banks.Any(b=>item.Value.IsSubsetOf(b)))continue;
                var fit=banks.Select((b,i)=>new{Count=b.Union(item.Value).Count(),I=i}).Where(p=>p.Count<=16).OrderBy(p=>p.Count).ThenBy(p=>p.I).FirstOrDefault();
                if(fit==null)banks.Add(new HashSet<ushort>(item.Value));else banks[fit.I].UnionWith(item.Value);
            }
            if(paletteLimitOverride==0&&((Map==100&&banks.Count>5)||(Map==364&&banks.Count>4)))throw new SceneryPaletteOverflow();
            colors=banks.Select(b=>new ushort[]{transparent}.Concat(b.Where(c=>c!=transparent).OrderBy(c=>c)).ToArray()).ToArray();
        }
        Check(banks.Count<=(Map==226||Map==495?6:((NativeAdditionalBg2Placements.IsScene(Map)||Map==434||Map==495||Map==72||Map==260||Map==79||Map==46||Map==277||Map==317||Map==347||Map==100||Map==237||Map==244)?5:4)),"Exact composition exceeds owned BG palette banks; no quantization allowed. Map="+Map+" Count="+banks.Count);PaletteCount=banks.Count;
        Palettes=new byte[banks.Count*32];
        for(int p=0;p<colors.Length;p++)for(int c=0;c<colors[p].Length;c++)Put(Palettes,p*32+c*2,colors[p][c]);
        var glyphs=new List<byte>();var lookup=new Dictionary<string,int>();
        var sceneWords=new Dictionary<NativeSlimeArenaScene,ushort[]>();
        foreach(var scene in scenes){
        ushort[] words=new ushort[Width*2*Height*2];
        for(int y=0;y<Height*2;y++)for(int x=0;x<Width*2;x++){
            var needed=new HashSet<ushort>();for(int yy=0;yy<8;yy++)for(int xx=0;xx<8;xx++)needed.Add(scene.Pixels[(y*8+yy)*width+x*8+xx]);
            int bank=banks.FindIndex(b=>needed.IsSubsetOf(b));var indices=new byte[64];
            if(nativeBanks==null){for(int yy=0;yy<8;yy++)for(int xx=0;xx<8;xx++)indices[yy*8+xx]=(byte)Array.IndexOf(colors[bank],scene.Pixels[(y*8+yy)*width+x*8+xx]);}
            else{
                bank=-1;
                for(int candidate=0;candidate<nativeBanks.Length&&bank<0;candidate++){
                    bool fits=true;var trial=new byte[64];
                    for(int yy=0;yy<8&&fits;yy++)for(int xx=0;xx<8;xx++){
                        int pixelAt=(y*8+yy)*width+x*8+xx,source=scene.ColorSources[pixelAt],index;
                        if(scene.Coverage!=null&&!scene.Coverage[pixelAt])index=0;
                        else if((Map==46&&source!=0)||(source&15)>=12){index=source&15;if(source/16!=nativeBanks[candidate]){fits=false;break;}}
                        else{int colourFirst=scene.Coverage!=null&&scene.Coverage[pixelAt]?1:0;index=Array.IndexOf(colors[candidate],scene.Pixels[pixelAt],colourFirst,12-colourFirst);if(index<0){fits=false;break;}}
                        trial[yy*8+xx]=(byte)index;
                    }
                    if(fits){bank=candidate;indices=trial;}
                }
                Check(bank>=0,"Tile combines incompatible native colour-cycle groups.");
            }
            ushort flip=0;byte[] data=Encode(indices);
            if(paletteLimitOverride>0||Map==143||Map==325||Map==408||Map==430){for(int variant=1;variant<4;variant++){var mirrored=new byte[64];for(int yy=0;yy<8;yy++)for(int xx=0;xx<8;xx++)mirrored[yy*8+xx]=indices[((variant&2)!=0?7-yy:yy)*8+((variant&1)!=0?7-xx:xx)];var candidate=Encode(mirrored);int order=0;for(int n=0;n<32&&order==0;n++)order=candidate[n].CompareTo(data[n]);if(order<0){data=candidate;flip=(ushort)(((variant&1)!=0?0x4000:0)|((variant&2)!=0?0x8000:0));}}}
            string key=Convert.ToBase64String(data);int id;
            if(!lookup.TryGetValue(key,out id)){id=glyphs.Count/32;lookup.Add(key,id);glyphs.AddRange(data);}
            words[y*Width*2+x]=(ushort)(id|flip|((bank+PaletteBase)<<10)); // low BG1 priority leaves native high BG2 wall visible
        }
        sceneWords.Add(scene,words);
        }

        int firstIndexedTile=192-VanillaMapUtil.getHeader(original,Map).getIndexedTileEventCount();
        int sceneryLimit=firstIndexedTile;
        // Keep the native ID for its first graphic. If packed foreground
        // differs across cells or states, reserve aliases from the top of
        // the ordinary range before packing any decorative tiles.
        var indexedIds=new Dictionary<string,int>();
        var assignedMarkers=new HashSet<int>();
        var aliases=new Dictionary<int,int>();
        var indexedCells=new Dictionary<NativeSlimeArenaScene,Dictionary<int,int>>();
        foreach(var scene in scenes)
        {
            var cells=new Dictionary<int,int>();
            indexedCells.Add(scene,cells);
            var words=sceneWords[scene];
            for(int cell=0;cell<scene.Bg.Length;cell++)
            {
                int native=scene.Bg[cell];
                if(native<firstIndexedTile)continue;
                string key=native+":"+String.Join(",",TileWords(words,cell%Width,cell/Width));
                if(!indexedIds.TryGetValue(key,out int id))
                {
                    id=assignedMarkers.Add(native)?native:--sceneryLimit;
                    Check(sceneryLimit>0,"Indexed tile graphics exceed the native metatile range.");
                    indexedIds.Add(key,id);
                    if(id!=native)aliases.Add(id,native);
                }
                cells.Add(cell,id);
            }
        }

        foreach(var scene in scenes)
        {
            var words=sceneWords[scene];
            var markers=indexedCells[scene];
            scene.IndexedTileAliases=aliases;
            ReduceDecorativeTiles(original,scene,words,sceneryLimit,firstIndexedTile);
            scene.Definitions=new byte[1536];
            scene.Collisions=new byte[768];
            scene.Ids=new byte[128*Height];
            var tiles=new Dictionary<string,int>();
            var usedIndexedIds=new HashSet<int>();
            int at=VanillaMapUtil.getObjectOffset(original,Map);
            int selector=original[at+2], tileset=(selector&63)*384;
            int firstBg=tileset+((Map==434||NativeAdditionalBg2Placements.IsScene(Map))&&(selector&64)!=0?192:0);
            bool compareCollisionBytes=paletteLimitOverride>0||Map==325||Map==408||Map==143||Map==430;
            for(int y=0;y<Height;y++)for(int x=0;x<Width;x++)
            {
                int cell=y*Width+x, native=scene.Bg[cell];
                int collision=original[0xB0400+firstBg+native];
                var w=TileWords(words,x,y);
                int id;
                bool newDefinition;
                if(markers.TryGetValue(cell,out id))
                {
                    newDefinition=usedIndexedIds.Add(id);
                }
                else
                {
                    string collisionKey=compareCollisionBytes
                        ?String.Join(",",Enumerable.Range(0,4).Select(n=>original[0xB0000+collision*4+n]))
                        :collision.ToString();
                    string key=collisionKey+":"+String.Join(",",w);
                    newDefinition=!tiles.TryGetValue(key,out id);
                    if(newDefinition)
                    {
                        id=tiles.Count;
                        Check(id<sceneryLimit,"Composition exceeds available non-event BG tile IDs on map "+Map+".");
                        tiles.Add(key,id);
                    }
                }
                if(newDefinition)
                {
                    for(int n=0;n<4;n++)Put(scene.Definitions,id*8+n*2,w[n]);
                    Array.Copy(original,0xB0000+collision*4,scene.Collisions,id*4,4);
                }
                scene.Ids[y*128+x]=(byte)id;
            }
            scene.TileCount=tiles.Count+usedIndexedIds.Count;
            scene.ForegroundCollisions=new byte[768];
            int firstFg=tileset+((selector&128)!=0?192:0);
            for(int id=0;id<192;id++)
                Array.Copy(original,0xB0000+original[0xB0400+firstFg+id]*4,scene.ForegroundCollisions,id*4,4);
        }
        foreach(var scene in scenes){scene.Graphics=glyphs.ToArray();scene.GlyphCount=glyphs.Count/32;scene.Palettes=(byte[])Palettes.Clone();scene.PaletteCount=banks.Count;Check(scene.GlyphCount<0x300,"Composition overlaps wall characters.");}
    }
    public void ValidatePixels(byte[] original)
    {
        if(Map==325||Map==408){original=(byte[])original.Clone();NativeAdditionalBg2Placements.PrepareLayers(original,Map,0x57);}
        if(Map==434){original=(byte[])original.Clone();VanillaBossMaps.HYDRA.process(original,0x57);}
        for(int y=0;y<Height*16;y++)for(int x=0;x<Width*16;x++){
            int id=Ids[y/16*128+x/16],part=y%16/8*2+x%16/8;ushort word=Word(Definitions,id*8+part*2);
            int color=Index(Graphics,word&1023,(word&0x4000)!=0?7-x%8:x%8,(word&0x8000)!=0?7-y%8:y%8);ushort actual=color==0?Backdrop:Word(Palettes,(((word>>10)&7)-PaletteBase)*32+color*2);
            Check(actual==Pixels[y*Width*16+x],"Static composition lost a native pixel/color.");
        }
        int firstIndexedTile=192-VanillaMapUtil.getHeader(original,Map).getIndexedTileEventCount();
        for(int y=0;y<Height;y++)for(int x=0;x<Width;x++){
            int id=Ids[y*128+x],old=original[0xB0400+(original[VanillaMapUtil.getObjectOffset(original,Map)+2]&63)*0x180+((Map==434||NativeAdditionalBg2Placements.IsScene(Map))&&(original[VanillaMapUtil.getObjectOffset(original,Map)+2]&0x40)!=0?192:0)+Bg[y*Width+x]];
            int native=Bg[y*Width+x];
            int eventId=IndexedTileAliases.TryGetValue(id,out int marker)?marker:id;
            Check(native>=firstIndexedTile ? eventId==native : eventId<firstIndexedTile,"Composition changed an indexed map event.");
            for(int n=0;n<4;n++)Check(Collisions[id*4+n]==original[0xB0000+old*4+n],"Remapped cell changed native collision semantics.");
        }
    }
}

}
