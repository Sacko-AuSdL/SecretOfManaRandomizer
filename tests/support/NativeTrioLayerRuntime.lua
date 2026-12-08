-- cfg={kind='triple'|'shadows',map,flag,clear,returnMap}. Native event entry and
-- survival/final HP assistance only; no collision, coordinates, AI or layers written.
local t=emu.memType.snesDebug;local frame,age=0,0;local stage='boot';local pending=nil;local resetAt=0
local peak,forms,deaths,moved,orig,deathSpecies={},{},{},{},{},{};local natural,incoming=false,false;local ai=0;local partial={};local mismatch=0
local function b(a)return emu.read(a,t)end;local function w(a)return emu.read16(a,t)end
local function phase(s)stage=s;age=0;print('PHASE '..s..' frame='..frame)end
local function deadCount()local n=0;for i=0,2 do if deaths[i]then n=n+1 end end;return n end
local function finish(ok,why)
 print('RESULT_JSON '..string.format('{"Passed":%s,"NaturalDamage":%s,"IncomingDamage":%s,"NativeDeaths":%d,"RawActor0BDifferences":%d,"Map":%d,"Clear":%d,"DebugAssistedCompletion":true}',tostring(ok),tostring(natural),tostring(incoming),deadCount(),mismatch,w(0x7e00dc),b(0x7ecf00+cfg.flag)))
 print((ok and 'PASS 'or'FAIL ')..why);emu.stop(ok and 0 or 1)
