-- Wilds Input Manager | REFramework Lua 5.4
-- All changes are transient, on the game's update thread. Never edit UI / keyboard tables.
local file="WildsInputManager"
local status={state="waiting",version="0.23.0",comboMs=0,diveMs=0}
local function report(s,note)
    status.state=s
    status.note=note or ""
    pcall(json.dump_file,file..".status.json",status)
    log.info("[WIM] "..s.." "..status.note)
end
local keys={"UP","DOWN","LEFT","RIGHT","N","S","W","E","L1","L2","L3","R1","R2","R3"}
local index={CREATE=14,TOUCH=16,LU=18,LD=19,LL=20,LR=21,BOTH=-1}
local extended={}
for name in ([[ATTACK_00 ATTACK_01 ATTACK_SP ATTACK_SP_B WEAPON_ON WEAPON_SP_ON WEAPON_OFF DODGE SIT DASH
DASH_TOGGLE CAMERA_RESET CAMERA_LOCK_CHANGE CAMERA_HUNT_SKIP ITEM_SLIDER_OPEN
CLIMB_WALL_FALL CLIMB_WALL_JUMP INTERACT_ACTION_START AIM POP FACILITY POP_CHANGE_SELECT
POP_CHANGE_SELECT_R UI_DECIDE UI_CANCEL SLINGER_SHOOT CATCH_SLINGER_SHOOT
EX_FIELD_CATCH_SHOOT WP_ON_SLINGER_SHOOT WP_ON_ACTIVE_SKILL ITEM ACTION_CANCEL
FISHING_ACTION MAP_CHANGE BT_RIDE_ENDURE BT_RIDE_CANCEL BT_RIDE_ATTACK_S BT_RIDE_ATTACK_L
BT_RIDE_ATTACK_WP PT_CALL PT_CALL_KEEP WEAPON_CHANGE ACCESS_ITEM_BAG PT_SPEED_UP
PT_TOGGLE_DASH PT_MAX_SPEED PT_SPEED_DOWN PT_MANUAL_CALL PT_GLIDE PT_DISMOUNT EX_FIELD_U
EX_FIELD_D CHAIR_EMOTE_UP CHAIR_EMOTE_DOWN CHAIR_EMOTE_LEFT CHAIR_EMOTE_RIGHT
CHAIR_EMOTE_ADD_1 CHAIR_EMOTE_ADD_2 CHAIR_EMOTE_CANCEL CHAIR_EMOTE_STAND MUSICAL_EMOTE_00
MUSICAL_EMOTE_01 MUSICAL_EMOTE_02 MUSICAL_EMOTE_03 MUSICAL_EMOTE_CANCEL MOVE_FRONT MOVE_BACK
MOVE_LEFT MOVE_RIGHT CAMERA_UP CAMERA_DOWN CAMERA_LEFT CAMERA_RIGHT]]):gmatch("%S+") do extended[name]=true end
for i,b in ipairs(keys) do index[b]=i-1 end
-- Use action names to look up the game's own Guid arrays; no memory offsets.
local sources={UP="PT_CALL",DOWN="PT_MANUAL_CALL",LEFT="ACCESS_ITEM_BAG",RIGHT="WEAPON_CHANGE",
  N="ATTACK_00",S="DODGE",W="ITEM",E="ATTACK_01",L1="ITEM_SLIDER_OPEN",R1="DASH",
  L2="AIM",R2="ATTACK_SP",L3="DASH_TOGGLE",R3="CAMERA_LOCK_CHANGE"}
local watched={}
local weapons={}
local selected
local function validateActions(rows,watch,edition)
    assert(type(rows)=="table","missing assignments")
    for name,b in pairs(rows) do
        assert((extended[name]==true or extended[name]==edition) and (index[b] or
            b=="NONE" and name~="MAP_CHANGE" and name~="CAMERA_HUNT_SKIP" and name~="ITEM_SLIDER_OPEN" and name~="UI_DECIDE" and name~="UI_CANCEL") and (b~="BOTH" or name=="MAP_CHANGE" or name=="CAMERA_HUNT_SKIP"),"bad action or button "..tostring(name))
        watch[name]=true
    end
end
-- Compile only named player actions. UI and keyboard tables are never targets.
local routable={}
for name in ([[ATTACK_00 ATTACK_01 ATTACK_SP ATTACK_SP_B WEAPON_ON WEAPON_SP_ON WEAPON_OFF
DODGE SIT DASH DASH_TOGGLE CAMERA_RESET CAMERA_LOCK_CHANGE AIM SLINGER_SHOOT
WP_ON_SLINGER_SHOOT WP_ON_ACTIVE_SKILL ITEM ACTION_CANCEL PT_CALL WEAPON_CHANGE
ACCESS_ITEM_BAG PT_MANUAL_CALL BOOST_WEAPON_OFF BOOST_WEAPON_OFF_DASH
BOOST_ONOFF_L BOOST_ONOFF_R BOOST_TRIGGER]]):gmatch("%S+") do routable[name]=true end
local function extraCode(b)
    if b=="EDGE_L" or b=="EDGE_R" then return true end
    local f=b:match("^F(%d%d)$")
    if f then return tonumber(f)>=13 and tonumber(f)<=24 end
    local id=b:match("^H[0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F]%.([1-9]%d%d?)$")
    return id and tonumber(id)>=13 and tonumber(id)<=128
