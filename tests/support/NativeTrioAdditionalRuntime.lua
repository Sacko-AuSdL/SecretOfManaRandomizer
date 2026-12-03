local t=emu.memType.snesDebug;local frame=0;local age=0;local stage='boot';local pending=nil;local seen={};local peak={};local natural=false;local ai=0;local counters={};local reset=0
local function b(a)return emu.read(a,t)end
local function w(a)return emu.read16(a,t)end
local function phase(x)stage=x;age=0;print('PHASE '..x..' frame='..frame)end
local function done(ok,why)local h=assert(io.open(cfg.root..cfg.label..'.json','w'));h:write(string.format('{"Passed":%s,"Map":%d,"NaturalDamage":%s,"Transforms":%d,"DebugAssistedFinalDeaths":true}',tostring(ok),w(0x7e00dc),tostring(natural),(seen[0]and 1 or 0)+(seen[1]and 1 or 0)+(seen[2]and 1 or 0)));h:close();print((ok and 'PASS 'or'FAIL ')..why);emu.stop(ok and 0 or 1)end
emu.addEventCallback(function()
 local p={b=false,start=false,up=false,down=false,left=false,right=false}
 if stage=='boot'or stage=='reload'then local n=stage=='reload'and frame-reset or frame;p.start=n>=120 and n%180<8;p.b=not p.start and n>260 and n%48<10
 elseif stage=='battle'then p.b=age>80 and frame%28<5;local target=nil;for n=0,2 do local a=0x7ee600+n*512;if w(a+0x182)>0 and (b(a+0x1e7)==0x71 or b(a+0x1e7)==0x7a)then target=a;break end end;if target and age<1500 and b(0x7e00d0)==0 then local x=w(target+2);local y=w(target+4);p.left=w(0x7ee202)>x+8;p.right=w(0x7ee202)<x-8;p.up=w(0x7ee204)>y+16;p.down=w(0x7ee204)<y+10 end
 else p.b=frame%24<5 end
 if b(0x7e00d0)~=0 then p.up=false;p.down=false;p.left=false;p.right=false;p.b=frame%24<5 end;emu.setInput(p,0)
end,emu.eventType.inputPolled)
for _,pc in ipairs({0x020003,0xc20003})do emu.addMemoryCallback(function()if stage=='battle'then ai=ai+1 end end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
for _,pc in ipairs({0x00b6a4,0xc0b6a4})do emu.addMemoryCallback(function()if pending and b(0x7e00d0)==0 then local function l(a)return b(a)+256*b(a+1)+65536*b(a+2)end;local e=pending;pending=nil;local ptr=l(l(0xc1e7a3)+e*3);emu.write16(0x7e00d1,ptr&65535,t);emu.write(0x7e00d3,ptr>>16,t);emu.write16(0x7e00d4,0x200,t);emu.write(0x7e00d0,1,t);for _,a in ipairs({0x7e00cc,0x7e00cd,0x7e00ce})do emu.write(a,0,t)end;emu.write(0x7e00d9,b(0x7e00d9)|128,t);print('DEBUG native entry '..e)end end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
emu.addEventCallback(function()
 frame=frame+1;age=age+1;local map=w(0x7e00dc)
 if stage=='boot'and frame>400 and map==92 and b(0x7e00d0)==0 then for n=0,2 do local a=0x7ee000+n*512;if b(a+0x181)~=19 or b(a+0x186)<90 then done(false,'Diagnostic profile');return end end;pending=0x6ac;phase('enter')end
 if stage=='enter'and map==cfg.map and b(0x7e00d0)==0 and b(0x7ee7e7)==0x71 then if b(0x7ecfe3)~=0 then done(false,'Entry counter not reset');return end;phase('battle');for n=0,2 do local a=0x7ee000+n*512;emu.write16(a+0x182,9999,t);emu.write16(a+0x184,9999,t)end end
 if stage=='battle'then
  local count=b(0x7ecfe3);counters[count]=true;if count<3 and b(0x7ecf00+cfg.flag)>=cfg.clear then done(false,'Premature completion');return end
  for n=0,2 do local a=0x7ee600+n*512;local species=b(a+0x1e7);local hp=w(a+0x182);peak[n]=math.max(peak[n]or 0,hp);if age<1400 and hp>0 and hp<peak[n]then natural=true end;if species==0x7a then seen[n]=true end
   if age>=1500 and age<1800 and species==0x71 and w(a+0x8e)~=0 then emu.write16(a+0x182,1,t)end
   if age>=2200+n*350 and age%60==0 and species==0x7a and hp>0 then emu.write16(a+0x182,0,t);print('DEBUG final-form HP0 slot='..n)end
  end
  if age==1400 then print('NATURAL damage='..tostring(natural)..' AI='..ai);if not natural or ai==0 then done(false,'Natural combat not established');return end end
  if b(0x7ecf00+cfg.flag)>=cfg.clear and b(0x7e00d0)==0 then if not(seen[0]and seen[1]and seen[2])then done(false,'Missing native transformation');return end;if not(counters[1]and counters[2])then done(false,'Missing independent partial deaths');return end;print('NATIVE COMPLETE map='..map..' counter='..count);pending=0x6ae;phase('return')end
 end
 if stage=='return'and map==92 and b(0x7e00d0)==0 and age>120 then if w(0x7ea25a)~=0x194 then done(false,'Safe hub autosave missing');return end;reset=frame;phase('reload');emu.reset()end
 if stage=='reload'and frame-reset>400 and map==92 and b(0x7e00d0)==0 then done(b(0x7ecf00+cfg.flag)>=cfg.clear,'Native three transformations/final deaths, no early clear, natural combat and actual reset/Continue');return end
 if frame%600==0 then local rows={};for n=0,2 do local a=0x7ee600+n*512;rows[#rows+1]=string.format('%X:%X hp%d active%d @%d/%d',a,b(a+0x1e7),w(a+0x182),w(a+0x8e),w(a+2),w(a+4))end;print('ACTORS '..table.concat(rows,',')..' party='..w(0x7ee202)..'/'..w(0x7ee204));print('STATE '..stage..' map='..map..' flag='..b(0x7ecf00+cfg.flag)..' E3='..b(0x7ecfe3))end
 if age>6500 or frame>14000 then done(false,'Runtime timeout '..stage)end
end,emu.eventType.endFrame)