end
for i=0,2 do local n=i;emu.addMemoryCallback(function(a,v)
 if stage=='battle'and(v&128)~=0 and not deaths[n]then local species=b(0x7ee7e7+n*512);if cfg.kind~='triple'or species==0x71 or species==0x7a then deaths[n]=true;deathSpecies[n]=species;print('NATIVE_FINAL_DEATH '..n..' type='..species..' count='..deadCount())end end
end,emu.callbackType.write,0x7ee791+n*512,0x7ee791+n*512,emu.cpuType.snes)end
for _,pc in ipairs({0x020003,0xc20003,0x00f4cb,0xc0f4cb})do emu.addMemoryCallback(function()if stage=='battle'then ai=ai+1 end end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
for _,pc in ipairs({0x00b6a4,0xc0b6a4})do emu.addMemoryCallback(function()
 if pending and b(0x7e00d0)==0 then local function l(a)return b(a)+256*b(a+1)+65536*b(a+2)end;local e=pending;pending=nil;local ptr=l(l(0xc1e7a3)+e*3)
 emu.write16(0x7e00d1,ptr&65535,t);emu.write(0x7e00d3,ptr>>16,t);emu.write16(0x7e00d4,0x200,t);emu.write(0x7e00d0,1,t)
 for _,a in ipairs({0x7e00cc,0x7e00cd,0x7e00ce})do emu.write(a,0,t)end;emu.write(0x7e00d9,b(0x7e00d9)|128,t);print('DEBUG native event '..e)
 end
end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
emu.addEventCallback(function()
 local p={b=false,start=false,up=false,down=false,left=false,right=false}
 if stage=='boot'or stage=='reload'then local n=stage=='reload'and frame-resetAt or frame;p.start=n>=120 and n%180<8;p.b=not p.start and n>260 and n%48<10
 elseif stage=='battle'then p.b=age>80 and frame%28<5;local target=nil
 for n=0,2 do local a=0x7ee600+n*512;if w(a+0x182)>0 and not deaths[n]then target=a;break end end
 if target and b(0x7e00d0)==0 then local x,y=w(target+2),w(target+4);p.left=w(0x7ee202)>x+8;p.right=w(0x7ee202)<x-8;p.up=w(0x7ee204)>y+20;p.down=w(0x7ee204)<y+12 end
 else p.b=frame%24<5 end
 if b(0x7e00d0)~=0 then p.up=false;p.down=false;p.left=false;p.right=false;p.b=frame%24<5 end;emu.setInput(p,0)
end,emu.eventType.inputPolled)
emu.addEventCallback(function()
 frame=frame+1;age=age+1;local map=w(0x7e00dc)
 if stage=='boot'and frame>400 and map==92 and b(0x7e00d0)==0 then
  for n=0,2 do if b(0x7ee181+n*512)~=19 or b(0x7ee186+n*512)<90 then finish(false,'Level20/all-party/MP profile');return end end
  pending=0x6ac;phase('enter')
 end
 if stage=='enter'and map==cfg.map and b(0x7e00d0)==0 and w(0x7ee782)>0 then
  phase('battle');for n=0,2 do local a=0x7ee000+n*512;emu.write16(a+0x182,9999,t);emu.write16(a+0x184,9999,t);orig[n]=w(0x7ee602+n*512)+65536*w(0x7ee604+n*512)end
  print('ENTRY playerPlane='..b(0x7ee20b)..' enemyPlanes='..b(0x7ee60b)..','..b(0x7ee80b)..','..b(0x7eea0b))
 end
 if stage=='battle'then
  local count=deadCount();partial[count]=true
  if b(0x7ecf00+cfg.flag)>=cfg.clear and count<3 then finish(false,'Premature completion');return end
  for n=0,2 do local a=0x7ee600+n*512;local hp=w(a+0x182);peak[n]=math.max(peak[n]or 0,hp)
   if age>200 and age<1400 and hp>0 and hp<peak[n]then natural=true end
   if b(a+0x1e7)==0x7a then forms[n]=true;if deathSpecies[n]==0x71 and hp>0 and(b(a+0x191)&128)==0 then deaths[n]=nil;deathSpecies[n]=nil;print('NATIVE_TRANSFORMATION_CONTINUES slot='..n)end end
   if orig[n]~=w(a+2)+65536*w(a+4)then moved[n]=true end
   if age<1400 and hp>0 and w(a+0x8e)~=0 and(b(a+0xb)&3)~=(b(0x7ee20b)&3)then mismatch=mismatch+1 end
   if cfg.kind=='triple'and age>=1500 and age<1800 and hp>0 and b(a+0x1e7)==0x71 and w(a+0x8e)~=0 then emu.write16(a+0x182,1,t)end
   if age>=2200+n*350 and age%60==0 and hp>0 and(cfg.kind~='triple'or forms[n])then emu.write16(a+0x182,0,t);print('DEBUG final HP0 slot='..n)end
   if age<1400 and w(0x7ee182+n*512)<9999 then incoming=true end
  end
  if age==200 or age==1400 then for k=0,2 do local a=0x7ee000+k*512;print('PARTY slot='..k..' pos='..w(a+2)..'/'..w(a+4)..' byte0B='..b(a+11)..' action='..b(a+0x2c))end;local rows={};for n=0,2 do local a=0x7ee600+n*512;rows[#rows+1]=string.format('slot%d type%X hp%d pos%d/%d b%X status%X',n,b(a+0x1e7),w(a+0x182),w(a+2),w(a+4),b(a+0xb),b(a+0x191))end;print('LIVE age='..age..' actors='..table.concat(rows,';')..' player='..w(0x7ee202)..'/'..w(0x7ee204)..' action='..b(0x7ee22c)..' lock='..b(0x7ee242)..' D9='..b(0x7e00d9))end
  if age==1400 then
   print('COMBAT natural='..tostring(natural)..' incoming='..tostring(incoming)..' AI='..ai..' mismatch='..mismatch)
   if not natural or ai==0 then finish(false,'Natural combat/layer equivalence not established');return end
  end
  if b(0x7ecf00+cfg.flag)>=cfg.clear and map==cfg.returnMap and b(0x7e00d0)==0 then
   if count~=3 or not partial[1]or not partial[2]then finish(false,'Three independent terminal deaths not observed');return end
   if cfg.kind=='triple'and not(forms[0]or forms[1]or forms[2])then finish(false,'Native transformation not observed');return end
   print('NATIVE_RETURN '..map..' savedDoor='..w(0x7ea25a));pending=0x6ae;phase('hub')
  end
 end
 if stage=='hub'and map==92 and b(0x7e00d0)==0 and age>120 then
  if w(0x7ea25a)~=0x194 then finish(false,'Safe hub continuation missing');return end;resetAt=frame;phase('reload');emu.reset()
 end
 if stage=='reload'and frame-resetAt>400 and map==92 and b(0x7e00d0)==0 then finish(b(0x7ecf00+cfg.flag)>=cfg.clear,'Native combat, layers, terminal deaths, return and actual reset/Continue');return end
 if frame%600==0 then print('STATE '..stage..' map='..map..' age='..age..' deaths='..deadCount()..' clear='..b(0x7ecf00+cfg.flag)..' player='..w(0x7ee202)..','..w(0x7ee204))end
 if age>6500 or frame>14000 then finish(false,'Runtime timeout '..stage)end
end,emu.eventType.endFrame)
