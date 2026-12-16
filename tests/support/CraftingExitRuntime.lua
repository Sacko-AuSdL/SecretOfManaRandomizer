local t=emu.memType.snesDebug;local f,age=0,0;local stage='boot';local pending;local presses={};local visited=false;local was=false;local calls={};local bg=0;local scenario=craftConfig.scenario or 'attribute-cancel';local initialPalette;local rankBefore;local payloadBefore;local completed=false;local activeSeen=false;local forgeSeen=false;local resetAt=0;local savedPayload;local visit=1
local function b(a)return emu.read(a,t)end;local function w(a)return emu.read16(a,t)end;local function l(a)return b(a)+256*b(a+1)+65536*b(a+2)end
local function phase(s)stage=s;age=0;print('PHASE '..s..' f='..f)end;local function pulse(k)presses[k]=f+5 end
local function bytes(at,n,k)local r={};for i=0,n-1 do r[#r+1]=string.char(emu.read(at+i,k or t))end;return table.concat(r)end
local function save(n,s)for i=1,#s,4096 do print('ARTIFACT '..n..' '..i..' '..s:sub(i,i+4095):gsub('.',function(c)return string.format('%02X',c:byte())end))end end
local function shot(n)n='visit'..visit..'-'..n;save(n..'.png',emu.takeScreenshot());save(n..'-vram.bin',bytes(0,65536,emu.memType.snesVideoRam));save(n..'-cgram.bin',bytes(0,512,emu.memType.snesCgRam));save(n..'-oam.bin',bytes(0x7e0800,544));save(n..'-palettes.bin',bytes(0x7e0700,256));save(n..'-craft.bin',bytes(0x306380,80));print('CAPTURE '..n..' EC='..b(0x7e00ec))end
for _,pc in ipairs({0x00b6a4,0xc0b6a4})do emu.addMemoryCallback(function()if pending and b(0x7e00d0)==0 then local e=pending;pending=nil;local ptr=0x7fce00;if type(e)=='number'then ptr=l(l(0xc1e7a3)+e*3)else for i,v in ipairs(e)do emu.write(ptr+i-1,v,t)end end;emu.write16(0x7e00d1,ptr&65535,t);emu.write(0x7e00d3,ptr>>16,t);emu.write16(0x7e00d4,0x200,t);emu.write(0x7e00d0,1,t);for _,a in ipairs({0x7e00cc,0x7e00cd,0x7e00ce})do emu.write(a,0,t)end;emu.write(0x7e00d9,b(0x7e00d9)|128,t)end end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
for _,pc in ipairs({0x006653,0xc06594,0xc06653,0xc06608,0xd0d5a0,0xd0cd6d,0xc1f3f3,0xc0e328,0xc2ab42})do emu.addMemoryCallback(function()local key=stage..':'..string.format('%06X',pc);calls[key]=(calls[key]or 0)+1;if calls[key]==1 then print('NATIVE '..key)end end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
for _,at in ipairs({0x002105,0x802105})do emu.addMemoryCallback(function(a,v)bg=v&7 end,emu.callbackType.write,at,at,emu.cpuType.snes)end
emu.addEventCallback(function()local p={a=false,b=false,x=false,y=false,start=false,select=false,up=false,down=false,left=false,right=false,l=false,r=false};if stage=='boot'or stage=='reload'then local n=stage=='reload'and f-resetAt or f;p.start=n>=120 and n%180<8;p.b=not p.start and n>260 and n%48<10 end;for k,e in pairs(presses)do if f<e then p[k]=true else presses[k]=nil end end;emu.setInput(p,0)end,emu.eventType.inputPolled)
emu.addEventCallback(function()
 if completed then return end;f=f+1;age=age+1;local map=w(0x7e00dc)
 if stage=='boot'and f>500 and map==128 and b(0x7e00d0)==0 then pending=0x103;phase('init')end
 if stage=='init'and bg==5 and age%100==0 then pulse('start')elseif stage=='init'and age%35==0 then pulse('b')end
 if stage=='init'and map==craftConfig.map and b(0x7e00d0)==0 and age>180 then initialPalette=bytes(0x7e0700,256);rankBefore=b(0x7ecc54);payloadBefore=bytes(0x306384,48);shot('field-before');phase('approach');if craftConfig.right then presses.right=f+craftConfig.right else presses.up=f+craftConfig.approach end end
 if stage=='approach'and craftConfig.right and age==20 then presses.up=f+craftConfig.approach end
 if craftConfig.trace and stage=='approach'and age%200==0 then for k=0,5 do print(string.format('ACTOR %d species=%02X xy=%d/%d layer=%d',k,b(0x7ee180+k*512),w(0x7ee002+k*512),w(0x7ee004+k*512),b(0x7ee00b+k*512)))end end
 if stage=='approach'and age>40 and age%40==0 then pulse('b')end
 if stage=='approach'and (b(0x7e00d0)&128)~=0 then phase('workshop')end

 if craftConfig.trace and stage=='workshop'and age%100==0 then print(string.format('MENU_DEBUG age=%d D0=%02X ptr=%06X EC=%02X mode=%d choice=%d active=%d',age,b(0x7e00d0),w(0x7e00d1)+b(0x7e00d3)*65536,b(0x7e00ec),b(0x7e1847),b(0x7ea200),b(0x3063cf)))end
 if craftConfig.trace and stage=='workshop'and(age==50 or age==150 or age==500)then shot('workshop'..age)end
 if stage=='workshop'and age%50==0 then
  local root=l(l(0xc1e7a3)+0x1b7*3);local evptr=w(0x7e00d1)+b(0x7e00d3)*65536;local rootChoice=evptr>=root and evptr<root+craftConfig.rootLength
  local active=b(0x3063cf)~=0;local mode=b(0x3063ce);local selected=b(0x3063c0);local strength=b(0x306384+selected*6);local infused=b(0x306389+selected*6)
  if active then activeSeen=true;
   if (b(0x7e1803)&64)~=0 then pulse('b')
   elseif visited then pulse('y')
   elseif mode==0 then
    if scenario=='weapon-cancel'then visited=true;pulse('y')
    elseif b(0x7e180a)~=5 then pulse('right')else pulse('b')end
   elseif mode==1 then
    if scenario=='attribute-purchase'and strength<(visit==1 and 2 or 4) then if b(0x7e180a)~=0 then pulse('right')else pulse('b')end
    elseif scenario=='infusion-purchase'or scenario=='element-cancel'then if b(0x7e180a)~=5 then pulse('right')else pulse('b')end
    else visited=true;pulse('y')end
   elseif mode==2 then
    if scenario=='element-cancel'or infused~=0 then visited=true;pulse('y')else pulse('b')end
   end
  elseif b(0x7e00d0)==0x81 and rootChoice then
   local choice=visited and 2 or (scenario:sub(1,5)=='forge'and 0 or scenario=='leave'and 2 or 1)
   if b(0x7ea200)==choice then pulse('b');if scenario=='leave'then visited=true end else pulse('right')end
  elseif scenario:sub(1,5)=='forge'and b(0x7e1847)==3 and b(0x7e00ec)>1 then forgeSeen=true;visited=true;
   if scenario=='forge-purchase'and b(0x7ecc54)==rankBefore then pulse('b')else pulse('y')end
  elseif visited and b(0x7e00d0)==0 then phase('exit')else pulse('b')end
 end
 if stage=='exit'and age==60 then
  if scenario~='leave'and not activeSeen and not forgeSeen then print('FAIL requested workshop menu not entered');emu.stop(2);return end;shot(scenario..'-exit');local high=0;for i=0x7e0900,0x7e09fc,4 do if b(i+1)<224 then high=high+1 end end
  print('EXIT_MEMORY paletteDiff='..tostring(bytes(0x7e0700,256)~=initialPalette)..' staleUpperSprites='..high..' strength='..b(0x3063a2)..' infusion='..b(0x3063a7)..' rank='..b(0x7ecc54))
  if high~=0 or bytes(0x7e0700,256)~=initialPalette then print('FAIL field graphics ownership');emu.stop(2);return end
  if scenario=='attribute-purchase'and b(0x3063a2)~=(visit==1 and 2 or 4) then print('FAIL attribute purchases');emu.stop(2);return end
  if scenario=='infusion-purchase'and b(0x3063a7)==0 then print('FAIL infusion purchase');emu.stop(2);return end
  if scenario=='forge-purchase'and b(0x7ecc54)<=rankBefore then print('FAIL native forge purchase');emu.stop(2);return end
  if scenario:find('cancel')and bytes(0x306384,48)~=payloadBefore then print('FAIL cancellation changes crafting');emu.stop(2);return end
  savedPayload=bytes(0x306384,48);presses.right=f+35
 end
 if stage=='exit'and age==120 then shot(scenario..'-moved');pending={0x19,0x94,0};phase('transition')end
 if stage=='transition'and age>220 and map==craftConfig.map and b(0x7e00d0)==0 then
  if bytes(0x306384,48)~=savedPayload then print('FAIL transition crafting state');emu.stop(2);return end
  shot(scenario..'-transition');if craftConfig.safeDoor then pending={0x19,craftConfig.safeDoor,0};phase('save-map')else if w(0x7ea25a)~=0x194 then print('FAIL native autosave fixture');emu.stop(2);return end;phase('reload');resetAt=f;emu.reset()end
 end
 if stage=='repeat-entry'and age>220 and map==craftConfig.map and b(0x7e00d0)==0 then initialPalette=bytes(0x7e0700,256);rankBefore=b(0x7ecc54);payloadBefore=bytes(0x306384,48);visited=false;activeSeen=false;forgeSeen=false;phase('approach');if craftConfig.right then presses.right=f+craftConfig.right else presses.up=f+craftConfig.approach end end
 if stage=='save-map'and age>220 and map==92 and b(0x7e00d0)==0 then if w(0x7ea25a)~=0x1ea then print('FAIL safe hub autosave');emu.stop(2);return end;phase('reload');resetAt=f;emu.reset()end
 if stage=='reload'and f-resetAt>500 and map==(craftConfig.safeDoor and 92 or craftConfig.map) and b(0x7e00d0)==0 then
  if bytes(0x306384,48)~=savedPayload then print('FAIL Continue crafting data');emu.stop(2);return end
  shot(scenario..'-continue');if craftConfig.repeatVisit and visit==1 then visit=2;pending={0x19,0x94,0};phase('repeat-entry');return end;print('RESULT '..scenario..' controller-driven exit, motion, transition and reset/Continue visits='..visit);completed=true;emu.stop(0)
 end
 if f%1000==0 then print('STATE '..stage..' D0='..b(0x7e00d0)..' EC='..b(0x7e00ec)..' choice='..b(0x7ea200)..' map='..map)end
 if age>4000 or f>22000 then print('FAIL timeout '..stage);emu.stop(2)end
end,emu.eventType.endFrame)
