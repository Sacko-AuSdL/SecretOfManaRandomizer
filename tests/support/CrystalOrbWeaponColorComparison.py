"""Unscaled crops of actual Mesen PNG framebuffers; no recolouring or redrawing."""
from pathlib import Path
import argparse,json,struct
from PIL import Image,ImageDraw

def frames(log,out):
    out.mkdir(parents=True,exist_ok=True)
    found={};pal={}
    for line in Path(log).read_text(encoding="utf-8-sig",errors="replace").splitlines():
        if line.startswith("PNG "):
            _,name,data=line.split(" ",2);f=out/(name+".png");f.write_bytes(bytes.fromhex(data));found[name]=f
        if line.startswith("PAL "):
            _,name,data=line.split(" ",2);pal[name]=bytes.fromhex(data)
    return found,pal

def main():
    a=argparse.ArgumentParser();a.add_argument("--weapons",required=True);a.add_argument("--elements",required=True);a.add_argument("--output",required=True);args=a.parse_args()
    root=Path(args.output);root.mkdir(parents=True,exist_ok=True)
    weapons,wp=frames(args.weapons,root/"weapons");elements,ep=frames(args.elements,root/"native")
    wn=["Glove / rose quartz","Sword / steel","Axe / copper","Spear / crimson","Whip / indigo","Bow / turquoise","Boomerang / cobalt","Javelin / orchid"]
    en=["Gnome","Undine","Salamando","Lumina","Sylphid","Shade","Luna","Dryad"]
    image=Image.new("RGB",(8*132,210),(24,24,28));d=ImageDraw.Draw(image)
    d.text((4,4),"Existing elemental Orbs - native renderer, unchanged",fill="white")
    d.text((4,108),"Proposed weapon Orbs - native renderer, prototype",fill="white")
    for i in range(8):
        for row,(data,key,label) in enumerate([(elements,"element-"+str(i+1),en[i]),(weapons,"weapon-"+str(i),wn[i])]):
            im=Image.open(data[key]).convert("RGB");assert im.size==(256,224),im.size
            # Exact native pixels, including native shading and glint. No scaling.
            image.paste(im.crop((108,0,156,48)),(i*132+42,24+row*104));d.text((i*132+4,78+row*104),label,fill="white")
    image.save(root/"Orb-Element-and-Weapon-Comparison.png")
    rooms=Image.new("RGB",(256*4,248*2),(24,24,28));rd=ImageDraw.Draw(rooms)
    for i in range(8):
        rooms.paste(Image.open(weapons["weapon-"+str(i)]).convert("RGB"),(i%4*256,i//4*248));rd.text((i%4*256+3,i//4*248+229),wn[i],fill="white")
    rooms.save(root/"Grand-Palace-Weapon-Rooms.png")
    result=[]
    for i in range(8):
        # Actor E0F8=A2: fifteen real visible OBJ entries 209..223. The
        # five-colour effect bank at E0FA=82 is intentionally not measured.
        values=struct.unpack_from("<15H",wp["weapon-"+str(i)],418)
        result.append({"Weapon":wn[i],"VisibleOrbBGR555":[f"{v:04X}" for v in values]})
    (root/"rendered-palettes.json").write_text(json.dumps(result,indent=2))
    print("PASS actual rendered comparison: eight native elements, eight weapon Orbs and eight 256x224 room frames; no resampling")
if __name__=="__main__":main()
