-- File: DCSChatAssistant_GUI.lua
-- Version: 0.1.45
-- DCS Chat Assistant v0.1.45 GUI bridge.
local lfs = require('lfs')
local base = lfs.writedir()
local logDir = base .. 'Logs/DCSChatAssistant/'
lfs.mkdir(base .. 'Logs')
lfs.mkdir(logDir)
local function log(s)
 if _G.log and _G.log.write then pcall(_G.log.write,"DCSChatAssistant",_G.log.INFO,tostring(s)) end
 local f=io.open(logDir .. 'DCSChatAssistant_GUI_' .. os.date('%Y%m%d') .. '.log','a'); if f then f:write(os.date('%H:%M:%S') .. ' ' .. tostring(s) .. '\n'); f:close() end
end
local window, skin, locked, attempted, hidden = nil,nil,false,false,false
local Input, Skin, dxgui
local x,y,w,h=100,100,640,460
local minWidth,minHeight=240,176
local adjusting=false
local nativeScroll, scrollSync
local function fitBounds()
 local px,py=window:getPosition(); local pw,ph=window:getSize()
 local ox,oy,ow,oh=px,py,pw,ph
 local sw,sh=dxgui.GetScreenSize()
 pw=math.min(sw,math.max(minWidth,pw)); ph=math.min(sh,math.max(minHeight,ph))
 px=math.max(0,math.min(px,sw-pw)); py=math.max(0,math.min(py,sh-ph))
 x,y,w,h=px,py,pw,ph
 if not adjusting and (px~=ox or py~=oy or pw~=ow or ph~=oh) then adjusting=true; window:setBounds(px,py,pw,ph); adjusting=false end
end
local active=false
local vr=base..'Logs/DCSChatAssistant/vr/'
local posfile=base..'Scripts/DCSChatAssistant/position.txt'
local pending,seq,lastPoll,lastHistory=nil,0,0,nil
local draftGeneration=0
local function read(path)
 local f=io.open(path,'rb'); if not f then return nil end
 local v=f:read('*a'); f:close(); return v
end
local function savePosition()
 local f=io.open(posfile,'w'); if f then f:write(string.format('%d %d %d %d %d',x,y,w,h,hidden and 1 or 0)); f:close() end
end
local function loadPosition()
 local v=read(posfile); if v then
  local a,b,c,d,flag=v:match('^(%-?%d+) (%-?%d+) (%d+) (%d+)%s*([01]?)')
  if a and tonumber(c)>=minWidth and tonumber(d)>=minHeight then x,y,w,h=tonumber(a),tonumber(b),tonumber(c),tonumber(d); hidden=flag=='1' end
 end
