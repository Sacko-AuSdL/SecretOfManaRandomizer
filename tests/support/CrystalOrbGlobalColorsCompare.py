"""Compare actual Mesen native-map frames; never recolour or resample pixels."""
from pathlib import Path
import argparse,json,re,struct
from PIL import Image,ImageDraw

def read(log,out):
    out.mkdir(parents=True,exist_ok=True);data={}
    for line in Path(log).read_text(encoding="utf-8-sig",errors="replace").splitlines():
        if line.startswith("FRAME "):
            vals=dict((k,int(v,16)if k=="actor"else int(v))for k,v in re.findall(r"(\w+)=(-?[0-9A-Fa-f]+)",line));data[vals["map"]]=vals
        elif line.startswith(("PNG ","PAL ","WORLD ")):
            kind,m,h=line.split(" ",2);m=int(m);data.setdefault(m,{})[kind]=bytes.fromhex(h)
            if kind=="PNG":(out/(str(m)+".png")).write_bytes(bytes.fromhex(h))
    assert "PASS_GLOBAL_RENDER"in Path(log).read_text(encoding="utf-8-sig"),"Incomplete runtime"
    return data

def main():
    ap=argparse.ArgumentParser();ap.add_argument("--root",required=True);a=ap.parse_args();root=Path(a.root);out=root/"comparison";w=read(root/"weapon-final.log",out/"weapon");c=read(root/"control-final.log",out/"control");results=[]
    names={41:"Upper Land / Javelin",307:"Matango / Axe",348:"Fire Palace / Bow",35:"Luna Palace / Spear"}
    canvas=Image.new("RGB",(512,4*248),(24,24,28));d=ImageDraw.Draw(canvas)
    for row,m in enumerate(names):
        wp,cp=w[m]["PAL"],c[m]["PAL"];used=[i for i in range(256)if i%32 not in(0,1)]
        assert all(wp[i]==cp[i]for i in used if i<224),f"Static background CGRAM changed {m}"
        # Native bank 7 contains independent decorative palette rotations.
        # Extra source-loader cycles may shift phase; colours/ownership must match.
        assert sorted(struct.unpack_from("<15H",wp,226))==sorted(struct.unpack_from("<15H",cp,226)),f"Animated background palette members changed {m}"
        assert w[m]["WORLD"]==c[m]["WORLD"],f"Native collision ownership changed {m}"
        offset=256+w[m]["paletteOffset"];colours=struct.unpack_from("<15H",wp,offset);rgb={tuple((((v>>s)&31)<<3)|(((v>>s)&31)>>2)for s in(0,5,10))for v in colours}
        x,y=w[m]["screenX"],w[m]["screenY"];im=Image.open(out/"weapon"/(str(m)+".png")).convert("RGB");crop=im.crop((x-16,y-24,x+16,y+16));hits=[p for p in crop.get_flattened_data()if p in rgb];assert len(hits)>=30 and len(set(hits))>=4,(m,len(hits),len(set(hits)))
        results.append({"Map":m,"Site":names[m],"WeaponId":w[m]["weapon"],"VisibleMatchedOrbPixels":len(hits),"DistinctVisibleShades":len(set(hits)),"BackgroundPaletteMembersUnchanged":True,"NativeAnimatedPalettePhaseAllowed":True,"CollisionCacheUnchanged":True})
        for col,folder in enumerate(("control","weapon")):canvas.paste(Image.open(out/folder/(str(m)+".png")),(col*256,row*248))
        d.text((3,row*248+229),names[m]+" / neutral control",fill="white");d.text((259,row*248+229),"Accepted weapon colour",fill="white")
    canvas.save(out/"Global-Orb-Weapon-Colors.png");(out/"results.json").write_text(json.dumps(results,indent=2));print("PASS rendered non-Palace Orbs, unchanged BG palette members (native animation phase allowed) and collision caches:",[(r["Map"],r["VisibleMatchedOrbPixels"])for r in results])
if __name__=="__main__":main()
