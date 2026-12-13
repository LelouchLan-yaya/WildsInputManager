-- Wilds Input Manager | REFramework Lua 5.4
-- All changes are transient, on the game's update thread. Never edit UI / keyboard tables.
local file="WildsInputManager"
local status={state="waiting",version="0.17.0",comboMs=0,diveMs=0}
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
        assert((extended[name]==true or extended[name]==edition) and index[b] and (b~="BOTH" or name=="MAP_CHANGE" or name=="CAMERA_HUNT_SKIP"),"bad action or button "..tostring(name))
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
                    assert(routable[b] and (extended[b]==true or extended[b]==c.edition),"invalid action")
                else
                    if part=="output" then b=b:sub(2) end
                    assert(index[b] and index[b]>=0 and index[b]<=16,"invalid button")
                end
            end
        end
        local order={table.unpack(r.input)}
        table.sort(order)
        local key=r.scope.."/"..r.phase.."/"..table.concat(order,"+")
        if r.on then assert(not used[key],"duplicate shortcut");used[key]=true end
    end
end

local function parse(c)
    local watch,profiles={},{}
    assert(type(c)=="table","config missing")
    assert(c.edition==nil or c.edition=="Wilds" or c.edition=="Ascendance","wrong game edition")
    c.edition=c.edition or "Wilds"
    if c.edition=="Ascendance" then
        for name in ("PT_GLIDE_JUMP BOOST_WEAPON_OFF BOOST_WEAPON_OFF_DASH BOOST_ONOFF_L BOOST_ONOFF_R BOOST_TRIGGER EX_LOBBY512_DODGE SWIM_DASH STORY_SKIP"):gmatch("%S+") do extended[name]="Ascendance" end
    end
    assert((c.schema==1 or c.schema==2) and type(c.enabled)=="boolean" and type(c.share)=="boolean","invalid config")
    assert(c.comboBuffer==nil or type(c.comboBuffer)=="boolean","invalid buffer flag")
    assert(c.diveGrace==nil or type(c.diveGrace)=="boolean","invalid dive flag")
    if c.diveMs==nil then c.diveMs=120 end
    assert(type(c.diveMs)=="number" and c.diveMs>=30 and c.diveMs<=250 and c.diveMs%10==0,"invalid dive window")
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
            if not dual and not state.icons[now] then state.icons[now]=icon(gui,id) end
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
        local uv=icon(gui,x.id)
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
local installed,pending,sprint=false,nil,nil
local function bufferFailure(err)
    pending,sprint=nil,nil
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
    if s.edge then
        s.more=s.more or {}
        s.more[#s.more+1]={edge=s.edge,fields=s.fields}
    end
    s.edge,s.fields=k,saved
    for name in pairs(saved) do k:set_field(name,fields[name]) end
    assert(k:call("get_On")==on and k:call("get_OnTrigger")==trigger,"cannot stage pad input")
end
-- Continue only an existing physical sprint. No new press, no changes
-- to dodge, movement, stamina, target checks or the camera. The game
-- decides whether a backwards sprint qualifies for the emergency evade.
local function carrySprint(c,h,v,keys,ids,storage,q)
    local dash,dodge=ids.DASH,ids.DODGE
    if not keys or keys:get_size()<=math.max(dash,dodge,ids.ITEM_SLIDER_OPEN) then return end
    local k,e=keys[dash],keys[dodge]
    if not k or not e or k._IsSealed or e._IsSealed or keys[ids.ITEM_SLIDER_OPEN]:call("get_On") then return end
    local held=k:call("get_On")
    if not held and not q then return end
    if h:call("get_IsPorterRiding") then return end
    local mgr=sdk.get_managed_singleton("app.GameInputManager")
    if not mgr or mgr:call("get_DeviceStyle")==1 then return end
    local p=mgr:call("get_PlayerInput")
    local merged=c:call("get_MergedVirtualInput")
    if not p or p._SealAll or p==v or not p._Keys or p._Keys:get_size()<=dash or
       not merged or merged._SealAll or merged==v or not merged._Keys or merged._Keys:get_size()<=dash then return end
    local raw=p._Keys[dash]
    if not raw or raw._IsSealed or raw==k or merged._Keys[dash]==k then return end
    local now,wp=os.clock(),h:call("get_WeaponType")
    if q and (q.wp~=wp or q.revision~=cfg.revision or frame-q.frame>2 or now-q.last>.15 or now<q.last) then q=nil end
    if held then
        if raw:call("get_On") and not e:call("get_On") then
            sprint={wp=wp,revision=cfg.revision,last=now,frame=frame,analog=k:get_field("_AnalogValue")}
        end
        return
    end
    if not q or raw:call("get_On") or k:call("get_OnTrigger") then return end
    if not q.start then
        if not k:get_field("_OffTrigger") or not raw:get_field("_OffTrigger") then return end
        q.start=now
    end
    -- A real dodge consumes the window. Forward a single delayed release
    -- on the next valid merge, or at timeout if no dodge was pressed.
    local stop=q.consumed or (now-q.start)*1000+1e-6>=status.diveMs
    for _,name in ipairs({"ATTACK_00","ATTACK_01","ATTACK_SP","WEAPON_ON","ITEM","DASH_TOGGLE"}) do
        local id=ids[name]
        if id and id<keys:get_size() and keys[id] and keys[id]:call("get_OnTrigger") then stop=true;break end
    end
    if stop then override(storage,k,"release",0);return end
    override(storage,k,"hold",q.analog)
    q.last,q.frame,q.consumed=now,frame,e:call("get_OnTrigger")
    sprint=q
end
-- Build once per layout / weapon table rebuild. The input is a snapshot
-- of physical sources, so a simulated output can never trigger another rule.
local routes,held,lastMerge={},nil,nil
local function compileRoutes()
    routes,held,lastMerge={},nil,nil
    status.routeCount,status.routeMissing=0,nil
    if not cfg.enabled or not cfg.routes or not next(cfg.routes) then return end
    local available={}
    local function bind(id,key)
        if id==st.pad.MAP_CHANGE and key=="BOTH" and (cfg.style==1 or cfg.style==2 or cfg.style==4) then key="CREATE" end
        if key and key~="BOTH" then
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
    local old=held
    held=nil
    local mgr=sdk.get_managed_singleton("app.GameInputManager")
    if not keys or not mgr or mgr:call("get_DeviceStyle")==1 or h:call("get_IsPorterRiding") then return end
    local p=mgr:call("get_PlayerInput")
    local m=c:call("get_MergedVirtualInput")
    if not p or p==v or p._SealAll or not p._Keys or not m or m==v or m._SealAll or not m._Keys then return end
    local raw,merged=p._Keys,m._Keys
    local size=math.min(raw:get_size(),keys:get_size(),merged:get_size())
    local wheel=ids.ITEM_SLIDER_OPEN<size and keys[ids.ITEM_SLIDER_OPEN]
    if not wheel or wheel:call("get_On") then return end
    local now,wp,drawn=os.clock(),h:call("get_WeaponType"),h:call("get_IsWeaponOn")
    if type(wp)~="number" or wp<0 or wp>=14 then return end
    if not lastMerge or now-lastMerge>.15 or (old and (old.wp~=wp or old.drawn~=drawn)) then old=nil end
    lastMerge=now
    local function usable(id)
        if id>=size then return false end
        local k,a,b=keys[id],raw[id],merged[id]
        return k and a and b and not k._IsSealed and not a._IsSealed and not b._IsSealed and a~=k and b~=k
    end
    -- Shared triggers are sampled once per merge. Cache flags only, never live objects.
    mergeSerial=mergeSerial+1
    local function test(r)
        if r.wp and r.wp~=wp or r.phase~="both" and (r.phase=="drawn")~=drawn then return false end
        local edge=false
        for _,group in ipairs(r.input) do
            if group.serial~=mergeSerial then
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
    if not hit and not old then return end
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

local function bufferEdge(args,storage)
    local c=sdk.to_managed_object(args[2])
    if not c or c._IsPcOnly then return end
    local pm=sdk.get_managed_singleton("app.PlayerManager")
    local master=pm and pm:call("getMasterPlayer")
    local h=master and master:call("get_Character")
    if not h or c:call("get_Character")~=h then return end
    local q,run=pending,sprint
    pending,sprint=nil,nil
    local v=c:call("get_VirtualInput")
    if not v or v._SealAll then held=nil;return end
    local keys,ids=v._Keys,st.pad
    if #routes>0 and routeEdge(c,h,v,storage,keys,ids) then return end
    if status.diveMs>0 and not h:call("get_IsWeaponOn") then
        return carrySprint(c,h,v,keys,ids,storage,run)
    end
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
    if q and (q.wp~=wp or q.revision~=cfg.revision or frame-q.frame>2 or now-q.last>.15) then q=nil end
    if not q and (ta==tb or (ta and second or first):call("get_On")) then return end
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
    q.frame,q.last=frame,now
    if pair or not held or (now-q.start)*1000>=status.comboMs then
        override(storage,k,"press",q.analog)
        -- A tap shorter than the window still gets one down and one up.
        if not held then q.release=true;pending=q end
    else
        override(storage,k,"wait",0)
        pending=q
    end
end
local function beforeMerge(args)
    if not st or not st.done or halt or previous or not cfg or not cfg.enabled or status.bufferError or (status.comboMs<=0 and status.diveMs<=0 and #routes==0) then pending,sprint,held=nil,nil,nil;return end
    local s=thread.get_hook_storage()
    local ok,err=pcall(bufferEdge,args,s)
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
local function configureBuffer()
    pending,sprint=nil,nil
    status.comboMs,status.diveMs,status.bufferError=0,0,nil
    compileRoutes()
    if not cfg.enabled or not (cfg.comboBuffer or cfg.diveGrace or #routes>0) then return end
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
    end)
    if ok then
        status.comboMs=cfg.comboBuffer and cfg.comboMs or 0
        status.diveMs=cfg.diveGrace and cfg.diveMs or 0
    else status.bufferError=tostring(err) end
end
local function tick()
    frame=frame+1
    if frame%10==0 and (not st or st.done) then pollConfig() end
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
re.on_draw_ui(function()
    if imgui.tree_node("Wilds Input Manager") then
        imgui.text("Status: "..status.state.."  "..status.note)
        if next(weapons) then imgui.text("Weapon profile: "..(status.profile or "waiting for hunter")) end
        imgui.text("Save in Wilds Input Manager to apply changes while playing.")
        imgui.tree_pop()
    end
end)
