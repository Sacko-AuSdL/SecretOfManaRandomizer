-- cfg: root, label, encounters={map,species,entry,flag,clear,returnMap,exit?}.
-- Native events/AI run in Mesen. Entry dispatch and enemy HP are debug-assisted;
-- this does not establish manual visual/combat acceptance.
local t=emu.memType.snesDebug;local frame=0;local age=0;local stage='boot';local index=1;local pending=nil
local fadeActive=false;local fades=0;local colors6={};local colors7={};local spellStores=0;local peak=0;local outgoing=false;local incoming=false;local ai=0;local firstAI=0;local lastMap=-1;local results={};local finished=false;local resetAt=0
local function b(a)return emu.read(a,t)end
local function w(a)return emu.read16(a,t)end
local function phase(p)stage=p;age=0;print('PHASE '..p..' frame='..frame)end
local function done(ok,why)
 if ok and cfg.otherFlags then for flag,value in pairs(cfg.otherFlags) do if b(0x7ecf00+flag)~=value then ok=false;why='Other encounter completion flag changed' end end end
 if finished then return end;finished=true;print((ok and 'PASS ' or 'FAIL ')..why)
 local h=assert(io.open(cfg.root..cfg.label..'.json','w'));h:write(string.format('{"Passed":%s,"Phase":"%s","Map":%d,"Completed":%d,"SavedDoor":%d,"DebugAssisted":true}',ok and 'true' or 'false',stage,w(0x7e00dc),#results,w(0x7ea25a)));h:close();emu.stop(ok and 0 or 1)
end
emu.addEventCallback(function()
 local p={start=false,b=false,up=false,down=false,left=false,right=false}
 if stage=='boot' or stage=='reload' then local n=stage=='reload' and frame-resetAt or frame;p.start=n>=120 and n%180<8;p.b=not p.start and n>260 and n%48<10
 elseif stage=='enter' and w(0x7e00dc)==360 and b(0x7e00d0)==0 then p.up=true
 elseif stage=='guide' then local map=w(0x7e00dc);local point=map==287 and {28,34}or map==195 and {57,89}or nil;if map==287 and w(0x7ee204)<540 then p.down=true elseif point then local dx=point[1]*16+8-w(0x7ee202);local dy=point[2]*16+8-w(0x7ee204);p.left=dx< -4;p.right=dx>4;p.up=math.abs(dx)<=12 and dy< -4;p.down=math.abs(dx)<=12 and dy>4 else p.down=map==418;p.up=map==248 end;p.b=frame%24<5
 elseif stage=='battle' then
  if age==1 then print(string.format('ROOF_ENTRY layer=%d hp=%d/%d body=%d/%d camera=%d/%d',b(0x7ee20b),w(0x7ee382),w(0x7ee384),w(0x7ee602),w(0x7ee604),w(0x7e00a8),w(0x7e00aa)))end
  if fadeActive then colors6[w(0x7e06de)]=true;colors7[w(0x7e06fe)]=true end
  p.b=age>100 and frame%28<5
  if age>80 and age<2100 and b(0x7e00d0)==0 then local bx=w(0x7ee602);local by=w(0x7ee604);local px=w(0x7ee202);local py=w(0x7ee204);if bx>64 and bx<w(0x7e00c0)-16 and by>64 and by<w(0x7e00c2)-16 then p.left=px>bx+10;p.right=px<bx-10;p.up=py>by+32;p.down=py<by+20 end end
 else p.b=frame%24<5 end
 if stage=='battle' and w(0x7e00dc)==100 and w(0x7ee202)>w(0x7ee602)+48 then p.down=false end
 if b(0x7e00d0)~=0 then p.up=false;p.down=false;p.left=false;p.right=false;p.b=frame%24<5 end
 emu.setInput(p,0)
end,emu.eventType.inputPolled)
for _,pc in ipairs({0xc88eb90,0xc88e9f6})do emu.addMemoryCallback(function()if stage=='battle' then spellStores=spellStores+1 end end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
for _,pc in ipairs({0xc26ecb,0x026ecb})do emu.addMemoryCallback(function()if stage=='battle' then fadeActive=true;fades=fades+1 end end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
for _,pc in ipairs({0xc26eeb,0x026eeb})do emu.addMemoryCallback(function()fadeActive=false end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
for _,pc in ipairs({0xc20003,0x020003})do emu.addMemoryCallback(function()ai=ai+1 end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
for _,pc in ipairs({0xc0b6a4,0x00b6a4})do emu.addMemoryCallback(function()
 if pending==nil or b(0x7e00d0)~=0 then return end
 local function l(a)return b(a)+256*b(a+1)+65536*b(a+2)end
 local e=pending;pending=nil;local ptr=l(l(0xc1e7a3)+e*3)
 emu.write16(0x7e00d1,ptr&65535,t);emu.write(0x7e00d3,ptr>>16,t);emu.write16(0x7e00d4,0x200,t);emu.write(0x7e00d0,1,t)
 for _,a in ipairs({0x7e00cc,0x7e00cd,0x7e00ce})do emu.write(a,0,t)end
 emu.write(0x7e00d9,b(0x7e00d9)|0x80,t);print(string.format('DEBUG native event %03X',e))
end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
local function allClear()
 for _,e in ipairs(cfg.encounters)do if (e.flag==0x26 and b(0x7ecf00+e.flag)<e.clear or e.flag~=0x26 and b(0x7ecf00+e.flag)~=e.clear) then return false end end;return true
end
emu.addEventCallback(function()
 frame=frame+1;age=age+1;local map=w(0x7e00dc);local e=cfg.encounters[index]
 if map~=lastMap then print(string.format('MAP %d frame=%d phase=%s D0=%02X',map,frame,stage,b(0x7e00d0)));lastMap=map end
 if stage=='boot' and frame>400 and map==92 and b(0x7e00d0)==0 then
  if cfg.requireProfile20 then
   for slot=0,2 do
    local p=0x7ee000+slot*512
    print(string.format('PROFILE slot=%d level=%d HP=%d MP=%d/%d magic=%02X',slot,b(p+0x181)+1,w(p+0x182),b(p+0x186),b(p+0x187),b(p+0x1c0)))
    if b(p+0x181)~=19 or w(p+0x182)==0 or b(p+0x186)<90 then done(false,'Level20/all-party/MP diagnostic profile');return end
    for n=0,7 do if b(p+0x1c0+n)~=0x88 then done(false,'Magic8 diagnostic profile');return end end
   end
  end
  if cfg.profileOnly then done(true,'Final ROM native startup: Girl/level20/all-party/magic8/99 starting MP; no combat repeated');return end
  if cfg.resumeOnly then
   print(string.format('RELOADED_REWARDS GoldKey=%d MidgeMallet=%d',b(0x7ecf37),b(0x7ecf5c)))
   done(allClear() and b(0x7ecf37)==1 and b(0x7ecf5c)==1,'Actual completed SRAM reload: independent flags and pinned destination rewards; no combats repeated');return
  end
  pending=e.entry;phase('enter')
 end
 if stage=='enter' and map==e.map and b(0x7e00d0)==0 and b(0x7ee7e7)==e.species then firstAI=ai;peak=0;outgoing=false;incoming=false;fadeActive=false;fades=0;colors6={};colors7={};phase('battle')end
 if stage=='battle' then
  if age==1 then print(string.format('ROOF_ENTRY layer=%d hp=%d/%d body=%d/%d camera=%d/%d',b(0x7ee20b),w(0x7ee382),w(0x7ee384),w(0x7ee602),w(0x7ee604),w(0x7e00a8),w(0x7e00aa)))end
  if fadeActive then colors6[w(0x7e06de)]=true;colors7[w(0x7e06fe)]=true end
  if age==(cfg.requireProfile20 and 1 or 180) then for n=0,2 do emu.write16(0x7ee182+n*512,9999,t);emu.write16(0x7ee184+n*512,9999,t)end end
  if age>60 and age<2100 then
   local hp=w(0x7ee782);if hp>peak then peak=hp end;if hp>0 and hp<peak then if not outgoing then print('FIRST_WEAPON_HIT map='..map..' age='..age)end;outgoing=true end
   for n=0,2 do if w(0x7ee182+n*512)<9999 then incoming=true end end
  end
  if age==2000 then
   local n6=0;local n7=0;for _ in pairs(colors6)do n6=n6+1 end;for _ in pairs(colors7)do n7=n7+1 end;print(string.format('FADE_NATIVE map=%d entries=%d colors6=%d colors7=%d',map,fades,n6,n7))
   print(string.format('NATURAL_COMBAT map=%d outgoing=%s incoming=%s bossHP=%d/%d nativeSpellStores=%d',map,tostring(outgoing),tostring(incoming),w(0x7ee782),peak,spellStores))
   if not outgoing then done(false,'Natural player damage not established before debug completion');return end
  end

  if age==1 then cfg.bounds=cfg.bounds or {};cfg.rows={} end
  if age>30 and age<3300 and age%30==1 then
   cfg.colours=cfg.colours or {};cfg.colours[map]=cfg.colours[map] or {};cfg.colours[map][emu.read16(map==46 and 60 or 88,emu.memType.snesCgRam)]=true
   cfg.rows[#cfg.rows+1]=string.format('%d,%d,%d,%d,%d,%d,%d,%d',map,age,w(0x7ee602),w(0x7ee604),b(0x7ee6c8),b(0x7ee6c9),b(0x7ee6ca),b(0x7ee6cb))
   if cfg.validateScene and w(0x7ee782)>0 and b(0x7e00d0)==0 and b(0x7e00ec)==1 and (emu.getState()['ppu.screenBrightness'] or 15)==15 then
    if not cfg.assets then cfg.assets={} end
    if not cfg.assets[map] then local function read(name)local h=assert(io.open(cfg.root..'native'..map..'-'..name..'.bin','rb'));local a=h:read('*a');h:close();return a end;cfg.assets[map]={g=read('graphics'),p=read('palettes')}end
    local a=cfg.assets[map]
    for n=0,#a.g-1 do if emu.read(n,emu.memType.snesVideoRam)~=a.g:byte(n+1)then done(false,'Scenery CHR changed during battle');return end end
    for n=0,#a.p/2-1 do if n%16~=0 and not(map==46 and (n==6 or n==14)) and not((map==237 or map==244)and n%16>=12) and emu.read16((map==46 and 32 or 64)+n*2,emu.memType.snesCgRam)~=string.unpack('<I2',a.p,n*2+1)then print('PALETTE_CONFLICT map='..map..' age='..age..' index='..((map==46 and 16 or 32)+n));done(false,'Scene palette overwritten');return end end
    for n=0x7000,0x7ffe,2 do local a=emu.read16(n,emu.memType.snesVideoRam);if (a&1023)~=768 and ((a>>10)&7)~=7 and not(e.species==0x79 and ((a>>10)&7)==6) then print('BODY_PALETTE '..((a>>10)&7));done(false,'Body uses scene-owned palette');return end end
   end
  end
  if age==2000 and (map==46 or map==237 or map==244)then local count=0;for _ in pairs(cfg.colours[map])do count=count+1 end;print('NATIVE_PALETTE_CYCLE map='..map..' colours='..count);if count<2 then done(false,'Native palette cycling not observed');return end;local h=assert(io.open(cfg.root..cfg.label..'-'..map..'-targets.csv','w'));h:write('map,frame,x,y,dx,dy,w,h\n'..table.concat(cfg.rows,'\n'));h:close()end

  if cfg.capture and age==250 then local h=assert(io.open(cfg.root..cfg.label..'-'..map..'.png','wb'));h:write(emu.takeScreenshot());h:close()end
  if age==650 then
   if ai<=firstAI or b(0x7ee7e7)~=e.species then done(false,'Boss species/AI inactive');return end
   local slots={};for a=0x7ee600,0x7ef600,512 do if w(a+0x8e)~=0 then slots[#slots+1]=string.format('%X:%02X@%d/%d',a,b(a+0x1e7),w(a+2),w(a+4))end end
   print(string.format('COMBAT map=%d species=%02X AI=%d player=%d/%d actors=%s',map,e.species,ai-firstAI,w(0x7ee202),w(0x7ee204),table.concat(slots,',')))
  end
  if age==2200 then emu.write16(0x7ee782,1,t);print('DEBUG native enemy HP1')end
  if age==2650 then emu.write16(0x7ee782,0,t);print('DEBUG native enemy HP0 fallback')end
  if b(0x7ecf00+e.flag)==e.clear and b(0x7e00d0)==0 then
   if e.exit and map==e.map then pending=e.exit;phase('exit')elseif map==e.returnMap then phase('returned')end
  end
 end
 if stage=='exit' and map==e.returnMap and b(0x7e00d0)==0 then phase('returned')end
 if stage=='returned' and age>60 then
  print(string.format('COMPLETE owner=%d clear=%d return=%d',index,b(0x7ecf00+e.flag),map));results[#results+1]=true
  if cfg.nativeGuides then phase('guide')else pending=0x6ae;phase('hub')end
 end
 if stage=='guide' and map==92 and b(0x7e00d0)==0 then print('PASS native return NPC interaction');phase('hub')end
 if stage=='guide' and age>500 then done(false,'Diagnostic return NPC not interactable');return end
 if stage=='hub' and map==92 and b(0x7e00d0)==0 and age>80 then
  if index<#cfg.encounters then index=index+1;pending=cfg.encounters[index].entry;phase('enter')
  else
   if not allClear() or w(0x7ea25a)~=0x194 then done(false,'Independent progression/autosave failed');return end
   phase('reload');resetAt=frame;print('RESET actual native autosave194');emu.reset()
  end
 end
 if stage=='reload' and frame-resetAt>400 and map==92 and b(0x7e00d0)==0 then
  if not allClear() then done(false,'Reload lost completion flags');return end
  done(true,'Native entries, AI/actor helpers, debug-assisted native deaths/rewards/returns, independent flags and actual reset/Continue; manual acceptance pending');return
 end
 if frame%1200==0 then print(string.format('STATE frame=%d phase=%s index=%d map=%d flag=%d D0=%02X xy=%d/%d',frame,stage,index,map,b(0x7ecf00+e.flag),b(0x7e00d0),w(0x7ee202),w(0x7ee204)))end
 if age>4500 or frame>20000 then done(false,'Runtime phase timeout')end
end,emu.eventType.endFrame)
