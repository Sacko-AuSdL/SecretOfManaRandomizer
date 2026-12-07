-- Mesen --testRunner; fixture starts at the diagnostic hub, native event6AC
-- enters the configured encounter. Menu transitions use controller input only.
local cfg=fullscreenConfig or {map=79,composed=true,bootMap=92,bootFrame=400,entryEvent=0x6ac}
local t=emu.memType.snesDebug;local stage='boot';local frame,age,round=0,0,0;local pending=false;local presses={};local baseline;local locked;local sceneColors;local blankUploads=0;local naturalDamage=false;local bossHp
local function b(a)return emu.read(a,t)end;local function w(a)return emu.read16(a,t)end
local function phase(s)stage=s;age=0 end;local function pulse(k)presses[k]=frame+4 end
local function fail(s)print('FAIL '..s..' stage='..stage..' age='..age..' EC='..b(0x7e00ec));emu.stop(1)end
local function readspan(a,n,kind)local v={};for i=0,n-1 do v[#v+1]=string.char(emu.read(a+i,kind or t))end;return table.concat(v)end
for _,pc in ipairs({0x00b6a4,0xc0b6a4})do emu.addMemoryCallback(function()
 if pending and b(0x7e00d0)==0 then pending=false;local function l(a)return b(a)+256*b(a+1)+65536*b(a+2)end;local ptr=l(l(0xc1e7a3)+cfg.entryEvent*3);emu.write16(0x7e00d1,ptr&65535,t);emu.write(0x7e00d3,ptr>>16,t);emu.write16(0x7e00d4,0x200,t);emu.write(0x7e00d0,1,t);for _,a in ipairs({0x7e00cc,0x7e00cd,0x7e00ce})do emu.write(a,0,t)end;emu.write(0x7e00d9,b(0x7e00d9)|128,t)end
end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
-- Every return must use forced blank for this synchronous scene upload.
for _,pc in ipairs({0xc1ffe4,0x01ffe4})do emu.addMemoryCallback(function()
 local s=emu.getState();if not s['ppu.forcedBlank']then fail('Full-screen restore outside forced blank')end;blankUploads=blankUploads+1
end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
emu.addEventCallback(function()
 local p={b=false,a=false,x=false,y=false,start=false,select=false,left=false,right=false,up=false,down=false,l=false,r=false}
 if stage=='boot'then p.start=frame>=120 and frame%180<8;p.b=not p.start and frame>260 and frame%48<10 end
 for k,e in pairs(presses)do if frame<e then p[k]=true else presses[k]=nil end end;emu.setInput(p,0)
end,emu.eventType.inputPolled)
local function beginMenu()round=round+1;pulse('y');phase('owner')end
emu.addEventCallback(function()
 frame=frame+1;age=age+1;local map=w(0x7e00dc)
 if stage=='boot'and frame>cfg.bootFrame and map==cfg.bootMap and b(0x7e00d0)==0 then pending=true;phase('enter')end
 if stage=='enter'and map==cfg.map and b(0x7e00d0)==0 and w(0x7ee68e)~=0 and age>120 then
  for n=0,2 do emu.write16(0x7ee182+n*512,9999,t);emu.write16(0x7ee184+n*512,9999,t)end
  baseline=readspan(0,0x6000,emu.memType.snesVideoRam);locked=readspan(0x7fb800,0x300);sceneColors=readspan(64,64,emu.memType.snesCgRam);bossHp=w(0x7ee782);phase('wait')
 end
 if stage=='wait'and age==100 then beginMenu()end
 if stage=='owner'and age>=70 and age%70==0 then if b(0x7e1808)~=(round-1)%3 then pulse('y');phase('cycleOwner')else phase('system');pulse('up')end end
 -- Test survival only: native snowman/petrify/dead statuses prevent Select.
 -- Do not confuse an immobilized party with a graphics-restoration failure.
 if stage=='cycleOwner'and age==80 then for n=0,2 do emu.write(0x7ee190+n*512,b(0x7ee190+n*512)&0x9f,t);emu.write(0x7ee191+n*512,b(0x7ee191+n*512)&0x7f,t)end end
 if stage=='cycleOwner'then if age==100 then pulse('select')end;if age==180 then pulse('y');phase('owner')end end
 if stage=='system'and age>=70 and age%70==0 then
  local name=w(0x7e19d2);if b(0x7e19d2)==0x55 and b(0x7e19d3)>=0x94 and b(0x7e19d3)<=0x9a then phase('icon')else pulse('up')end
 end
 if stage=='icon'and age>=70 and age%70==0 then if w(0x7e19d2)==0x9755 then pulse('b');phase('details')else pulse('left')end end
 if stage=='details'then
  if age==100 then if b(0x7e00ec)~=4 then fail('Weapon-level screen did not open')end;pulse('b')end
  if age==160 then pulse(round%2==0 and 'right'or 'down')end
  if age==220 then pulse('b')end
  if age==320 then pulse('y');phase('return')end
 end
 if stage=='return'and age>150 and b(0x7e00ec)<=1 and b(0x7e00d0)==0 then
  if cfg.composed and readspan(0,0x6000,emu.memType.snesVideoRam)~=baseline then fail('Scene CHR differs after weapon-level return')end
  if readspan(0x7fb800,0x300)~=locked then fail('Background collision cache changed');return end
  if cfg.composed then local colors=readspan(64,64,emu.memType.snesCgRam);for n=1,64 do if (n-1)%32>=2 and colors:byte(n)~=sceneColors:byte(n)then fail('Scenery palette differs after weapon-level return');return end end end
  print('PASS_WEAPON_RETURN owner='..((round-1)%3)..' round='..round..' blankUploads='..blankUploads);phase('combat')
 end
 if stage=='combat'then
  local hp=w(0x7ee782);if hp>0 and hp<bossHp then naturalDamage=true end;bossHp=hp
  if age%30==5 then pulse('b')end
  if age==150 then if round<(cfg.rounds or 3)then beginMenu()else print('RESULT_JSON '..string.format('{"WeaponReturns":%d,"PartyMembers":3,"BlankUploads":%d,"NaturalDamage":%s,"MapStable":%s}',round,blankUploads,tostring(naturalDamage),tostring(map==cfg.map)));emu.stop(0)end end
 end
 if(stage~='boot'and age>1800)or frame>16000 then fail('Timeout')end
end,emu.eventType.endFrame)