end
local names={'JP','EN','Translate','All','Team','ScrollUp','ScrollDown','ScrollBefore','ScrollThumb','ScrollAfter'}
for i=1,50 do names[#names+1]='History'..i end
local localErrors={}
local function notify(message)
 localErrors[#localErrors+1]='FFFF00\t['..os.date('%H:%M:%S')..'] '..tostring(message):gsub('[\r\n]',' ')
 if #localErrors>50 then table.remove(localErrors,1) end
 lastHistory=nil
end
local function clone(t,seen)
 if type(t)~='table' then return t end
 seen=seen or {}; if seen[t] then return seen[t] end
 local r={}; seen[t]=r; for k,v in pairs(t) do r[k]=clone(v,seen) end
 return setmetatable(r,getmetatable(t))
end
local function recolor(box,hex)
 local s=clone(box:getSkin()); local count=0; local target='0x'..hex..'ff'
 for _,layers in pairs(s.skinData.states) do
  for _,layer in pairs(layers) do
   if type(layer)=='table' then
    if type(layer.bkg)=='table' then
     for k,v in pairs(layer.bkg) do if type(v)=='string' and v:match('^0x%x+$') then layer.bkg[k]='0x212d3aff' end end
    end
    if type(layer.text)=='table' and layer.text.color~=nil then layer.text.color=target; count=count+1 end
   end
  end
 end
 assert(count>0,'no text.color fields'); box:setSkin(s)
 local actual=box:getSkin(); local matched=0
 for _,layers in pairs(actual.skinData.states) do for _,layer in pairs(layers) do if type(layer)=='table' and type(layer.text)=='table' and tostring(layer.text.color):lower()==target:lower() then matched=matched+1 end end end
 log('COLOR target='..target..' changed='..count..' readback='..matched)
end
local lines, first, follow = {},1,true
local offset, maxOffset, pageHeight, firstInset = 0,0,1,0
local restoreAnchor=false
local rows, measuredWidth = {},nil
local layout
local function render(history)
 local previous=lines[first]; local nextLines={}
 for line in (history or ''):gmatch('[^\n]+') do nextLines[#nextLines+1]=line end
 for _,line in ipairs(localErrors) do nextLines[#nextLines+1]=line end
 -- Stable ordering for equal timestamps.
 local indexed={}; for i,line in ipairs(nextLines) do indexed[i]={line=line,index=i} end
 table.sort(indexed,function(a,b) local x,y=a.line:sub(8,17),b.line:sub(8,17); if x==y then return a.index<b.index end; return x<y end)
 lines={}; for i=math.max(1,#indexed-49),#indexed do lines[#lines+1]=indexed[i].line end
 if not follow then
  first=math.min(first,math.max(1,#lines)); for i,line in ipairs(lines) do if line==previous then first=i; break end end
 end
 restoreAnchor=true; measuredWidth=nil
 if layout then layout() end
end
local function textOf(line)
 local hex,text=(line or ''):match('^(%x%x%x%x%x%x)\t(.*)$'); return hex or 'FFFFFF',text or line or ''
end
local nativeEnabled=false
local lastLanguage=nil
local function request(kind)
 if kind=='translate' and not nativeEnabled then return end
 if pending then return end
 local value=(kind=='translate' and window.JP or window.EN):getText()
 if not value or not value:match('%S') then return end
 local jp=nativeEnabled and (window.JP:getText() or '') or ''
 if kind=='translate' then window.EN:setText('') end
 local payload=value
 if kind~='translate' then payload=net.lua2json({english=value,japanese=jp}) end
 seq=seq+1; local id=tostring(os.time())..'-'..tostring(seq)..'-'..tostring(math.random(100000,999999))
 if read(vr..'request') then notify('Busy'); return end
 local f=io.open(vr..'request.tmp','wb'); if not f then notify('Windows app communication failed'); return end
 f:write(id..'\n'..tostring(os.time()+15)..'\n'..kind..'\n'..payload); f:close()
 if not os.rename(vr..'request.tmp',vr..'request') then notify('Request failed'); return end
 pending={id=id,kind=kind,value=value,jp=jp,deadline=os.time()+180,generation=draftGeneration}

end
local function poll()
 local now=os.time(); if now==lastPoll then return end; lastPoll=now
 local lang=read(vr..'language') or 'en\n0'
 if lang~=lastLanguage then
  lastLanguage=lang; nativeEnabled=lang:sub(-1)=='1'
  draftGeneration=draftGeneration+1; window.JP:setEnabled(nativeEnabled); window.Translate:setEnabled(nativeEnabled)
  if not nativeEnabled then window.JP:setText('') end
 end
 local history=read(vr..'history'); if (history or '')~=lastHistory then render(history); lastHistory=history or '' end
 if not pending then return end
 local r=read(vr..'response'); local id,status,value
 if r then id,status,value=r:match('^([^\n]+)\n([^\n]+)\n(.*)$') end
 if id==pending.id then
  if status=='OK' and pending.generation==draftGeneration then
   if pending.kind=='translate' then if window.JP:getText()==pending.value then window.EN:setText(value) end
   elseif window.EN:getText()==pending.value and window.JP:getText()==pending.jp then window.JP:setText(''); window.EN:setText('') end
  end
  if status~='OK' then notify((pending.kind=='translate' and ('Translation failed: ') or ('Send failed: '))..value) end; pending=nil
 elseif now>pending.deadline then notify('Response timeout: check chat before retrying'); pending=nil end
end
local function unlock()
 if locked then DCS.unlockKeyboardInput(true); locked=false end
end
local function lock()
 if not locked then
  local keys=Input.getDeviceKeys(Input.getKeyboardDeviceName())
  local actions=Input.getEnvTable().Actions
  for _,name in ipairs({'iCommandChat','iCommandAllChat','iCommandFriendlyChat','iCommandChatShowHide'}) do
   if actions[name] then
    for _,event in ipairs(Input.getUiLayerCommandKeyboardKeys(actions[name]) or {}) do
     for j=#keys,1,-1 do if keys[j]==event then table.remove(keys,j) end end
    end
   end
  end
  DCS.lockKeyboardInput(keys); locked=true
 end
end
local function blur()
 if window then window.JP:setFocused(false); window.EN:setFocused(false) end
 unlock()
end
local function safe(fn)
 return function(...)
  local ok,e=pcall(fn,...); if not ok then log(e); pcall(unlock) end
 end
end
local function toggle()
 if not window then return end
 blur()
 if not hidden then
  local px,py=window:getPosition(); local pw,ph=window:getSize()
  if type(px)=='number' and type(py)=='number' and type(pw)=='number' and type(ph)=='number' and pw>=minWidth and ph>=minHeight then
   x,y,w,h=px,py,pw,ph
  end
 end
 hidden=not hidden
 if hidden then
  for _,n in ipairs(names) do window[n]:setVisible(false) end
  window.HistoryViewport:setVisible(false)
  if nativeScroll then nativeScroll:setVisible(false) end
  window:setSkin(Skin.windowSkinChatMin()); window:setBounds(0,0,1,1)
 else
  window:setSkin(skin); adjusting=true; window:setBounds(x,y,w,h); adjusting=false; fitBounds(); window:setVisible(true)
  window.HistoryViewport:setVisible(true)
  for _,n in ipairs(names) do window[n]:setVisible(true) end
  if layout then layout() end
 end
 savePosition()
 log('hidden='..tostring(hidden)..' restore bounds='..x..','..y..','..w..','..h)
end
local registered={}
local lastKeyPoll=0
local currentKey='Ctrl+Shift+j'
local function updateKey()
 local now=os.time(); if now==lastKeyPoll then return end; lastKeyPoll=now
 local key=read(vr..'hotkey') or 'Ctrl+Shift+j'
 if key==currentKey and registered[key] then return end
 if not key:match('^[%w+]+$') then return end
 if not registered[key] then
  window:addHotKeyCallback(key,safe(function() if currentKey==key then toggle() end end))
  registered[key]=true
 end
 currentKey=key
end
local cache={}
layout=function()
 if hidden or adjusting then return end
 local a,b=window:getSize()
 local top, inset = 8, 4
 local jpHeight, enHeight, inputGap = 18, 32, 4
 local gap1,gap2=6,2
 local blockHeight=jpHeight+inputGap+enHeight
 local buttonHeight=math.floor((blockHeight-gap1-gap2)/3)
 gap2=blockHeight-3*buttonHeight-gap1
 -- Preserve the estimated 18-unit non-client offset from the v0.1.18 screenshot.
 local bottom = 18 + 2*inputGap
 local jpY=b-bottom-blockHeight
 local enY=jpY+jpHeight+inputGap
 local available=math.max(1,jpY-top-4); local width=a-34
 window.HistoryViewport:setBounds(inset,top,width,available)
 if measuredWidth~=width then
  if measuredWidth~=nil then restoreAnchor=true end
  local total=0; local nextRows={}
  for i,line in ipairs(lines) do
   local box=window['History'..i]; local hex,text=textOf(line)
   box:setSize(width,math.max(1,available))
   if cache[i]~=line then box:setText(text); recolor(box,hex); cache[i]=line end
   local _,height=box:calcSize()
   assert(type(height)=='number' and height>0,'Invalid history text height')
   local rh=math.ceil(height)
   nextRows[i]={top=total,height=rh}; total=total+rh+3
  end
  rows=nextRows; measuredWidth=width
 end
 local last=rows[#rows]; local total=last and last.top+last.height or 0
 pageHeight=available; maxOffset=math.max(0,total-available)
 if follow then offset=maxOffset
 elseif restoreAnchor and rows[first] then offset=rows[first].top+math.min(firstInset,rows[first].height-1) end
 restoreAnchor=false
 offset=math.max(0,math.min(maxOffset,offset))
 first=1; firstInset=0
 for i,row in ipairs(rows) do
  if row.top+row.height+3>offset then first=i; firstInset=math.max(0,offset-row.top); break end
 end
 -- Keep complete native-wrapped messages inside a dedicated viewport.
 for i=1,50 do
  local box=window['History'..i]; local row=rows[i]
  local visible=row and row.top+row.height>offset and row.top<offset+available
  if visible then box:setBounds(0,row.top-offset,width,row.height) end
  box:setVisible(not not visible)
 end
 local scroll=maxOffset>0
 -- Fallback uses a proportional thumb and clickable page regions.
 local function fallback(visible)
  local trackY,trackH=top+24,math.max(1,available-48)
  local thumbH=math.min(trackH,math.max(12,math.floor(trackH*available/math.max(1,total)+0.5)))
  local thumbY=math.floor((trackH-thumbH)*offset/math.max(1,maxOffset)+0.5)
  local function segment(name,y,height)
   local widget=window[name]; widget:setBounds(a-30,y,22,math.max(1,height)); widget:setVisible(visible and height>0)
  end
  segment('ScrollBefore',trackY,thumbY)
  segment('ScrollThumb',trackY+thumbY,thumbH)
  segment('ScrollAfter',trackY+thumbY+thumbH,trackH-thumbY-thumbH)
 end
 window.ScrollUp:setBounds(a-30,8,22,24); window.ScrollDown:setBounds(a-30,8+available-24,22,24)
 window.ScrollUp:setVisible(scroll and not nativeScroll); window.ScrollDown:setVisible(scroll and not nativeScroll)
 if nativeScroll then
  scrollSync=true
  local ok,e=pcall(function() nativeScroll:setBounds(a-30,8,22,available); nativeScroll:setRange(0,math.max(available,total)); nativeScroll:setStep(1); nativeScroll:setPageStep(available); nativeScroll:setThumbValue(available); nativeScroll:setValue(offset); nativeScroll:setVisible(scroll) end)
  scrollSync=false
  if not ok then log('Native scrollbar fallback: '..tostring(e)); pcall(function() nativeScroll:setVisible(false) end); nativeScroll=nil; window.ScrollUp:setVisible(scroll); window.ScrollDown:setVisible(scroll) end
 end
 fallback(scroll and not nativeScroll)
 window.JP:setBounds(8,jpY,a-90,jpHeight); window.EN:setBounds(8,enY,a-90,enHeight)
 window.Translate:setBounds(a-78,jpY,70,buttonHeight)
 window.Team:setBounds(a-78,jpY+buttonHeight+gap1,70,buttonHeight)
 window.All:setBounds(a-78,jpY+2*buttonHeight+gap1+gap2,70,buttonHeight)
end
local function scrollBy(delta)
 offset=math.max(0,math.min(maxOffset,offset+delta)); follow=offset==maxOffset; layout()
end
local function create()
 package.path=package.path .. ';.\\Scripts\\?.lua;.\\Scripts\\UI\\?.lua;'
 local loader=require('DialogLoader'); Input=require('Input'); Skin=require('Skin'); dxgui=require('dxgui')
 window=assert(loader.spawnDialogFromFile(base..'Scripts/DCSChatAssistant/Window.dlg'))
 for i=1,50 do window['History'..i]=assert(window.HistoryViewport['History'..i]) end
 skin=window:getSkin()
 local ws=clone(skin)
 for _,layers in pairs(ws.skinData.states or {}) do for _,layer in pairs(layers) do if type(layer)=='table' and type(layer.bkg)=='table' then for k,v in pairs(layer.bkg) do if type(v)=='string' and v:match('^0x%x+$') then layer.bkg[k]='0x212d3aff' end end end end end
 window:setSkin(ws); skin=window:getSkin()
 -- Optional native control: isolated from the working dialog.
 local ok,e=pcall(function()
  local VertScrollBar=require('VertScrollBar')
  local bar=assert(VertScrollBar.new())
  bar:setSkin(Skin.vertScrollBarSkin())
  bar:setVisible(false)
  bar:setRange(1,50); bar:setStep(1); bar:setPageStep(1); bar:setThumbValue(1); bar:setValue(1)
  bar:addChangeCallback(safe(function() if nativeScroll and not scrollSync and not hidden then offset=math.max(0,math.min(maxOffset,math.floor(bar:getValue()+0.5))); follow=offset==maxOffset; layout() end end))
  window:insertWidget(bar); nativeScroll=bar
 end)
 log('Native scrollbar probe: '..tostring(ok)..' '..tostring(e))
 for _,n in ipairs({'JP','EN'}) do
  local box=window[n]
  box:addFocusCallback(safe(function(self) if self:getFocused() then lock() else unlock() end end))
  box:addKeyDownCallback(safe(function(self,key) if key=='escape' then self:setFocused(false); unlock() end end))
  local registeredDouble, doubleError=pcall(function()
   box:addMouseDoubleDownCallback(safe(function(self, mx, my, button)
    log('Double click '..n..' button='..tostring(button))
    draftGeneration=draftGeneration+1; self:setText(''); if n=='JP' then window.EN:setText('') end; self:setFocused(true)
   end))
  end)
  log('Double click registration '..n..': '..tostring(registeredDouble)..' '..tostring(doubleError))
 end
 window.Translate:addMouseUpCallback(safe(function() blur(); request('translate') end))
 window.All:addMouseUpCallback(safe(function() blur(); request('all') end))
 window.Team:addMouseUpCallback(safe(function() blur(); request('team') end))
 window.ScrollUp:addMouseUpCallback(safe(function() blur(); scrollBy(-18) end))
 window.ScrollDown:addMouseUpCallback(safe(function() blur(); scrollBy(18) end))
 window.ScrollBefore:addMouseUpCallback(safe(function() blur(); scrollBy(-pageHeight) end))
 window.ScrollAfter:addMouseUpCallback(safe(function() blur(); scrollBy(pageHeight) end))
 -- Wheel API is optional; only use a numeric delta when the callback supplies one.
 local function wheel(self,mx,my,delta)
  if not hidden and type(delta)=='number' and delta~=0 then scrollBy(delta>0 and -18 or 18) end
 end
 local wheelOk,wheelError=pcall(function()
  for i=1,50 do window['History'..i]:addMouseWheelCallback(safe(wheel)) end
 end)
 log('Wheel callback probe: '..tostring(wheelOk)..' '..tostring(wheelError))
 for i=1,50 do window['History'..i]:setTextWrapping(true) end
 updateKey()
 window:addSizeCallback(safe(function() if not hidden and not adjusting then fitBounds(); layout(); savePosition() end end))
 window:addPositionCallback(safe(function() if not hidden and not adjusting then fitBounds(); savePosition() end end))
 loadPosition(); local restoreHidden=hidden; hidden=false
 adjusting=true; window:setBounds(x,y,w,h); adjusting=false; fitBounds(); window:setVisible(true); layout()
 if restoreHidden then toggle() else savePosition() end
 log('GUI created v0.1.45')
end
local cb={}
function cb.onSimulationFrame()
 if not attempted then attempted=true; safe(create)() end
 if window then safe(updateKey)(); if active then safe(poll)() end end
end
cb.onSimulationStop=safe(function() active=false; blur(); if window then savePosition() end end)
cb.onSimulationStart=safe(function() active=true end)
cb.onMissionLoadEnd=safe(function() active=true end)
log('Hook loaded')
DCS.setUserCallbacks(cb)