end
local function validRoutes(c)
    local list=c.routes
    if list==nil then return end
    assert(type(list)=="table" and #list<=64,"invalid routes")
    local used={}
    for i,r in ipairs(list) do
        assert(type(r)=="table" and type(r.on)=="boolean" and type(r.keep)=="boolean" and
            type(r.title)=="string" and #r.title<=144 and not r.title:find("%c"),"invalid shortcut")
        assert(r.phase=="drawn" or r.phase=="free" or r.phase=="both","invalid shortcut phase")
        assert(r.scope=="all" or (type(r.scope)=="string" and r.scope:match("^wp%d%d$") and tonumber(r.scope:sub(3))<14),"invalid shortcut weapon")
        for _,part in ipairs({"input","output"}) do
            local codes=r[part]
            assert(type(codes)=="table" and #codes>=1 and #codes<=(part=="input" and 3 or 5),"invalid chord size")
            local once={}
            for _,b in ipairs(codes) do
                assert(type(b)=="string" and not once[b],"repeated key")
                once[b]=true
                if part=="output" and b:sub(1,1)~="@" then
                    assert(b=="ITEM_SLIDER_OPEN" and #codes==1 or routable[b] and (extended[b]==true or extended[b]==c.edition),"invalid action")
                else
                    if part=="output" then b=b:sub(2) end
                    assert(part=="input" and extraCode(b) or index[b] and index[b]>=0 and index[b]<=16,"invalid button")
                end
            end
        end
        local order={table.unpack(r.input)}
        table.sort(order)
        local key=r.scope.."/"..r.phase.."/"..table.concat(order,"+")
        if r.on then assert(not used[key],"duplicate shortcut");used[key]=true end
    end
end

-- Only these *named* gamepad functions belong to the open radial menu.
-- DIRECT, mouse wheel, cancel, confirm and inventory screens stay native.
local bar={names={}}
for _,name in ipairs({"ITEM_LEFT","ITEM_RIGHT","BULLET_ITEM_UP","BULLET_ITEM_DOWN",
                      "PALLET_LEFT","PALLET_RIGHT","PALLET_UP","PALLET_DOWN"}) do
    bar.names[name]=name
    if name:find("^PALLET_") then bar.names[name.."_ON"]=name end
end
function bar.validate(c)
    if c.itemBar==nil then c.itemBar={} end
    assert(type(c.itemBar)=="table","invalid item bar")
    for name,key in pairs(c.itemBar) do
        assert(bar.names[name]==name and (key=="NONE" or (index[key] and index[key]>=0 and index[key]<14)),"invalid item bar binding")
    end
end

local function parse(c)
    local watch,profiles={},{}
    assert(type(c)=="table","config missing")
    bar.validate(c)
    assert(c.edition==nil or c.edition=="Wilds" or c.edition=="Ascendance","wrong game edition")
    c.edition=c.edition or "Wilds"
    if c.edition=="Ascendance" then
        for name in ("PT_GLIDE_JUMP BOOST_WEAPON_OFF BOOST_WEAPON_OFF_DASH BOOST_ONOFF_L BOOST_ONOFF_R BOOST_TRIGGER EX_LOBBY512_DODGE SWIM_DASH STORY_SKIP"):gmatch("%S+") do extended[name]="Ascendance" end
    end
    assert((c.schema==1 or c.schema==2) and type(c.enabled)=="boolean" and type(c.share)=="boolean","invalid config")
    for _,field in ipairs({"holdAttack","holdItem","holdGather"}) do
        assert(c[field]==nil or type(c[field])=="boolean","invalid "..field)
    end
    assert(c.comboBuffer==nil or type(c.comboBuffer)=="boolean","invalid buffer flag")
    assert(c.comboTrace==nil or type(c.comboTrace)=="boolean","invalid attack log flag")
    assert(c.diveTrace==nil or type(c.diveTrace)=="boolean","invalid dive test flag")
    assert(c.diveGrace==nil or type(c.diveGrace)=="boolean","invalid dive flag")
    if c.wheelMode==nil then c.wheelMode="hold" end
    if c.wheelMs==nil then c.wheelMs=180 end
    if c.mapHoldMs==nil then c.mapHoldMs=1000 end
    assert(type(c.mapHoldMs)=="number" and c.mapHoldMs>=500 and c.mapHoldMs<=1500 and c.mapHoldMs%50==0,"invalid map hold time")
    assert(c.wheelMode=="hold" or c.wheelMode=="toggle" or c.wheelMode=="split" or c.wheelMode=="tapWheel","invalid wheel mode")
    assert(type(c.wheelMs)=="number" and c.wheelMs>=100 and c.wheelMs<=500 and c.wheelMs%10==0,"invalid wheel threshold")
    assert(c.tapDash==nil or type(c.tapDash)=="boolean","invalid tap dash")
    if c.dashMs==nil then c.dashMs=180 end
    assert(type(c.dashMs)=="number" and c.dashMs>=100 and c.dashMs<=400 and c.dashMs%10==0,"invalid dash threshold")
    if c.diveMs==nil then c.diveMs=120 end
    assert(type(c.diveMs)=="number" and c.diveMs>=30 and c.diveMs<=500 and c.diveMs%10==0,"invalid dive window")
    if c.comboMs==nil then c.comboMs=40 end
    assert(type(c.comboMs)=="number" and c.comboMs>=10 and c.comboMs<=100 and c.comboMs%5==0,"invalid extra delay")
    validRoutes(c)
    if c.schema==2 then
        validateActions(c.actions,watch,c.edition)
        if c.weapons then
            assert(type(c.weapons)=="table","invalid weapon layouts")
            for key,rows in pairs(c.weapons) do
                local id=tonumber(tostring(key):match("^wp(%d%d)$"))
                assert(id and id<14,"invalid weapon id")
                validateActions(rows,watch,c.edition)
                profiles[id]=rows
            end
        end
    else c.actions={} end
    local used={}
    for _,k in ipairs(keys) do
        local b=c.bindings[k]
        assert(index[b] and index[b]>=0 and index[b]<14 and not used[b],"duplicate or invalid binding: "..k)
        used[b]=true
    end
    for _,k in ipairs({"UP","DOWN","LEFT","RIGHT"}) do
        assert(c.bindings[k]==k,"D-pad reserved for native item controls")
    end
    assert(c.share==true or ({L1=true,L2=true,R1=true,R2=true,L3=true})[c.bindings.L1],"wheel button conflicts with native controls")
    if c.turns then
        assert(type(c.turns)=="table","invalid turns")
        for k,v in pairs(c.turns) do
            assert(type(k)=="string" and type(v)=="number" and v~=0 and v>=-100 and v<=100 and v%1==0,"invalid turn percentage")
        end
    end
    return c,watch,profiles
end
local valid,cfg,watch,profiles=pcall(function() return parse(json.load_file(file..".json")) end)
local lastRevision
if valid then
    watched,weapons=watch,profiles
    lastRevision=cfg.revision
    status.revision,status.edition=cfg.revision,cfg.edition
    if cfg.enabled then report("waiting") else report("off") end
else
    report("error",tostring(cfg));cfg=nil
end
local function enum(n)
    local r={}
    for _,f in ipairs(assert(sdk.find_type_definition(n)):get_fields()) do
        if f:is_literal() then r[f:get_data(nil)]=f:get_name() end
    end
    return r
end
local function guid(a,i)
    local cell=a and a[i or 0]
    assert(cell,"player keys are being rebuilt")
    return cell:call("ToString()")
end
local function item(list,id)
    return list:call("get_Item",id)
end
-- Never infer that all actions on the same physical button should move.
-- Legacy presets leave interactions alone. Only explicit schema 2 overrides can change these player actions.
local editable={}
for name in ([[
ATTACK_00 ATTACK_01 ATTACK_SP ATTACK_SP_B WEAPON_ON WEAPON_SP_ON WEAPON_OFF
DODGE SIT DASH DASH_TOGGLE CAMERA_RESET CAMERA_LOCK_CHANGE ITEM_SLIDER_OPEN
AIM SLINGER_SHOOT WP_ON_SLINGER_SHOOT WP_ON_ACTIVE_SKILL ITEM
BT_RIDE_ENDURE BT_RIDE_ATTACK_S BT_RIDE_ATTACK_L BT_RIDE_ATTACK_WP
PT_SPEED_UP PT_TOGGLE_DASH PT_MAX_SPEED PT_SPEED_DOWN PT_DISMOUNT
]]):gmatch("%S+") do editable[name]=true end
local function capture(input)
    local cache=assert(input._GameKeyInfoArray,"waiting for input")
    local r={}
    for i=0,cache:get_size()-1 do
        local x=cache[i]
        local id=x._InputIndex
        r[id]=r[id] and -1 or x._KeyIndex
    end
    return r
end
local function uiFingerprint(ui)
    local a=ui._GameKeyInfoArray
    local r={}
    for i=0,a:get_size()-1 do
        local x=a[i]
        r[#r+1]=x._InputIndex.."="..x._KeyIndex
    end
    return table.concat(r,","),#r
end
local function icon(gui,id)
    local setting=gui:call("createIconSettingFromPlayerFunc",id,12)
    return gui:call("convertFuncToIconUVPatternCore",0,setting)
end
-- Copy Guid values into a dedicated array per action. Sharing the default's
-- mutable reference would let the game overwrite other actions on config reload.
local function cloneKeys(src)
    local dest=src:call("Clone()")
    assert(dest and dest~=src and dest:get_size()==src:get_size() and guid(dest)==guid(src),"array copy failed")
    return dest
end
-- Take one Guid from the native two-button map binding. The destination
-- already contains a single button, so all remaining slots stay empty.
local function singleKey(template,src,slot)
    local dest=cloneKeys(template)
    local array=sdk.find_type_definition("System.Array")
    local copy
    for _,method in ipairs(array:get_methods()) do
        if method:get_name()=="Copy" and method:is_static() then
            local types={}
            for i,t in ipairs(method:get_param_types()) do types[i]=t:get_full_name() end
            if table.concat(types,",")=="System.Array,System.Int32,System.Array,System.Int32,System.Int32" then
                copy=method
                break
            end
        end
    end
    assert(copy,"no compatible Array.Copy overload")
    copy:call(nil,src,slot,dest,0,1)
    assert(guid(dest)==guid(src,slot),"button copy failed")
    for i=1,dest:get_size()-1 do
        assert(guid(dest,i)=="00000000-0000-0000-0000-000000000000","unexpected secondary key")
    end
    return dest
end
local function setup(mgr,p,ui,gui)
    local names=enum("app.PlayerKey.PAD")
    local ids={}
    for id,n in pairs(names) do ids[n]=id end
    local last=cfg.edition=="Ascendance" and 85 or 75
    assert(ids.CAMERA_RIGHT==last and ids.MAX==last+1 and (last==75 or ids.BOOST_TRIGGER==58 and ids.PT_GLIDE_JUMP==51),"controller table and game edition differ")
    local base=assert(mgr:call("get_DefaultPadPlayerGameKeyDefData"))
    local active=p._GameKeyDefData
    assert(base~=active and active~=ui._GameKeyDefData and active==mgr:call("get_PadPlayerGameKeyDefData"),"unexpected shared table")
    local v,defaults=active._Values,base._Values
    local count=v:call('get_Count')
    assert(count==defaults:call('get_Count') and count>last,"unknown data layout")
    local donor,lookup={},{}
    for b,name in pairs(sources) do
        local id=assert(ids[name],name)
        local a=item(defaults,id)._Key
        local g=guid(a)
        assert(not lookup[g] and a:get_size()==4 and not g:match("^00000000%-0000%-0000%-0000%-000000000000$"),"invalid source "..name)
        donor[b]=a
        lookup[g]=b
    end
    local extra=next(watched)~=nil
    local weapon=weapons[selected] or {}
    -- A blank secondary slot is a native empty Guid. Never alter the donor.
    if extra then
        donor.NONE=singleKey(donor.L1,donor.L1,1)
        assert(guid(donor.NONE)=="00000000-0000-0000-0000-000000000000","nonempty spare slot")
        lookup[guid(donor.NONE)]="NONE"
    end
    if extra then
        for name,b in pairs(watched) do
            assert(ids[name] and ids[name]>=0 and ids[name]<=last,"unknown player action "..name)
        end
        for i,b in ipairs({"LU","LD","LL","LR"}) do
            local donorRow=item(defaults,ids[({"MOVE_FRONT","MOVE_BACK","MOVE_LEFT","MOVE_RIGHT"})[i]])._Key
            local expected=({"3782a01a","119e35cd","08d4db1c","61184a9b"})[i]
            if guid(donorRow):sub(1,8)==expected then
                donor[b]=donorRow
                lookup[guid(donorRow)]=b
            end
        end
    end
    if cfg.share or extra then
        local map=item(defaults,ids.MAP_CHANGE)._Key
        -- Require the observed Create/Touch ordering. Do not assume this for other versions.
        assert(guid(map,0):sub(1,8)=="c713a01f" and guid(map,1):sub(1,8)=="cbda6211","unsupported map buttons")
        donor.CREATE=singleKey(donor.L1,map,0)
        donor.TOUCH=singleKey(donor.L1,map,1)
        lookup[guid(donor.CREATE)]="CREATE"
        lookup[guid(donor.TOUCH)]="TOUCH"
    end
    local before=capture(p)
    local state={protected={},def=active,changes={},checks={},icons={},ui=uiFingerprint(ui)}
    local expectedRows=0
    for id=0,(extra and last or assert(ids.EX_FIELD_D)) do
        local name=assert(names[id],"unknown action "..id)
        local raw=item(defaults,id)
        local cur=item(v,id)
        local custom=weapon[name] or cfg.actions[name]
        if editable[name] or watched[name] or (cfg.share and name=="MAP_CHANGE") then
            local orig=lookup[guid(raw._Key)]
            expectedRows=expectedRows+1
            assert(orig,"unknown controller key "..name)
            if name=="PT_DISMOUNT" then assert(orig=="S","unexpected Seikret dismount key") end
            local dest=editable[name] and cfg.bindings[orig] or (name=="MAP_CHANGE" or name=="CAMERA_HUNT_SKIP") and "BOTH" or orig
            if cfg.share and name=="ITEM_SLIDER_OPEN" then dest="CREATE" end
            if cfg.share and name=="MAP_CHANGE" then dest="TOUCH" end
            if custom then dest=custom end
            local pair=name=="MAP_CHANGE" or name=="CAMERA_HUNT_SKIP"
            if not cfg.enabled then dest=pair and "BOTH" or orig end
            if pair then
                assert(guid(raw._Key,0)==guid(donor.CREATE) and guid(raw._Key,1)==guid(donor.TOUCH),"unexpected paired action "..name)
            end
            local target=assert(dest=="BOTH" and raw._Key or donor[dest],"unavailable source "..name.." / "..dest)
            local old=cur._Key
            local now=lookup[guid(old)]
            local dual=pair and before[id]==-1
            assert(cur~=raw and cur._Define==id and (dual or before[id]==index[now]) and now,"unexpected binding "..name)
            if now~="NONE" and not dual and not state.icons[now] then state.icons[now]=icon(gui,id) end
            local different=(dual and dest~="BOTH") or (not dual and now~=dest)
            if different then target=cloneKeys(target) end
            local change={row=cur,id=id,name=name,old=old,new=target,button=dest}
            if different then state.changes[#state.changes+1]=change end
            state.checks[#state.checks+1]=change
        else
            state.protected[name]={id=id,physical=before[id]}
            if before[id] and before[id]>=0 and id<=ids.EX_FIELD_D then
                local b=keys[before[id]+1]
                if b and not state.icons[b] then state.icons[b]=icon(gui,id) end
            end
        end
    end
    assert(#state.checks==expectedRows and expectedRows>=(cfg.share and 29 or 28),"not enough actions")
    state.pad=ids
    return state
end
local function setRows(p,st,undo)
    assert(p._GameKeyDefData==st.def,"player data replaced")
    for _,x in ipairs(st.changes) do x.row:call("set_Key",undo and x.old or x.new) end
    -- Do not invoke initGameKeyInfo. The next native update owns reconstruction.
    if #st.changes>0 then p:call("clearCachePadGameKey") end
end
local function verify(st,p,ui,gui)
    local cache=capture(p)
    local hash,total=uiFingerprint(ui)
    assert(hash==st.ui,"UI table changed")
    status.uiEntries=total
    status.actions={}
    status.share=cfg.enabled and cfg.share or false
    status.unchanged={}
    for name,entry in pairs(st.protected) do
        local actual=cache[entry.id]
        assert(actual==entry.physical,"unrelated action changed "..name)
        status.unchanged[name]=actual and keys[actual+1] or "native"
    end
    status.iconMismatches={}
    local tested=0
    for _,x in ipairs(st.checks) do
        assert(cache[x.id]==index[x.button],"input mismatch "..x.name)
        local uv=x.button~="NONE" and icon(gui,x.id) or nil
        local expected=st.icons[x.button]
        status.actions[x.name]={physical=x.button,icon=uv}
        if expected then
            tested=tested+1
            if expected~=uv then status.iconMismatches[#status.iconMismatches+1]=x.name end
        end
    end
    status.iconChecks=tested
    status.changedNames={}
    for _,x in ipairs(st.changes) do status.changedNames[#status.changedNames+1]=x.name end
    status.changed=#st.changes
    status.checked=#st.checks
    return #status.iconMismatches==0
end
local frame,st,halt=0,nil,false
local ready=os.clock()+24
local stableAfter=nil
local retryAfter,attempts=0,0
local candidate,repeats=nil,0
local function weaponType()
    local pm=sdk.get_managed_singleton("app.PlayerManager")
    local master=pm and pm:call("getMasterPlayer")
    local hunter=master and master:call("get_Character")
    local id=hunter and hunter:call("get_WeaponType")
    if type(id)=="number" and id>=0 and id<14 then return id end
end
-- Keep the previous profile during a loading screen or a transient weapon swap.
-- Every previously overridden row is included when returning to the common layout.
local function pollWeapon()
    local ok,id=pcall(weaponType)
    if not ok then status.weaponError=tostring(id) else status.weaponError=nil end
    if not ok or not id then candidate=nil;repeats=0;return end
    if id~=candidate then candidate=id;repeats=1;return end
    repeats=repeats+1
    if repeats<2 or selected==id then return end
    local previous=weapons[selected]
    selected=id
    status.weapon=id
    status.profile=weapons[id] and ("wp%02d"):format(id) or "common"
    if previous~=weapons[id] then st=nil elseif st and st.done then report(status.state) end
end
-- Store only plain configuration across a hot change. A scene transition can
-- invalidate every managed row, so deferred recovery always starts at setup().
local previous,requested,nextRead=nil,nil,0
local refresh=false
local function reject(revision,why)
    status.rejectedRevision=revision
    status.rejection=tostring(why)
    report(status.state,status.rejection)
end
local function pollConfig()
    local now=os.clock()
    if now<nextRead or previous then return end
    nextRead=now+.55
    local ok,c=pcall(json.load_file,file..".json")
    if not ok or type(c)~="table" or type(c.revision)~="string" or c.revision==lastRevision then return end
    lastRevision=c.revision
    local good,new,rows,sets=pcall(parse,c)
    if not good then reject(lastRevision,new);return end
    if cfg and not halt and cfg.edition~=new.edition then reject(lastRevision,"wrong game edition");return end
    status.rejectedRevision,status.rejection=nil,nil
    if cfg and cfg.enabled and not halt then
        previous={cfg=cfg,watched=watched,weapons=weapons,selected=selected}
        for name in pairs(watched) do rows[name]=true end
        if cfg.share then rows.MAP_CHANGE=true end
    end
    -- Keep the new watch set separate: dropped overrides are restored once.
    requested={}
    for name in pairs(new.actions) do requested[name]=true end
    for _,set in pairs(sets) do for name in pairs(set) do requested[name]=true end end
    cfg,watched,weapons=new,rows,sets
    if not next(weapons) then selected=nil;candidate=nil;repeats=0 end
    status.revision,status.edition=new.revision,new.edition
    status.weapon=selected
    status.profile=weapons[selected] and ("wp%02d"):format(selected) or "common"
    st,halt,retryAfter,attempts=nil,false,0,0
    if not cfg.enabled and not previous then report("off") else report("waiting") end
end
local function fail(err)
    local rejected=status.revision
    if previous then
        cfg,weapons,selected=previous.cfg,previous.weapons,previous.selected
        refresh=st~=nil
        if not refresh then watched=previous.watched end
        requested=previous.watched
        previous=nil
        status.revision,status.edition=cfg.revision,cfg.edition
        status.weapon=selected
        status.profile=weapons[selected] and ("wp%02d"):format(selected) or "common"
        status.rejectedRevision,status.rejection=rejected,tostring(err)
        st,retryAfter,attempts=nil,frame+20,0
        report("recovering",tostring(err))
    else
        halt=true;st=nil
        report("error",tostring(err))
    end
end
-- Hold one virtual pad edge until the other normal attack arrives, the
-- button is released, or the window expires. Only the local pad's *copy*
-- is changed, and only inside the native merge call. No action cancellation.
local installed,pending,sprint,radial=false,nil,nil,nil
local function bufferFailure(err)
    pending,sprint=nil,nil
    radial,status.wheelMode,status.wheelMs=nil,"hold",0
    status.holdAttack,status.holdGather,status.holdItem=false,false,false
    status.comboMs,status.diveMs=0,0
    status.bufferError=tostring(err)
    report(status.state,status.note)
end
local function restoreEdge(s)
    if not s.edge then return end
    local k,fields=s.edge,s.fields
    s.edge,s.fields=nil,nil
    local problem
    for name,value in pairs(fields) do
        local ok,why=pcall(k.set_field,k,name,value)
        if not ok then problem=why end
    end
    while s.more and #s.more>0 do
        local part=table.remove(s.more)
        local ok,why=pcall(restoreEdge,part)
        if not ok then problem=why end
    end
    if problem then error(problem) end
end
local function rememberFields(s,k,saved)
    if s.edge then
        s.more=s.more or {}
        s.more[#s.more+1]={edge=s.edge,fields=s.fields}
    end
    s.edge,s.fields=k,saved
end
local function override(s,k,state,analog)
    local trigger=state=="press"
    local on=trigger or state=="hold"
    local fields={_On=on,_OnTrigger=trigger,_OffTrigger=state=="release",
                  _RawOn=on,_Repeat=false,_AnalogValue=on and analog or 0}
    local saved={}
    for name,value in pairs(fields) do
        local old=k:get_field(name)
        assert(type(old)==type(value),"unsupported pad field "..name)
        if old~=value then saved[name]=old end
    end
    rememberFields(s,k,saved)
    for name in pairs(saved) do k:set_field(name,fields[name]) end
    assert(k:call("get_On")==on and k:call("get_OnTrigger")==trigger,"cannot stage pad input")
end
-- A slide starts only after a real, unsealed pad hold. Releases on the
-- two input layers may arrive on different ticks. Keep no managed references.
local commandInstalled,diveDirty,nextDiveReport=false,false,0
-- Optional local A/B recorder. Never retain managed input objects or replay
-- observations. A configuration refresh ends a sample, not the comparison.
local trace={rows={},seq=0,dirty=false,nextWrite=0}
local function traceOn()
    return status.diveTrace and cfg and cfg.enabled and cfg.diveTrace and st and st.done
        and not previous and not halt and not status.bufferError
end
local function traceGuard(fn,...)
    local ok,err=pcall(fn,...)
    if not ok then
        status.diveTrace=false
        status.traceError=tostring(err):sub(1,160)
        trace.dirty=true
    end
end
local function enumValues(name,reverse)
    local values={}
    local t=sdk.find_type_definition(name)
    if t then
        for _,field in ipairs(t:get_fields()) do
            if field:is_literal() then
                local id,key=field:get_data(nil),field:get_name()
                if reverse then values[id]=key else values[key]=id end
            end
        end
    end
    return values
end
local function traceRow(event)
    local now=os.clock()
    trace.seq=trace.seq+1
    local r={seq=trace.seq,event=event,frame=frame,ms=math.floor(now*1000+.5),
        revision=cfg.revision,graceMs=status.diveMs,profile=status.profile}
    local rows=trace.rows
    if #rows>=96 then table.remove(rows,1) end
    rows[#rows+1]=r
    trace.dirty=true
    return r
end
local function traceAction(h,r)
    for _,key in ipairs({"DASH","RUN","DODGE"}) do
        local id=trace.attrs[key]
        if id then
            local ok,v=pcall(h.call,h,"isActionAttrCurrentAction(app.HunterDef.ACTION_ATTR)",id)
            if ok and type(v)=="boolean" then r[key]=v end
        end
    end
    local base=h:call("get_BaseActionController")
    local action=base and base:call("get_CurrentAction")
    if not action then return end
    r.action=action:get_type_definition():get_full_name()
    local ok,id=pcall(action.call,action,"get_ActionGuideID")
    if ok and type(id)=="number" then r.guideId=id end
end
local function masterHunter()
    local pm=sdk.get_managed_singleton("app.PlayerManager")
    local player=pm and pm:call("getMasterPlayer")
    return player and player:call("get_Character")
end
local function nativeDodge(args)
    local h=sdk.to_managed_object(args[2])
    if not h or h~=masterHunter() then return end
    local id=sdk.to_int64(args[3]) & 0xffffffff
    local r=traceRow("nativeDodge")
    r.typeId=id
    r.type=trace.types[id] or trace.types[id-0x100000000] or "unknown"
    if trace.evade and r.ms-trace.evade<=1000 then r.afterEvadeMs=r.ms-trace.evade end
    pcall(traceAction,h,r)
end
local function setupTrace()
    trace.attrs=enumValues("app.HunterDef.ACTION_ATTR",false)
    trace.types=enumValues("app.HunterDef.DODGE_TYPE",true)
    if not trace.native then
        local t=sdk.find_type_definition("app.HunterCharacter")
        local m=t and t:get_method("beginDodgeNoHit")
        local types=m and m:get_param_types()
        if types and types[1] and types[1]:get_full_name()=="app.HunterDef.DODGE_TYPE" then
            sdk.hook(m,function(args)
                if traceOn() then traceGuard(nativeDodge,args) end
            end,function(ret)return ret end)
            trace.native=true
        end
    end
end
local function resetTraceSample()
    trace.down,trace.release,trace.evade,trace.nextSample,trace.last,trace.current,trace.wp=nil,nil,nil,nil,nil,nil,nil
end
local function configureTrace()
    resetTraceSample()
    status.traceError=nil
    status.diveTrace=cfg.enabled and cfg.diveTrace==true and not status.bufferError
    if status.diveTrace then
        trace.attrs,trace.types={},{}
        -- Optional native signals may differ across game versions.
        local ok=pcall(setupTrace)
        local r=traceRow("settings")
        r.nativeAvailable=ok and trace.native==true
        r.attrsAvailable=trace.attrs.DASH~=nil
        r.dash=status.actions.DASH and status.actions.DASH.physical
        r.evade=status.actions.DODGE and status.actions.DODGE.physical
    end
end
local function flushTrace()
    if not trace.dirty or (#trace.rows==1 and not status.traceError) then return end
    local ok,result=pcall(json.dump_file,file..".dive.json",{edition=status.edition,version=status.version,
        error=status.traceError,rows=trace.rows})
    if ok and result~=false then trace.dirty=false end
    trace.nextWrite=os.clock()+.5
end
local function traceKeys(input)
    local ids=st.pad
    local k=input and input._Keys
    if k and k:get_size()>math.max(ids.DASH,ids.DODGE) then return k[ids.DASH],k[ids.DODGE] end
end
local function traceInput(h,v)
    trace.current=nil
    local mgr=sdk.get_managed_singleton("app.GameInputManager")
    local p=mgr and mgr:call("get_PlayerInput")
    if not p or p._SealAll or mgr:call("get_DeviceStyle")==1 then resetTraceSample();return end
    local raw,button=traceKeys(p)
    local k,e=traceKeys(v)
    if not raw or not button or not k or not e then resetTraceSample();return end
    local now=os.clock()
    local wp=h:call("get_WeaponType")
    if trace.last and (now-trace.last>.15 or now<trace.last or wp~=trace.wp) then resetTraceSample() end
    trace.last,trace.wp=now,wp
    local ms=math.floor(now*1000+.5)
    local down=raw:call("get_On")
    local dodge=button:call("get_OnTrigger") or e:call("get_OnTrigger")
    local event
    if down and not trace.down then
        trace.release=nil
        event="dash"
    elseif not down and trace.down then
        trace.release=ms
        event="release"
    elseif not down and k:call("get_OnTrigger") then
        event="virtualOnly"
    end
    trace.down=down
    if dodge then
        event="evade"
        trace.evade,trace.nextSample=ms,1
    elseif trace.nextSample and ms-trace.evade>=({50,150,350,600})[trace.nextSample] then
        event=event or "follow"
        trace.nextSample=trace.nextSample<4 and trace.nextSample+1 or nil
    end
    if not event then return end
    local r=traceRow(event)
    trace.current=r
    if trace.release and ms-trace.release<=1500 then r.afterReleaseMs=ms-trace.release end
    if trace.evade and ms-trace.evade<=1000 then r.afterEvadeMs=ms-trace.evade end
    r.rawDash,r.virtualDash=down,k:call("get_On")
    r.rawEvade,r.virtualEvade=button:call("get_OnTrigger"),e:call("get_OnTrigger")
    r.sealed=raw._IsSealed or button._IsSealed or k._IsSealed or e._IsSealed or false
    r.drawn,r.riding=h:call("get_IsWeaponOn"),h:call("get_IsPorterRiding")
    r.wp=wp
    r.wheel=v._Keys[st.pad.ITEM_SLIDER_OPEN]:call("get_On")
    r.toggle=v._Keys[st.pad.DASH_TOGGLE]:call("get_OnTrigger")
    pcall(traceAction,h,r)
end
local function traceStaged(keys)
    if not trace.current then return end
    local r=trace.current
    r.mergeDash=keys[st.pad.DASH]:call("get_On")
    r.extended=sprint~=nil and sprint.staged==true
end
local function traceCommand(args)
    local r=trace.current
    if not r or r.frame~=frame or r.commandSeen then return end
    local c=sdk.to_managed_object(args[2])
    if not c or c._IsPcOnly or c:call("get_Character")~=masterHunter() then return end
    local m=c:call("get_MergedVirtualInput")
    local k,e=traceKeys(m)
    local v=traceKeys(c:call("get_VirtualInput"))
    r.commandSeen=true
    if m and not m._SealAll and k and e and v then
        r.commandDash,r.commandEvade=k:call("get_On"),e:call("get_OnTrigger")
        r.commandVirtual=v:call("get_On")
        r.commandSealed=k._IsSealed or e._IsSealed or false
        local lag=m._LaggedKeys
        local i=st.pad.DASH
        if lag and lag:get_size()>i and lag[i] then
            local ok,on=pcall(lag[i].call,lag[i],"get_On")
            if ok then r.lagDash=on end
        end
    end
end
local function sprintKeys(c,h,v,keys,ids)
    local dash,dodge,wheel=ids.DASH,ids.DODGE,ids.ITEM_SLIDER_OPEN
    local limit=math.max(dash,dodge,wheel)
    if not keys or keys:get_size()<=limit or h:call("get_IsPorterRiding") then return nil,"riding-or-short-input" end
    local mgr=sdk.get_managed_singleton("app.GameInputManager")
    if not mgr or mgr:call("get_DeviceStyle")==1 then return nil,"non-pad" end
    local p=mgr:call("get_PlayerInput")
    local m=c:call("get_MergedVirtualInput")
    if not p or p._SealAll or p==v or not m or m._SealAll or m==v or m==p then return nil,"sealed-or-shared-input" end
    local raw,merged=p._Keys,m._Keys
    if not raw or not merged or raw:get_size()<=limit or merged:get_size()<=limit then return nil,"missing-keys" end
    local k,r,b=keys[dash],raw[dash],merged[dash]
    if not k or not r or not b or k==r or b==k or b==r or k._IsSealed or r._IsSealed or b._IsSealed then return nil,"dash-unavailable" end
    if not keys[dodge] or keys[dodge]._IsSealed or not raw[dodge] or raw[dodge]._IsSealed or
       not keys[wheel] or not raw[wheel] or keys[wheel]:call("get_On") or raw[wheel]:call("get_On") then return nil,"evade-or-wheel-blocked" end
    return k,r,b,merged
end
local sprintCancel={"ATTACK_00","ATTACK_01","ATTACK_SP","WEAPON_ON","ITEM","DASH_TOGGLE"}
local function carrySprint(c,h,v,keys,ids,storage,q)
    if not q and (not keys or keys:get_size()<=ids.DASH or not keys[ids.DASH] or not keys[ids.DASH]:call("get_On")) then return "no-confirmed-hold" end
    local k,raw=sprintKeys(c,h,v,keys,ids)
    if not k then return raw end
    local now,wp=os.clock(),h:call("get_WeaponType")
    if type(wp)~="number" or wp<0 or wp>=14 then return end
    if q and (q.wp~=wp or q.revision~=cfg.revision or frame-q.frame>2 or now-q.last>.15 or now<q.last) then q=nil end
    local held,physical=k:call("get_On"),raw:call("get_On")
    if held and physical then
        -- A dodge can overlap the last few frames of a real hold.
        sprint={wp=wp,revision=cfg.revision,last=now,frame=frame,analog=k:get_field("_AnalogValue")}
        return
    end
    if not q or k:call("get_OnTrigger") or raw:call("get_OnTrigger") then return "unconfirmed-or-repressed" end
    if not q.start then
        -- Either release edge or both samples going low after a confirmed hold.
        if (held or physical) and not (k:get_field("_OffTrigger") or raw:get_field("_OffTrigger")) then return end
        q.start=now
        status.dive.windows=status.dive.windows+1
        diveDirty=true
    end
    local elapsed=(now-q.start)*1000
    local stop=elapsed+1e-6>=status.diveMs and "expired" or nil
    for _,name in ipairs(sprintCancel) do
        local id=ids[name]
        if id and id<keys:get_size() and keys[id] and keys[id]:call("get_OnTrigger") then stop=name;break end
    end
    if stop then
        if not held and not physical and q.staged then override(storage,k,"release",0) end
        return stop
    end
    -- Evade does not consume the window: the game can evaluate it later.
    override(storage,k,"hold",q.analog)
    q.last,q.frame,q.staged=now,frame,true
    sprint=q
    if keys[ids.DODGE]:call("get_OnTrigger") then
        status.dive.evades=status.dive.evades+1
        status.dive.lastEvadeMs=math.floor(elapsed+.5)
        diveDirty=true
    end
end
-- The virtual input is restored as soon as mergeAndUpdateInput returns.
-- Cover the subsequent local command evaluation too. Never write to raw
-- input or synthesize a press, and restore every field on return.
local function commandSprint(args,storage,q)
    local c=sdk.to_managed_object(args[2])
    if not c or c._IsPcOnly then return end
    local pm=sdk.get_managed_singleton("app.PlayerManager")
    local master=pm and pm:call("getMasterPlayer")
    local h=master and master:call("get_Character")
    if not h or c:call("get_Character")~=h or h:call("get_IsWeaponOn") or h:call("get_WeaponType")~=q.wp then return end
    local v=c:call("get_VirtualInput")
    if not v or v._SealAll then return end
    local k,raw,b,merged=sprintKeys(c,h,v,v._Keys,st.pad)
    if not k or raw:call("get_On") or raw:call("get_OnTrigger") or k:call("get_OnTrigger") or
        not merged[st.pad.ITEM_SLIDER_OPEN] or merged[st.pad.ITEM_SLIDER_OPEN]:call("get_On") then return end
    local d=status.dive
    if not k:call("get_On") then override(storage,k,"hold",q.analog) end
    if not b:call("get_On") then
        override(storage,b,"hold",q.analog)
        d.repaired=d.repaired+1
    end
    d.commands=d.commands+1
    local e=merged[st.pad.DODGE]
    if e and e:call("get_OnTrigger") then d.commandEvades=d.commandEvades+1 end
    diveDirty=true
end
local function beforeCommand(args)
    local q=sprint
    if not q or not q.staged or q.frame~=frame or not st or not st.done or halt or previous or
       not cfg or not cfg.enabled or cfg.revision~=q.revision or status.bufferError then return end
    local now=os.clock()
    if now<q.last or now-q.last>.15 or (now-q.start)*1000>=status.diveMs then return end
    local s=thread.get_hook_storage()
    local ok,err=pcall(commandSprint,args,s,q)
    if not ok then
        local restored,why=pcall(restoreEdge,s)
        bufferFailure(restored and err or why)
    end
end
-- Build once per layout / weapon table rebuild. The input is a snapshot
-- of physical sources, so a simulated output can never trigger another rule.
local routes,held,lastMerge={},nil,nil
-- Optional raw-HID relay. It carries only active, configured controller
-- codes for this edition and revision. A stationary snapshot expires even
-- if the manager was killed mid-press. No disk access inside merge hooks.
local extras,relay,wheelTail
local function pollExtras()
    if not extras then return end
    if relay then
        local ok,x=pcall(json.load_file,file..".paddles.json")
        relay.fresh=false
        local now=os.clock()
        if ok and type(x)=="table" and type(x.seq)=="string" and type(x.down)=="string"
            and #x.down<4096 and x.revision==cfg.revision and x.edition==cfg.edition and x.seq~=relay.seq then
            -- Always consume one baseline before accepting edges, never
            -- treat a stale file left behind by a previous process as input.
            if relay.ready then relay.down,relay.at,relay.fresh=x.down,now,true end
            relay.presses=type(x.presses)=="table" and x.presses or nil
            relay.seq=x.seq
        end
        relay.ready=true
        if not relay.at or now-relay.at>.35 or now<relay.at then relay.down="" end
    end
    for b,g in pairs(extras) do
        local on
        if g.vk then
            local ok,value=pcall(function()return reframework:is_key_down(g.vk)end)
            on=ok and value==true
        else
            on=relay.down:find("|"..b.."|",1,true)~=nil
            -- A short press and release may both land between two ticks.
            -- Preserve at most one pulse, never replay older input.
            local count=relay.presses and relay.presses[b]
            if type(count)=="number" then
                if relay.fresh and g.count and count>g.count then on=true end
                g.count=count
            end
        end
        g.pressed=on and g.down==false
        g.down=on
    end
end
local function compileRoutes()
    extras,relay,wheelTail=nil,nil,nil
    routes,held,lastMerge={},nil,nil
    status.routeCount,status.routeMissing=0,nil
    if not cfg.enabled or not cfg.routes or not next(cfg.routes) then return end
    local available={}
    local function bind(id,key)
        if id==st.pad.MAP_CHANGE and key=="BOTH" and (cfg.style==1 or cfg.style==2 or cfg.style==4) then key="CREATE" end
        if key and key~="NONE" and key~="BOTH" then
            available[key]=available[key] or {}
            table.insert(available[key],id)
        end
    end
    for name,v in pairs(st.protected) do
        if routable[name] and v.physical then bind(v.id,keys[v.physical+1])
        elseif name=="MAP_CHANGE" then bind(v.id,"BOTH") end
    end
    for _,v in ipairs(st.checks) do
        if routable[v.name] or v.name=="MAP_CHANGE" or v.name=="ITEM_SLIDER_OPEN" then bind(v.id,v.button) end
    end
    local function add(set,key,output)
        local group=available[key]
        if not group then return false end
        local ok=false
        for _,id in ipairs(group) do
            if not output or (id~=st.pad.MAP_CHANGE and id~=st.pad.ITEM_SLIDER_OPEN) then
                set[id]=true;ok=true
            end
        end
        return ok
    end
    for i,r in ipairs(cfg.routes) do
        if r.on then
            status.routeCount=status.routeCount+1
            local rule={input={},output={},drop={},phase=r.phase,wp=tonumber(r.scope:sub(3)),order=i,
                rank=#r.input*4+(r.scope=="all" and 0 or 2)+(r.phase=="both" and 0 or 1)}
            local ok=true
            for _,b in ipairs(r.input) do
                if extraCode(b) then
                    extras=extras or {}
                    if not extras[b] then
                        local f=b:match("^F(%d+)$")
                        if not f then relay=relay or {down=""} end
                        extras[b]={external=true,vk=f and (111+tonumber(f))}
                    end
                    available[b]=extras[b]
                    rule.external=true
                end
                if not available[b] then ok=false;break end
                rule.input[#rule.input+1]=available[b]
                if not r.keep then add(rule.drop,b) end
            end
            for _,b in ipairs(r.output) do
                if b:sub(1,1)=="@" then
                    if not add(rule.output,b:sub(2),true) then ok=false end
                else rule.output[st.pad[b]]=true end
            end
            if ok then routes[#routes+1]=rule
            else status.routeMissing=status.routeMissing or {};table.insert(status.routeMissing,i) end
        end
    end
    table.sort(routes,function(a,b)if a.rank==b.rank then return a.order<b.order end return a.rank>b.rank end)
end
local mergeSerial=0
local function routeEdge(c,h,v,s,keys,ids)
    local old,tail=held,wheelTail
    held,wheelTail=nil,nil
    local mgr=sdk.get_managed_singleton("app.GameInputManager")
    if not keys or not mgr or h:call("get_IsPorterRiding") then return end
    local keyboard=mgr:call("get_DeviceStyle")==1
    if keyboard and not extras then return end
    local p=mgr:call("get_PlayerInput")
    local m=c:call("get_MergedVirtualInput")
    if not p or p==v or p._SealAll or not p._Keys or not m or m==v or m._SealAll or not m._Keys then return end
    local raw,merged=p._Keys,m._Keys
    local size=math.min(raw:get_size(),keys:get_size(),merged:get_size())
    local wheel=ids.ITEM_SLIDER_OPEN<size and keys[ids.ITEM_SLIDER_OPEN]
    if not wheel or wheel:call("get_On") then return end
    local now,wp,drawn=os.clock(),h:call("get_WeaponType"),h:call("get_IsWeaponOn")
    if type(wp)~="number" or wp<0 or wp>=14 then return end
    if not lastMerge or now-lastMerge>.15 or (old and (old.wp~=wp or old.drawn~=drawn)) then old,tail=nil,nil end
    if tail and (tail.wp~=wp or tail.drawn~=drawn) then tail=nil end
    lastMerge=now
    local function usable(id)
        if id>=size then return false end
        local k,a,b=keys[id],raw[id],merged[id]
        return k and a and b and not k._IsSealed and not a._IsSealed and not b._IsSealed and a~=k and b~=k
    end
    -- Shared triggers are sampled once per merge. Cache flags only, never live objects.
    mergeSerial=mergeSerial+1
    local function test(r)
        if keyboard and not r.external then return false end
        if r.wp and r.wp~=wp or r.phase~="both" and (r.phase=="drawn")~=drawn then return false end
        local edge=false
        for _,group in ipairs(r.input) do
            if not group.external and group.serial~=mergeSerial then
                group.serial,group.down,group.pressed=mergeSerial,false,false
                for _,id in ipairs(group) do
                    local k=id<size and raw[id]
                    if k and k:call("get_On") and usable(id) and keys[id]:call("get_On") then
                        group.down=true
                        if k:call("get_OnTrigger") then group.pressed=true;break end
                    end
                end
            end
            if not group.down then return false end
            if group.pressed then edge=true end
        end
        if not edge and not (old and old.rule==r) then return false end
        for id in pairs(r.output) do if not usable(id) then return false end end
        return true
    end
    local hit
    for _,r in ipairs(routes) do if test(r) then hit=r;break end end
    -- Do not leak a remaining held trigger as an attack when the other
    -- half of a radial chord is released. A new press is always independent.
    if not hit then
        if old and old.rule.output[ids.ITEM_SLIDER_OPEN] and next(old.rule.drop) then
            tail={wp=wp,drawn=drawn,drop={}}
            for id in pairs(old.rule.drop) do tail.drop[id]=true end
        end
        if tail then
            for id in pairs(tail.drop) do
                if usable(id) and not raw[id]:call("get_OnTrigger") and (raw[id]:call("get_On") or raw[id]._OffTrigger) then
                    override(s,keys[id],"wait",0)
                    if not raw[id]:call("get_On") then tail.drop[id]=nil end
                else tail.drop[id]=nil end
            end
            if next(tail.drop) then wheelTail=tail end
        end
    end
    if not hit and not old and not tail then return end
    local prior=old and old.rule.output
    if prior then
        for id in pairs(prior) do
            if (not hit or not hit.output[id]) and usable(id) and not keys[id]:call("get_On") then
                override(s,keys[id],"release",0)
            end
        end
    end
    if hit then
        for id in pairs(hit.drop) do
            if not hit.output[id] and usable(id) and (not prior or not prior[id] or keys[id]:call("get_On")) then override(s,keys[id],"wait",0) end
        end
        for id in pairs(hit.output) do
            override(s,keys[id],prior and prior[id] and "hold" or "press",1)
        end
        held={rule=hit,wp=wp,drawn=drawn}
    end
    return true
end

-- Only stage the two player actions on the virtual copy for this merge.
-- Keep frame state scalar. Never retain the game's key objects between calls.
local function wheelEdge(c,h,v,keys,ids,s)
    local q=radial
    radial=nil
    local wi,mi=ids.ITEM_SLIDER_OPEN,ids.MAP_CHANGE
    local limit=math.max(wi,mi)
    if not keys or keys:get_size()<=limit then return end
    local w,a=keys[wi],keys[mi]
    if not w or not a or w==a then return end
    if not q and not w:call("get_On") and not w:call("get_OnTrigger") and not w._OffTrigger then return end
    local mgr=sdk.get_managed_singleton("app.GameInputManager")
    if not mgr or mgr:call("get_DeviceStyle")==1 then return end
    local p,m=mgr:call("get_PlayerInput"),c:call("get_MergedVirtualInput")
    if not p or not m or p==v or m==v or m==p or p._SealAll or m._SealAll then return end
    local raw,merged=p._Keys,m._Keys
    if not raw or not merged or raw:get_size()<=limit or merged:get_size()<=limit then return end
    local tapWheel=status.wheelMode=="tapWheel"
    local split=tapWheel or status.wheelMode=="split"
    local physical=status.actions.ITEM_SLIDER_OPEN.physical
    local map=status.actions.MAP_CHANGE and status.actions.MAP_CHANGE.physical or "BOTH"
    local shared=map==physical or (map=="BOTH" and (physical=="CREATE" or physical=="TOUCH"))
    local function usable(id)
        local k,r,b=keys[id],raw[id],merged[id]
        return r and b and r~=k and b~=k and b~=r and not k._IsSealed and not r._IsSealed and not b._IsSealed
    end
    if not usable(wi) then return end
    -- A disabled map action must not prevent a long hold or start a tap.
    -- Give a separate physical map button priority over synthetic map edges.
    local mapReady=split and usable(mi) and (shared or (not a:call("get_On") and not a._OffTrigger))
    local now,wp,ride=os.clock(),h:call("get_WeaponType"),h:call("get_IsPorterRiding")
    if type(wp)~="number" or wp<0 or wp>=14 then return end
    if q and (wp~=q.wp or ride~=q.ride or frame-q.frame>2 or now<q.last or now-q.last>.15) then q=nil end
    local down=raw[wi]:call("get_On")
    local fresh=down and w:call("get_OnTrigger") and raw[wi]:call("get_OnTrigger")
    local function stage(state,button,action)
        if state then
            q.state,q.frame,q.last,q.down=state,frame,now,down
            radial=q
        end
        override(s,w,button,1)
        if mapReady and (action or shared) then override(s,a,action or "wait",1) end
        return true
    end
    if q and q.state=="mapUp" then
        if not fresh then return stage(nil,"wait","release") end
        q=nil
    end
    if not q then
        if not fresh then return stage(nil,"wait") end
        q={start=now,wp=wp,ride=ride}
        if not split then return stage("open","press") end
        return stage("delay","wait")
    end
    if tapWheel then
        -- Decide on release, so a hold for the map never flashes the wheel.
        -- A second press closes the wheel before timing a possible map hold.
        if q.state=="open" then
            if not fresh then return stage("open","hold") end
            q.start=now
            return stage("closing","release")
        end
        if (now-q.start)*1000+1e-6>=status.wheelMs then
            if not mapReady then return stage(nil,"wait") end
            return stage("mapUp","wait","press")
        end
        if down then return stage(q.state,"wait") end
        if q.state=="closing" then return stage(nil,"wait") end
        return stage("open","press")
    end
    if not split then
        if q.state=="closing" then return stage(down and "closing" or nil,"wait") end
        if fresh and not q.down then return stage("closing","release") end
        return stage("open","hold")
    end
    if q.state=="delay" then
        if (now-q.start)*1000+1e-6>=status.wheelMs then return stage("open","press") end
        if down then return stage("delay","wait") end
        if not mapReady then return stage(nil,"wait") end
        return stage("mapUp","wait","press")
    end
    if not down then return stage(nil,"release") end
    return stage("open","hold")
end
-- Optional attack-pair recorder. Each sample starts on an observed raw pad
-- edge, never on a buffered or mapped output. All saved state is scalar data.
local pairsLog={rows={},guards={},seq=0,nextWrite=0}
local function finishPair(why)
    local r=pairsLog.trial
    if r then
        r.ended=why
        pairsLog.dirty=true
    end
    pairsLog.trial,pairsLog.step=nil,nil
    if why~="complete" and why~="nextInput" and why~="sheathed" then pairsLog.guard,pairsLog.guardStep=nil,nil end
end
local function guardPair(fn,...)
    local ok,err=pcall(fn,...)
    if not ok then
        finishPair("error")
        status.comboTrace=false
        status.comboTraceError=tostring(err):sub(1,160)
        pairsLog.dirty=true
    end
end
local function flushPairs()
    if not pairsLog.dirty then return end
    pairsLog.nextWrite=os.clock()+.7
    local ok,result=pcall(json.dump_file,file..".combo.json",{edition=status.edition,version=status.version,
        error=status.comboTraceError,rows=pairsLog.rows,guideError=pairsLog.guideError,guideKeys=pairsLog.guardKeys,guides=pairsLog.guards})
    if ok and result~=false then pairsLog.dirty=false end
end
local function pairState(input)
    local keys=input and input._Keys
    local a,b=st.pad.ATTACK_00,st.pad.ATTACK_01
    if not keys or input._SealAll or keys:get_size()<=math.max(a,b) then return end
    local function bit(k)
        if not k or k._IsSealed then return "?" end
        return k:call("get_OnTrigger") and "T" or k:call("get_On") and "H" or k._OffTrigger and "R" or "."
    end
    return bit(keys[a])..bit(keys[b])
end
local function pairAction(h,r,dt)
    local base=h:call("get_BaseActionController")
    local act=base and base:call("get_CurrentAction")
    if not act then return end
    local name=act:get_type_definition():get_full_name()
    local prior=r.actions[#r.actions]
    if not name or (prior and prior.name==name) or #r.actions>=12 then return end
    local row={at=dt,name=name}
    local ok,id=pcall(act.call,act,"get_ActionGuideID")
    if ok and type(id)=="number" then row.guideId=id end
    r.actions[#r.actions+1]=row
    pairsLog.dirty=true
end
-- Ascendance: observe training follow-ups on every weapon. A guide
-- legend and the command accepted by the game can differ.
-- No replacement of input, icons, guide parameters or commands here.
local guardNames={"ATTACK_SP","ATTACK_00","ATTACK_01","ATTACK_SP_B","BOOST_TRIGGER","DASH","BOOST_WEAPON_OFF","BOOST_WEAPON_OFF_DASH","AIM",
    "BOOST_ONOFF_L","BOOST_ONOFF_R","DASH_TOGGLE","WEAPON_OFF","WEAPON_ON","DODGE","ITEM"}
local function guardBits(input)
    local a=input and not input._SealAll and input._Keys
    if not a then return end
    local bits={}
    for i,name in ipairs(guardNames) do
        local id=st.pad[name]
        local k=id and id<a:get_size() and a[id]
        bits[i]=(not k or k._IsSealed) and "?" or k:call("get_OnTrigger") and "T" or k:call("get_On") and "H" or "."
    end
    return table.concat(bits)
end
local function readGuideEntry(v,msg)
    local function nums(a)
        local t={}
        if a and a.get_size then
            for j=0,math.min(4,a:get_size()-1) do
                local n=a[j]
                if type(n)~="number" then n=n:get_field("value__") end
                if type(n)=="number" then t[#t+1]=n end
            end
        end
        return t
    end
    local x={id=v.ActionGuideID,kind=v.ParamType,pad=nums(v.PadKeys),mode=v.MultiInputType,
        how=nums(v.PadKeyInputTypes),stick=v.LStickType,rightStick=v.RStickType,
        extra=v.ExPadKey,extraHow=v.ExPadKeyInputType,masked=v.IsForceMask,isBoost=v.IsBoost,view=v.ViewType}
    if msg and v.ActionName then
        local ok,title=pcall(msg.call,msg,nil,v.ActionName)
        if ok and type(title)=="string" then x.title=title end
    end
    return x
end
local function guardGuide(g,row)
    local p=g:call("get_CurrentActionGuideParam")
    if p and p.WeaponType~=row.wp then row.guideMismatch=true;return end
    local msg=sdk.find_type_definition("via.gui.message")
    msg=msg and msg.get_method and msg:get_method("get(System.Guid)")
    -- Ascendance exposes a separate boost view in addition to regular transitions.
    -- Its extra pad key and stick conditions matter when comparing two legends.
    local ok=pcall(function()
        local v=g:call("get_CurrentActionGuideBoostParam")
        if v then
            row.boost=readGuideEntry(v,msg)
            row.boost.simple=v.IsSimpleControl
        end
    end)
    if not ok then row.boostUnavailable=true end
    for _,k in ipairs({"IsPlEnableBoost","IsPlEnableBoostAction","IsPlEnableTriggerBoost","IsPlayerAim"}) do
        local read,value=pcall(g.call,g,"get_"..k)
        if read and type(value)=="boolean" then row[k]=value end
    end
    if not p then return end
    row.guideId=p.ActionGuideID
    local list=p.TransitionActionParams
    if not list or not list.get_size then return end
    row.transitions={}
    for j=0,math.min(31,list:get_size()-1) do
        local v=list[j]
        if v then row.transitions[#row.transitions+1]=readGuideEntry(v,msg) end
    end
end
local function boostFlags(h,s)
    if not pairsLog.attr then pairsLog.attr=enumValues("app.HunterDef.CONTINUE_FLAG",false) end
    local flags={}
    for _,key in ipairs({"ACTION","TRIGGER","ON","GUARD"}) do
        local id=pairsLog.attr["BOOST_"..key.."_INPUT_REQUESTED"]
        if id then
            local ok,on=pcall(h.call,h,"checkHunterContinueFlag(app.HunterDef.CONTINUE_FLAG)",id)
            if ok and type(on)=="boolean" then flags[#flags+1]=on and "1" or "0" else flags[#flags+1]="?" end
        else flags[#flags+1]="?" end
    end
    s.requests=table.concat(flags)
    local handling=h:call("get_WeaponHandling")
    if handling then
        local ok,b=pcall(handling.call,handling,"get_IsTriggerBoostSuccess_BaseAct")
        if ok and type(b)=="boolean" then s.triggerSuccess=b end
    end
end
local function observeGuard(h,input,v,now,wp)
    local raw=guardBits(input)
    if not raw then pairsLog.guard=nil;return end
    local r=pairsLog.guard
    if r and (wp~=r.wp or now<r.ms or now-r.ms>900 or now-r.last>150 or frame-r.frame>2) then r=nil;pairsLog.guard=nil end
    local press=raw:find("T")
    if press then
        local gm=sdk.get_managed_singleton("app.GUIManager")
        local found,g=pcall(function()return gm and gm:call("get_ActionGuide") end)
        if not found or not g or g._IsTrainingArea~=true then pairsLog.guard=nil;return end
        local rows=pairsLog.guards
        if #rows>=56 then table.remove(rows,1) end
        r={wp=wp,drawn=h:call("get_IsWeaponOn"),revision=cfg.revision,ms=now,profile=status.profile,bufferMs=status.comboMs,bindings={},actions={},samples={}}
        for _,name in ipairs(guardNames) do
            local a=status.actions[name]
            r.bindings[name]=a and a.physical or status.unchanged[name]
        end
        local ok=pcall(guardGuide,g,r)
        if not ok then r.guideUnavailable=true end
        rows[#rows+1]=r
        pairsLog.guard=r
        pairsLog.dirty=true
    end
    if not r then return end
    r.last,r.frame=now,frame
    local dt=now-r.ms
    pcall(pairAction,h,r,dt)
    if dt<=350 and #r.samples<32 then
        pairsLog.guardStep={frame=frame,at=dt,raw=raw,virtual=guardBits(v)}
        pcall(boostFlags,h,pairsLog.guardStep)
    end
end
local function guardOutput(args)
    local s,r=pairsLog.guardStep,pairsLog.guard
    if not s or not r or s.frame~=frame then return end
    local c=sdk.to_managed_object(args[2])
    s.sent=guardBits(c:call("get_VirtualInput"))
    local prev=r.samples[#r.samples]
    if not prev or prev.raw~=s.raw or prev.sent~=s.sent or prev.requests~=s.requests or prev.triggerSuccess~=s.triggerSuccess or s.at-prev.at>=30 then
        r.samples[#r.samples+1]=s
        pairsLog.dirty=true
    end
end
local function guardCommand(args)
    local s,r=pairsLog.guardStep,pairsLog.guard
    if not s or not r or s.frame~=frame or s.command then return end
    local c=sdk.to_managed_object(args[2])
    if not c or c._IsPcOnly or c:call("get_Character")~=masterHunter() then return end
    s.command=guardBits(c:call("get_MergedVirtualInput"))
    local prev=r.samples[#r.samples]
    if prev~=s and (not prev or prev.command~=s.command) then r.samples[#r.samples+1]=s end
    pairsLog.dirty=true
end
local function observePair(h,v)
    local mgr=sdk.get_managed_singleton("app.GameInputManager")
    local wheel=v._Keys and v._Keys:get_size()>st.pad.ITEM_SLIDER_OPEN and v._Keys[st.pad.ITEM_SLIDER_OPEN]
    if not mgr or mgr:call("get_DeviceStyle")==1
        or h:call("get_IsPorterRiding") or not wheel or wheel:call("get_On") then
        return finishPair("context")
    end
    local input=mgr:call("get_PlayerInput")
    local raw=pairState(input)
    local virtual=pairState(v)
    if not raw or not virtual or raw:find("?") or virtual:find("?") then return finishPair("sealed") end
    local now=math.floor(os.clock()*1000+.5)
    local wp=h:call("get_WeaponType")
    if status.edition=="Ascendance" and type(wp)=="number" and wp>=0 and wp<14 then
        pairsLog.guardKeys=guardNames
        local ok,err=pcall(observeGuard,h,input,v,now,wp)
        if not ok then
            pairsLog.guard,pairsLog.guardStep=nil,nil
            if not pairsLog.guideError then pairsLog.guideError=tostring(err):sub(1,160);pairsLog.dirty=true end
        end
    end
    if not h:call("get_IsWeaponOn") then return finishPair("sheathed") end
    local r=pairsLog.trial
    if r and (r.wp~=wp or now<r.lastMs or now-r.lastMs>150 or frame-r.lastFrame>2) then
        finishPair("interrupted");r=nil
    end
    if r then
        pcall(pairAction,h,r,now-r.ms)
        if now-r.ms>=850 then finishPair("complete");r=nil end
    end
    local press=raw:find("T")
    if press then
        if r and not r.gapMs and press~=r.first and raw~="TT" and now-r.ms<=200 then
            r.gapMs=now-r.ms
            r.firstStillDown=raw:sub(r.first,r.first)=="H"
        else
            if r then finishPair("nextInput") end
            local rows=pairsLog.rows
            if #rows>=48 then table.remove(rows,1) end
            pairsLog.seq=pairsLog.seq+1
            r={seq=pairsLog.seq,revision=cfg.revision,ms=now,wp=wp,frame=frame,bufferMs=status.comboMs,
                first=press,gapMs=raw=="TT" and 0 or nil,actions={},samples={},
                key1=status.actions.ATTACK_00.physical,key2=status.actions.ATTACK_01.physical}
            rows[#rows+1]=r
            pairsLog.trial=r
            pcall(pairAction,h,r,0)
        end
        pairsLog.dirty=true
    end
    if not r then return end
    r.lastMs,r.lastFrame=now,frame
    local dt=now-r.ms
    local first=raw:sub(r.first,r.first)
    if not r.releasedMs and (first=="R" or first==".") then r.releasedMs=dt;pairsLog.dirty=true end
    if dt<=330 then
        pairsLog.step={at=dt,frame=frame,raw=raw,virtual=virtual}
    end
end
local function pairOutput(args)
    local s,r=pairsLog.step,pairsLog.trial
    local c=sdk.to_managed_object(args[2])
    s.sent=pairState(c:call("get_VirtualInput"))
    if not s.sent then return end
    if s.sent:sub(r.first,r.first)=="T" and not r.waitMs then r.waitMs=s.at end
    if s.sent=="TT" then r.sentTogether=true end
    local prev=r.samples[#r.samples]
    if #r.samples<20 and (not prev or s.raw~=prev.raw or s.sent~=prev.sent or s.sent:find("T")
        or (s.at<=220 and s.at-prev.at>=22)) then
        r.samples[#r.samples+1]=s
        pairsLog.dirty=true
    end
end
-- Native lag parameters and worker timers are observations, not proof that a
-- particular attack used that timer. Never write them, even during A/B tests.
local function lagSnapshot(k)
    if not k then return end
    local lag={}
    local function read(name)
        local ok,v=pcall(k.call,k,name)
        if ok and type(v)=="number" then return v end
    end
    local seconds=read("get_LagTime")
    if seconds then lag.ms=math.floor(seconds*1000+.5) end
    lag.frames=read("get_LagFrame")
    lag.rawIndex=read("get_LastRawTriggerIndex")
    local ok,workers=pcall(k.call,k,"get_LagWorker")
    if ok and workers then
        local values={}
        for i=0,math.min(3,workers:get_size()-1) do
            local timer=workers[i] and workers[i]._LagTimer
            if type(timer)=="number" then values[i+1]=timer else values[i+1]=false end
        end
        lag.workers=values
    end
    return lag
end
local function pairCommand(args)
    local s,r=pairsLog.step,pairsLog.trial
    if not r or not s or s.frame~=frame or s.command then return end
    local c=sdk.to_managed_object(args[2])
    if not c or c._IsPcOnly or c:call("get_Character")~=masterHunter() then return end
    local m=c:call("get_MergedVirtualInput")
    s.command=pairState(m)
    if not s.command then return end
    s.commandAt=math.floor(os.clock()*1000+.5)-r.ms
    if s.command:sub(r.first,r.first)=="T" and not r.commandMs then r.commandMs=s.commandAt end
    if s.command=="TT" then r.commandTogether=true end
    if r.samples[#r.samples]~=s then
        if not s.command:find("T") or #r.samples>=20 then return end
        r.samples[#r.samples+1]=s
    end
    pairsLog.dirty=true
    local lag=m._LaggedKeys
    if not lag or lag:get_size()<=math.max(st.pad.ATTACK_00,st.pad.ATTACK_01) then return end
    for i,id in ipairs({st.pad.ATTACK_00,st.pad.ATTACK_01}) do
        local ok,info=pcall(lagSnapshot,lag[id])
        if ok then s["lag"..i]=info end
    end
end
-- A first attack can lose its trigger between merge and command evaluation.
-- Only finish a pair we staged this frame, with both physical inputs still
-- held and the *other* new edge present in the merged command as well.
local stagedPair
local function specialHeld(keys,ids)
    for _,name in ipairs({"ATTACK_SP","ATTACK_SP_B"}) do
        local id=ids[name]
        local k=id and id<keys:get_size() and keys[id]
        if k and not k._IsSealed and (k:call("get_On") or k:call("get_OnTrigger")) then return true end
    end
    return false
end
local function confirmPair(args,storage)
    local q=stagedPair
    if not q then return end
    local now=os.clock()
    if q.frame~=frame or now<q.last or now-q.last>.05 or not st or not st.done or halt or previous or not cfg
        or not cfg.enabled or status.comboMs<=0 or cfg.revision~=q.revision or status.bufferError then
        stagedPair=nil;return
    end
    local c=sdk.to_managed_object(args[2])
    if not c or c._IsPcOnly then return end
    local h=masterHunter()
    if not h or c:call("get_Character")~=h then return end
    stagedPair=nil
    if h:call("get_WeaponType")~=q.wp or not h:call("get_IsWeaponOn") or h:call("get_IsPorterRiding") then return end
    local mgr=sdk.get_managed_singleton("app.GameInputManager")
    if not mgr or mgr:call("get_DeviceStyle")==1 then return end
    local p,v,m=mgr:call("get_PlayerInput"),c:call("get_VirtualInput"),c:call("get_MergedVirtualInput")
    if not p or not v or not m or p==m or p==v or v==m then return end
    local ids=st.pad
    local a,b=q.id,q.other
    for _,layer in ipairs({p,v,m}) do
        local keys=layer._Keys
        if layer._SealAll or not keys or keys:get_size()<=math.max(a,b,ids.ITEM_SLIDER_OPEN) or specialHeld(keys,ids) then return end
        local wheel=keys[ids.ITEM_SLIDER_OPEN]
        if not wheel or wheel:call("get_On") or not keys[a] or not keys[b] or keys[a]._IsSealed or keys[b]._IsSealed then return end
    end
    local k=m._Keys[a]
    if k==m._Keys[b] or k==p._Keys[a] or k==p._Keys[b] or k==v._Keys[a] or k==v._Keys[b] then return end
    if not p._Keys[a]:call("get_On") or not p._Keys[b]:call("get_OnTrigger") or not p._Keys[b]:call("get_On")
        or not v._Keys[a]:call("get_On") or not m._Keys[b]:call("get_OnTrigger")
        or k:call("get_OnTrigger") or k._OffTrigger then return end
    local sample=status.comboTrace and pairsLog.step
    if sample and sample.frame==frame then sample.beforeRepair=pairState(m) end
    override(storage,k,"press",q.analog)
    if sample and sample.frame==frame then sample.repaired=true end
end
local function beforePairCommand(args)
    if not stagedPair then return end
    local s=thread.get_hook_storage()
    local ok,err=pcall(confirmPair,args,s)
    if not ok then
        stagedPair=nil
        local restored,why=pcall(restoreEdge,s)
        bufferFailure(restored and err or why)
    end
end
-- Tap and hold are mutually exclusive. The game's own stick / hunter
-- context chooses between DODGE and SIT, just as on the stock shared key.
local dashState
local function splitDash(c,h,v,keys,ids,s,q)
    local mgr=sdk.get_managed_singleton("app.GameInputManager")
    if not mgr or mgr:call("get_DeviceStyle")==1 or h:call("get_IsPorterRiding") then return end
    local p,m=mgr:call("get_PlayerInput"),c:call("get_MergedVirtualInput")
    if not p or not m or p==v or m==v or m==p or p._SealAll or m._SealAll then return end
    local raw,merged=p._Keys,m._Keys
    if not keys or not raw or not merged or math.min(keys:get_size(),raw:get_size(),merged:get_size())<=ids.ITEM_SLIDER_OPEN then return end
    local wheel=keys[ids.ITEM_SLIDER_OPEN]
    if not wheel then return end
    local inWheel=wheel:call("get_On")
    if inWheel and not (bar.active() and bar.plan.freeDash) then return end
    local function ready(i)
        local k,r,b=keys[i],raw[i],merged[i]
        if k and r and b and k~=r and k~=b and r~=b and not k._IsSealed and not r._IsSealed and not b._IsSealed then return k end
    end
    local dash,dodge=ready(ids.DASH),ready(ids.DODGE)
    local sit=status.actions.SIT.physical==status.actions.DASH.physical and ready(ids.SIT)
    if not dash or not dodge or dash==dodge then return end
    local now,wp,drawn=os.clock(),h:call("get_WeaponType"),h:call("get_IsWeaponOn")
    if q and (now<q.last or now-q.last>.15 or frame-q.frame>2 or wp~=q.wp or drawn~=q.drawn) then q=nil end
    local down=raw[ids.DASH]:call("get_On") and dash:call("get_On")
    local fresh=down and dash:call("get_OnTrigger") and raw[ids.DASH]:call("get_OnTrigger")
    local function stage(run,tap)
        override(s,dash,run,1)
        override(s,dodge,tap,1)
        if sit then override(s,sit,tap,1) end
    end
    if fresh then q={start=now,wp=wp,drawn=drawn} end
    if not q or q.tap then
        -- After a menu, paused frame or route, never inherit a half-press.
        if down or dash._OffTrigger or dodge._OffTrigger or q then stage("wait",q and "release" or "wait") end
        return
    end
    q.wheel=q.wheel or inWheel
    q.last,q.frame=now,frame
    local elapsed=(now-q.start)*1000+1e-6
    if down then
        local run=elapsed>=status.dashMs
        stage(run and (q.run and "hold" or "press") or "wait","wait")
        q.run=run
        dashState=q
    elseif q.run then stage("release","wait")
    elseif not q.wheel and elapsed<status.dashMs and (raw[ids.DASH]._OffTrigger or raw[ids.DODGE]._OffTrigger) then
        stage("wait","press")
        q.tap=true;dashState=q
    else stage("wait","wait") end
end
local function bufferEdge(args,storage)
    local c=sdk.to_managed_object(args[2])
    if not c or c._IsPcOnly then return end
    local pm=sdk.get_managed_singleton("app.PlayerManager")
    local master=pm and pm:call("getMasterPlayer")
    local h=master and master:call("get_Character")
    if not h then
        radial,dashState=nil,nil
        if status.comboTrace then finishPair("noHunter") end
        return
    end
    if c:call("get_Character")~=h then return end
    if status.comboTrace then pairsLog.step,pairsLog.guardStep=nil,nil end
    local q,run,split=pending,sprint,dashState
    dashState=nil
    pending,sprint,stagedPair=nil,nil,nil
    local v=c:call("get_VirtualInput")
    if not v or v._SealAll then
        held,radial,wheelTail=nil,nil,nil
        if status.diveTrace then resetTraceSample() end
        if status.comboTrace then finishPair("sealed") end
        return
    end
    if traceOn() then traceGuard(traceInput,h,v) end
    local keys,ids=v._Keys,st.pad
    if status.wheelMode~="hold" and wheelEdge(c,h,v,keys,ids,storage) then
        if status.dashMs>0 and bar.active() and bar.plan.freeDash then splitDash(c,h,v,keys,ids,storage,split) end
        if status.comboTrace then finishPair("wheel") end
        if trace.current then trace.current.wheel=true end
        held,wheelTail=nil,nil;return
    end
    if #routes>0 and routeEdge(c,h,v,storage,keys,ids) then
        if status.dashMs>0 and bar.active() and bar.plan.freeDash and keys[ids.ITEM_SLIDER_OPEN]:call("get_On") then
            splitDash(c,h,v,keys,ids,storage,split)
        end
        if status.comboTrace then finishPair("mapping") end
        return
    end
    if status.comboTrace then
        guardPair(observePair,h,v)
        storage.pairOutput=pairsLog.step~=nil or pairsLog.guardStep~=nil
    end
    if status.dashMs>0 then splitDash(c,h,v,keys,ids,storage,split) end
    if status.dashMs==0 and status.diveMs>0 and not h:call("get_IsWeaponOn") then
        local reason=carrySprint(c,h,v,keys,ids,storage,run)
        if traceOn() then
            if trace.current then trace.current.stop=reason end
            traceGuard(traceStaged,keys)
        end
        return
    end
    if traceOn() then traceGuard(traceStaged,keys) end
    if status.comboMs<=0 then return end
    local a,b=ids.ATTACK_00,ids.ATTACK_01
    if not keys or keys:get_size()<=math.max(a,b,ids.ITEM_SLIDER_OPEN) then return end
    local first,second=keys[a],keys[b]
    if not first or not second or first._IsSealed or second._IsSealed then return end
    local ta,tb=first:call("get_OnTrigger"),second:call("get_OnTrigger")
    if not q and ta==tb then return end
    if keys[ids.ITEM_SLIDER_OPEN]:call("get_On") then return end
    if not h:call("get_IsWeaponOn") or h:call("get_IsPorterRiding") then return end
    local mgr=sdk.get_managed_singleton("app.GameInputManager")
    if not mgr or mgr:call("get_DeviceStyle")==1 then return end
    local p=mgr:call("get_PlayerInput")
    if not p or p._SealAll or p==v or not p._Keys or p._Keys:get_size()<=math.max(a,b) then return end
    local merged=c:call("get_MergedVirtualInput")
    if not merged or merged._SealAll or merged==v then return end
    local now,wp=os.clock(),h:call("get_WeaponType")
    -- Keep only scalars between frames. Never replay input across pauses,
    -- profile changes, equipment changes or a lost/replaced input context.
    if q and (q.wp~=wp or q.revision~=cfg.revision or frame-q.frame>2 or now<q.last or now-q.last>.15) then q=nil end
    -- Guard/special follow-ups use the same face buttons. No extra wait
    -- for an attack already modified by a held special or focus strike.
    local special=specialHeld(keys,ids) or specialHeld(p._Keys,ids)
    if not q and (special or ta==tb or (ta and second or first):call("get_On")) then return end
    local id=q and q.id or (ta and a or b)
    local k,raw=keys[id],p._Keys[id]
    if not raw or raw._IsSealed or k==raw or not merged._Keys or merged._Keys:get_size()<=id or merged._Keys[id]==k then return end
    if q and q.release then
        if not k:call("get_On") and not k:call("get_OnTrigger") then override(storage,k,"release",0) end
        return
    end
    if not q then
        if not raw:call("get_OnTrigger") then return end
        q={id=id,wp=wp,revision=cfg.revision,start=now,analog=k:get_field("_AnalogValue")}
    end
    local pair=(id==a and tb) or (id==b and ta)
    local held=k:call("get_On")
    local other=id==a and b or a
    local secondRaw=p._Keys[other]
    local age=(now-q.start)*1000
    q.frame,q.last=frame,now
    -- Use the same sub-microsecond tolerance as the sprint and wheel timers.
    if pair or special or not held or age+1e-6>=status.comboMs then
        override(storage,k,"press",q.analog)
        if pair and not special and age<=status.comboMs+1e-6 and held and raw:call("get_On")
            and secondRaw and not secondRaw._IsSealed and secondRaw:call("get_OnTrigger") then
            q.other=other
            stagedPair=q
        end
        -- A tap shorter than the window still gets one down and one up.
        if not held then q.release=true;pending=q end
    else
        override(storage,k,"wait",0)
        pending=q
    end
end
local function beforeMerge(args)
    if not st or not st.done or halt or previous or not cfg or not cfg.enabled or status.bufferError or (status.dashMs==0 and status.comboMs<=0 and status.diveMs<=0 and #routes==0 and status.wheelMode=="hold" and not status.diveTrace and not status.comboTrace) then pending,sprint,held,radial,dashState=nil,nil,nil,nil,nil;return end
    local s=thread.get_hook_storage()
    local ok,err=pcall(bufferEdge,args,s)
    if s.pairOutput then
        s.pairOutput=nil
        if ok and pairsLog.step then guardPair(pairOutput,args) end
        if ok and pairsLog.guardStep then guardPair(guardOutput,args) end
    end
    if not ok then
        local restored,why=pcall(restoreEdge,s)
        bufferFailure(restored and err or why)
    end
end
local function afterMerge(ret)
    local s=thread.get_hook_storage()
    if s.edge then
        local ok,err=pcall(restoreEdge,s)
        if not ok then bufferFailure(err) end
    end
    return ret
end
-- Retry held actions only during local command evaluation. Never queue a
-- press across calls or alter raw bindings, release flags or charge values.
local function heldCommands(args,s)
    local c=sdk.to_managed_object(args[2])
    if not c or c._IsPcOnly then return end
    local h=masterHunter()
    if not h or c:call("get_Character")~=h or h:call("get_IsPorterRiding") then return end
    local drawn=h:call("get_IsWeaponOn")
    if drawn and (not status.holdAttack or pending) then return end
    if not drawn and not (status.holdGather or status.holdItem) then return end
    local m,v=c:call("get_MergedVirtualInput"),c:call("get_VirtualInput")
    local mgr=sdk.get_managed_singleton("app.GameInputManager")
    local p=mgr and mgr:call("get_PlayerInput")
    if not m or not v or not p or m==v or m==p or p==v then return end
    local ids=st.pad
    for _,layer in ipairs({m,v,p}) do
        local keys=layer._Keys
        if layer._SealAll or not keys or keys:get_size()<=ids.ITEM then return end
        local wheel=keys[ids.ITEM_SLIDER_OPEN]
        if not wheel or wheel:call("get_On") or wheel:call("get_OnTrigger") then return end
    end
    local function retry(id)
        local k=m._Keys[id]
        if not k or k._IsSealed or k==v._Keys[id] or k==p._Keys[id] or k._OffTrigger
            or not k:call("get_On") or k:call("get_OnTrigger") then return end
        local old=k:get_field("_OnTrigger")
        assert(type(old)=="boolean","unsupported trigger")
        if old then return end
        rememberFields(s,k,{_OnTrigger=old})
        k:set_field("_OnTrigger",true)
        assert(k:call("get_OnTrigger"),"cannot stage held input")
    end
    if drawn then
        if not specialHeld(m._Keys,ids) then
            retry(ids.ATTACK_00)
            retry(ids.ATTACK_01)
        end
    else
        if status.holdGather then retry(ids.POP) end
        if status.holdItem then retry(ids.ITEM) end
    end
end
local function beforeHeld(args)
    if not (status.holdAttack or status.holdItem or status.holdGather) or not st or not st.done
        or halt or previous or not cfg or not cfg.enabled or status.bufferError then return end
    local s=thread.get_hook_storage()
    local ok,err=pcall(heldCommands,args,s)
    if not ok then
        local restored,why=pcall(restoreEdge,s)
        bufferFailure(restored and err or why)
    end
end
-- The HUD dispatches item steps to two dedicated slots. In Wilds, slot
-- 0 is ITEM_LEFT and slot 1 is ITEM_RIGHT. The physical button is also
-- used by CANCEL, and by a separate DIRECT action outside the wheel.
-- Do not write, clone, rebuild or clear the shared UI definition/cache.
function bar.active()
    return bar.plan and st and st.done and not previous and cfg.enabled and not halt and not status.barError
end
function bar.input()
    local gui=sdk.get_managed_singleton("app.GUIManager")
    if not gui or not gui:call("isSliderOpenMode") then return end
    local m=sdk.get_managed_singleton("app.GameInputManager")
    if not m or m:call("get_DeviceStyle")~=2 then return end
    local ui=m:call("get_UIInput")
    if not ui or ui._SealAll or not ui._GameKeyInfoArray or not ui._Keys then return end
    return ui
end
function bar.fault(err)
    status.barError=tostring(err):sub(1,180)
    status.itemBar=nil
    bar.reportPending=true
end
function bar.block(slot)
    local id=bar.plan.block[slot]
    if not id then return false end
    local ui=bar.input()
    if not ui or ui._Keys:get_size()<=id then return false end
    local key=ui._Keys[id]
    return key and (key:call("get_On") or key:call("get_OnTrigger") or key:call("get_Success"))
end
function bar.beforeItem(args)
    if not bar.active() then return end
    local ok,skip=pcall(bar.block,sdk.to_int64(args[3])&0xffffffff)
    if not ok then bar.fault(skip)
    elseif skip then return sdk.PreHookResult.SKIP_ORIGINAL end
end
-- Resolve source buttons from the current pad cache. Only use unambiguous
-- single-button rows. Never observe a previously remapped result as input.
function bar.sources(ui,plan)
    local cache=capture(ui)
    local lookup={}
    for id=0,ui._Keys:get_size()-1 do
        local key=cache[id]
        if key and key>=0 and not plan.reserved[id] and not lookup[key] then lookup[key]=id end
    end
    for _,binding in ipairs(plan.steps) do
        if binding.key then
            binding.src=assert(lookup[binding.key],"missing radial source")
        end
    end
end
-- The game's own UI input update produces new per-action success flags
-- every frame. Only redirect the current pulse. No synthetic game commands,
-- player input, keyboard rows, cached objects or held-button fields.
function bar.pulses()
    local plan=bar.plan
    local ui=bar.input()
    if not ui then plan.open=false;return end
    if not plan.open or frame>=plan.refresh then
        bar.sources(ui,plan);plan.open=true;plan.refresh=frame+90
    end
    local keys=ui._Keys
    for _,binding in ipairs(plan.steps) do
        local dest=keys[binding.id]
        local source=binding.src and keys[binding.src]
        if not dest or dest._IsSealed or binding.src and (not source or source==dest) then return end
        local want=false
        if source and not source._IsSealed then
            if binding.hold then want=source:call("get_On")
            else want=source:call("get_OnTrigger") or binding.repeatable and source:call("get_Repeat") or false end
        end
        binding.value=want
    end
    for _,binding in ipairs(plan.steps) do
        local key=keys[binding.id]
        if key:call("get_Success")~=binding.value then key:call("set_Success",binding.value) end
    end
end
function bar.afterInput(ret)
    if bar.active() and #bar.plan.steps>0 then
        local ok,err=pcall(bar.pulses)
        if not ok then bar.fault(err) end
    end
    return ret
end
function bar.compile(ui)
    local ids={}
    for id,name in pairs(enum("app.GUIFunc.TYPE")) do ids[name]=id end
    local plan={steps={},block={},reserved={},open=false}
    local slots={ITEM_LEFT=0,ITEM_RIGHT=1}
    for name,root in pairs(bar.names) do
        local id=ids[name]
        if id then plan.reserved[id]=true end
        local key=cfg.itemBar[root]
        if key then
            assert(id and id>=0 and ui._Keys and id<ui._Keys:get_size(),"unknown radial action "..name)
            if key=="NONE" and slots[name] then
                plan.block[slots[name]]=id
            else
                plan.steps[#plan.steps+1]={id=id,key=index[key],hold=name:sub(-3)=="_ON",repeatable=not name:find("^PALLET_")}
            end
        end
    end
    -- Preserve a running hold across opening/closing only if the user
    -- explicitly freed that button and did not re-use it for navigation.
    local dash=index[status.actions.DASH.physical]
    local native=capture(ui)
    if dash and status.actions.DASH.physical~=status.actions.ITEM_SLIDER_OPEN.physical then
        for name,key in pairs(cfg.itemBar) do
            if native[ids[name]]==dash and index[key]~=dash then plan.freeDash=true end
        end
        for name,code in pairs(bar.names) do
            local key=cfg.itemBar[code]
            if key and index[key]==dash or not key and native[ids[name]]==dash then plan.freeDash=false end
        end
    end
    if next(plan.block) and not bar.itemHook then
        local t=sdk.find_type_definition("app.GUI020006PartsSlider")
        local method=assert(t and t:get_method("callbackOther"),"no item bar callback")
        local args=method:get_param_types()
        assert(#args==4 and args[1]:get_full_name()=="ace.GUIDef.BUTTON_SLOT" and
            method:get_return_type():get_full_name()=="System.Void","unknown item bar signature")
        sdk.hook(method,bar.beforeItem,function(ret)return ret end)
        bar.itemHook=true
    end
    if #plan.steps>0 then
        bar.sources(ui,plan)
        if not bar.inputHook then
            local t=sdk.find_type_definition("app.GameInputManager")
            local method=assert(t and t:get_method("updateUIInput"),"no gamepad UI update")
            assert(#method:get_param_types()==0 and method:get_return_type():get_full_name()=="System.Void","unknown UI update signature")
            sdk.hook(method,function()end,bar.afterInput)
            bar.inputHook=true
        end
    end
    return plan
end
function bar.configure(ui)
    bar.plan,status.itemBar,status.barError,bar.reportPending=nil,nil,nil,false
    if not cfg.enabled or not next(cfg.itemBar) then return end
    local ok,plan=pcall(bar.compile,ui)
    if not ok then bar.fault(plan);return end
    bar.plan=plan
    status.itemBar=cfg.itemBar
end
local function configureBuffer()
    status.holdAttack,status.holdGather,status.holdItem=false,false,false
    local retryHeld=cfg.holdAttack or cfg.holdGather or cfg.holdItem
    radial,status.wheelMode,status.wheelMs=nil,"hold",0
    pending,sprint=nil,nil
    status.comboMs,status.diveMs,status.bufferError=0,0,nil
    status.dive=nil
    status.diveTrace=false
    stagedPair=nil
    finishPair("settings")
    status.comboTrace,status.comboTraceError=false,nil
    resetTraceSample()
    diveDirty,nextDiveReport=false,0
    compileRoutes()
    local dk=status.actions.DASH.physical
    dashState=nil
    status.dashMs=cfg.enabled and cfg.tapDash and dk==status.actions.DODGE.physical and index[dk] and index[dk]<=16 and cfg.dashMs or 0
    if not cfg.enabled or not (status.dashMs>0 or retryHeld or cfg.comboBuffer or cfg.comboTrace or cfg.diveGrace or cfg.diveTrace or cfg.wheelMode~="hold" or #routes>0) then return end
    local ok,err=pcall(function()
        if not installed then
            local controller=assert(sdk.find_type_definition("app.cPlayerCommandController"),"controller unavailable")
            local method=assert(controller:get_method("mergeAndUpdateInput"),"input merge unavailable")
            local key=assert(sdk.find_type_definition("ace.cKeyBase"),"pad keys unavailable")
            assert(key:get_method("get_OnTrigger") and key:get_method("get_On"),"pad type mismatch")
            assert(thread and thread.get_hook_storage,"per-call storage unavailable")
            sdk.hook(method,beforeMerge,afterMerge)
            installed=true
        end
        if (retryHeld or cfg.diveGrace or cfg.diveTrace or cfg.comboTrace or cfg.comboBuffer) and not commandInstalled then
            local controller=sdk.find_type_definition("app.cPlayerCommandController")
            local command=assert(controller:get_method("updateCommand"),"command evaluation unavailable")
            sdk.hook(command,function(args)
                beforeCommand(args)
                beforePairCommand(args)
                beforeHeld(args)
                if traceOn() then traceGuard(traceCommand,args) end
                if status.comboTrace and cfg and cfg.comboTrace and st and st.done and not previous and not halt and not status.bufferError then
                    guardPair(pairCommand,args)
                    if pairsLog.guardStep then guardPair(guardCommand,args) end
                end
            end,afterMerge)
            commandInstalled=true
        end
    end)
    if ok then
        status.wheelMode=cfg.wheelMode
        status.wheelMs=cfg.wheelMode=="tapWheel" and cfg.mapHoldMs or cfg.wheelMode=="split" and cfg.wheelMs or 0
        status.holdAttack=cfg.holdAttack==true
        status.holdItem=cfg.holdItem==true
        status.holdGather=cfg.holdGather==true
        status.comboMs=cfg.comboBuffer and cfg.comboMs or 0
        status.comboTrace=cfg.comboTrace==true
        status.diveMs=cfg.diveGrace and cfg.diveMs or 0
        if cfg.diveGrace then
            status.dive={windows=0,evades=0,commands=0,commandEvades=0,repaired=0}
        end
    else status.bufferError=tostring(err) end
end
local function tick()
    frame=frame+1
    if frame%10==0 and (not st or st.done) then pollConfig() end
    if bar.reportPending and st and st.done and not previous then
        bar.reportPending=false;report(status.state,status.barError)
    end
    if extras and st and st.done and not halt and not previous and not status.bufferError then pollExtras() end
    if pairsLog.dirty and frame%10==0 and os.clock()>=pairsLog.nextWrite then flushPairs() end
    if trace.dirty and frame%10==0 and os.clock()>=trace.nextWrite then flushTrace() end
    -- Flush scalar counters outside input hooks. Never replay an old revision's samples.
    if diveDirty and frame%30==0 and st and st.done and not halt and not previous and
       not status.bufferError and os.clock()>=nextDiveReport then
        diveDirty,nextDiveReport=false,os.clock()+2
        pcall(json.dump_file,file..".status.json",status)
    end
    if halt or not cfg or (not cfg.enabled and not previous) or frame%20~=0 then return end
    local m=sdk.get_managed_singleton("app.GameInputManager")
    local gui=sdk.get_managed_singleton("app.GUIManager")
    if not m or not gui then return end
    local p,ui=m:call("get_PlayerInput"),m:call("get_UIInput")
    if not p or not ui or not p._GameKeyInfoArray or not ui._GameKeyInfoArray or
       not p._GameKeyDefData or not ui._GameKeyDefData or not m:call("get_DefaultPadPlayerGameKeyDefData") then return end
    if refresh then
        refresh=false
        p:call("clearCachePadGameKey")
        return
    end
    if cfg.enabled and next(weapons) and (not st or st.done) then
        pollWeapon()
        if candidate and repeats<2 and not st then return end
    end
    if st and (p._GameKeyDefData~=st.def or p._GameKeyInfoArray~=st.cache and st.done) then st=nil end
    if not st then
        if frame<60 or os.clock()<ready or frame<retryAfter then return end
        status.rechecked=false
        -- This preflight has no writes. Wait for native data to settle on scene changes.
        local ok,prepared=pcall(setup,m,p,ui,gui)
        if not ok then
            attempts=attempts+1
            if attempts>8 then error(prepared) end
            retryAfter=frame+60
            report("waiting",tostring(prepared))
            return
        end
        attempts=0
        st=prepared
        -- Only an immediate failure can roll back through the captured rows.
        -- The next update can belong to an entirely different scene.
        local changed,err=pcall(function()
            setRows(p,st,false)
            assert(uiFingerprint(ui)==st.ui,"UI table changed during write")
        end)
        if not changed then
            pcall(setRows,p,st,true)
            st=nil
            error(err)
        end
        for _,x in ipairs(st.checks) do x.old=nil;x.new=nil;x.row=nil end
        report("applying")
    elseif not st.done then
        -- A menu transition can replace the native UI bindings between ticks.
        -- Verify only against a stable snapshot, without writing to the UI.
        local now=uiFingerprint(ui)
        if now~=st.ui then
            st.ui=now
            status.uiTransitions=(status.uiTransitions or 0)+1
            report("waiting","UI context changed; waiting for a stable second sample.")
            return
        end
        local iconsOK=verify(st,p,ui,gui)
        st.cache=p._GameKeyInfoArray
        st.done=true
        stableAfter=os.clock()+15
        if requested then watched=requested;requested=nil end
        previous=nil
        configureBuffer()
        bar.configure(ui)
        traceGuard(configureTrace)
        if not cfg.enabled then
            st=nil;selected=nil;status.weapon=nil
            report("off")
        else report(iconsOK and "active" or "check_icons") end
    elseif frame%180==0 then
        local actual=capture(p)
        for _,x in ipairs(st.checks) do
            if actual[x.id]~=index[x.button] then st=nil;break end
        end
        if st and stableAfter and os.clock()>stableAfter then
            -- The immediate post-write comparison must match. Later, native UI
            -- contexts can change independently. Require a stable second sample
            -- of that context before the delayed player + icon check.
            local fingerprint=uiFingerprint(ui)
            if fingerprint~=st.ui then
                st.ui=fingerprint
                status.uiTransitions=(status.uiTransitions or 0)+1
                stableAfter=os.clock()+1.5
                return
            end
            stableAfter=nil
            local pass=verify(st,p,ui,gui)
            status.rechecked=true
            report(pass and "active" or "check_icons")
        end
    end
end
re.on_pre_application_entry("UpdateBehavior",function()
    local ok,err=pcall(tick)
    if not ok then fail(err) end
end)
if re.on_script_reset then re.on_script_reset(function() pcall(flushTrace);pcall(flushPairs) end) end
re.on_draw_ui(function()
    if imgui.tree_node("Wilds Input Manager") then
        imgui.text("Status: "..status.state.."  "..status.note)
        if next(weapons) then imgui.text("Weapon profile: "..(status.profile or "waiting for hunter")) end
        imgui.text("Save in Wilds Input Manager to apply changes while playing.")
        imgui.tree_pop()
    end
end)
