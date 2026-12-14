-- Actual native-map render fixture, not a reconstruction. Debug travel and
-- camera positioning isolate palette coverage; no manual gameplay pass inferred.
local cfg=orbGlobalFixture;local t=emu.memType.snesDebug;local frame,age,index=0,0,1;local stage='boot';local pending;local actor;local paletteBefore
local function b(a)return emu.read(a,t)end;local function w(a)return emu.read16(a,t)end
local function hex(s)return(s:gsub('.',function(c)return string.format('%02X',string.byte(c))end))end
local function span(a,n,k)local s={};for i=0,n-1 do s[#s+1]=string.char(emu.read(a+i,k or t))end;return table.concat(s)end
local function phase(s)stage=s;age=0 end
local function orb()for a=0x600,0x1600,0x200 do if b(0x7ee1e7+a)==0x55 and b(0x7ee000+a)>0 and b(0x7ee000+a)<128 then return a end end end
local function samePalette()if not cfg.table then return true end;local offset=w(0x7ee0f8+actor);local actual,expected={},{};for n=0,14 do actual[#actual+1]=emu.read16(256+offset+n*2,emu.memType.snesCgRam);expected[#expected+1]=w(0xc00000+cfg.table+cfg.entries[index][3]*30+n*2)end;table.sort(actual);table.sort(expected);return table.concat(actual,',')==table.concat(expected,',')end
for _,pc in ipairs({0x00b6a4,0xc0b6a4})do emu.addMemoryCallback(function()if pending and b(0x7e00d0)==0 then local e=pending;pending=nil;local function l(a)return b(a)+256*b(a+1)+65536*b(a+2)end;local ptr=l(l(0xc1e7a3)+e*3);emu.write16(0x7e00d1,ptr&65535,t);emu.write(0x7e00d3,ptr>>16,t);emu.write16(0x7e00d4,0x200,t);emu.write(0x7e00d0,1,t);for _,a in ipairs({0x7e00cc,0x7e00cd,0x7e00ce})do emu.write(a,0,t)end;emu.write(0x7e00d9,b(0x7e00d9)|128,t)end end,emu.callbackType.exec,pc,pc,emu.cpuType.snes)end
emu.addEventCallback(function()local p={a=false,b=false,x=false,y=false,start=false,select=false,up=false,down=false,left=false,right=false,l=false,r=false};if stage=='boot'then p.start=frame>=120 and frame%180<8;p.b=not p.start and frame>260 and frame%48<10 elseif stage=='enter'and(b(0x7e00d0)&128)~=0 then p.b=age%48<6 end;emu.setInput(p,0)end,emu.eventType.inputPolled)
emu.addEventCallback(function()
 frame=frame+1;age=age+1;local map=w(0x7e00dc)
 if stage=='boot'and frame>600 and map==92 and b(0x7e00d0)==0 then pending=cfg.entries[index][2];phase('enter')end
 if stage=='enter'and map==cfg.entries[index][1]and b(0x7e00d0)==0 and age>120 then actor=orb();if actor then for slot=0,0x400,0x200 do emu.write16(0x7ee182+slot,9999,t);emu.write16(0x7ee184+slot,9999,t)end;phase('view')end end
 if stage=='view'and age==120 then
  if not samePalette()then print('FAIL rendered Orb CGRAM map='..map);emu.stop(2);return end
  local x,y=(w(0x7ee002+actor)-w(0x7e00a8))%w(0x7e00c0),(w(0x7ee004+actor)-w(0x7e00aa))%w(0x7e00c2)
  if x<8 or x>248 or y<8 or y>196 then print('FAIL Orb outside viewport map='..map..' x='..x..' y='..y);emu.stop(2);return end
  print(string.format('FRAME map=%d weapon=%d actor=%04X paletteOffset=%d screenX=%d screenY=%d',map,cfg.entries[index][3],actor,w(0x7ee0f8+actor),x,y));print('PNG '..map..' '..hex(emu.takeScreenshot()));print('PAL '..map..' '..hex(span(0,512,emu.memType.snesCgRam)));print('WORLD '..map..' '..hex(span(0x7fb800,0x800)));phase('stable')
 end
 if stage=='stable'and age==90 then if not samePalette()then print('FAIL later Orb palette map='..map);emu.stop(2);return end;print('PASS_NATIVE_NONPALACE '..cfg.label..' map='..map..' weapon='..cfg.entries[index][3]);if index<#cfg.entries then index=index+1;pending=cfg.entries[index][2];phase('enter')else print('PASS_GLOBAL_RENDER '..cfg.label);emu.stop(0)end end
 if(stage~='boot'and age>2200)or frame>14000 then print('FAIL global render timeout '..stage..' map='..map..' expected='..cfg.entries[index][1]);emu.stop(2)end
end,emu.eventType.endFrame)
