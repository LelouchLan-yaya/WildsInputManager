"""Offline simulation of REFramework callbacks. Does not start or modify Wilds."""
from pathlib import Path
import sys,json
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root/'lib'))
from lupa.lua54 import LuaRuntime
program=(root.parent/'dist/reframework/autorun/WildsDirection.lua').read_text(encoding='utf-8-sig')
moves=json.loads((root.parent/'src/Moves.json').read_text(encoding='utf-8-sig'))
shim=r"""
events, warnings={},{}
local storage={}
thread={get_hook_storage=function()return storage end}
json={load_file=function(n) if n=='WildsInputManager.json' then return cfg end end}
log={info=function()end,warn=function(x)warnings[#warnings+1]=x end}
function obj(t)
 t.call=function(self,k,...)assert(self[k]~=nil,k); if type(self[k])=='function' then return self[k](...) end;return self[k] end
 return t
end
aim=obj{get_IsAim=true,get_IsAimAttack=true}
function aim.set_IsAim(v)aim.get_IsAim=v end
function aim.set_IsAimAttack(v)aim.get_IsAimAttack=v end
layer=obj{get_MotionID=44,get_Frame=0,get_EndFrame=200}
pad=obj{get_LStickMagnitude=1,get_IsEnableInputWorldDir=true,get_ActionInputWorldDir={x=1,z=0}}
ctrl=obj{}
hunter=obj{get_WeaponType=3,get_BaseActionController=ctrl}
function action(k,id,mode)
 local t='app.Wp03Action.'..k
 return obj{get_ActionGuideID=id,get_type_definition=function()return {get_full_name=function()return t end} end,
 get_StartTurnInfo=obj{get_StartTurnType=mode},get_CommandResult=pad,get_ActionArg=aim,get_Chara=hunter,
 get_CharaMot=obj{get_Layer=obj{get_Count=1,get_Item=layer}}}
end
mik=action('cMikiriSlash',456426976,2)
iai=action('cIaiWpOff',-1559988736,1)
other=action('cIaiSlash',1506281344,1)
ctrl.get_CurrentAction=mik
guide=obj{get_IsPlayerAim=true,_IsTrainingArea=true}
pm=obj{getMasterPlayer=obj{get_Character=hunter}}
sdk={get_managed_singleton=function(k)if k=='app.PlayerManager' then return pm end return obj{get_ActionGuide=guide} end,
 find_type_definition=function(k)return {get_fields=function()return {{is_literal=function()return true end,get_name=function()return 'MAX' end,get_data=function()return padMax end}} end,get_method=function(self,m)return k..'.'..m end} end,
 hook=function(k,p,q)events[k]={p,q}end,
 to_managed_object=function(x)return x end,to_ptr=function(x)return x end,PreHookResult={SKIP_ORIGINAL=123}}
re={on_pre_application_entry=function(_,f)tick=f end,on_script_reset=function(f)reset=f end}
function call(k,a,b,inside)
 local hook=assert(events[k],k)
 storage={}
 local res=hook[1]({false,a,b})
 if inside then inside() end
 local v=hook[2](1)
 assert(aim.get_IsAim and aim.get_IsAimAttack)
 return v,res
end
function begin(a,should)
 ctrl.get_CurrentAction=a
 call('app.HunterCharacter.beginActionStartTurn',hunter,a,function()
  assert(aim.get_IsAim~=should and aim.get_IsAimAttack~=should)
 end)
end
function masked(should)
 local v=call('app.HunterCharacter.isEnableAimTurn',hunter)
 assert((v==0)==should)
 assert(call('app.HunterCharacter.isEnableAimTurn',{})==1)
 local v,res=call('app.HunterCharacter.rotateAimTurnLook',hunter)
 assert((res==123)==should)
end
"""
stages=json.loads((root.parent/'src/StageTurns.json').read_bytes())
def allowed(game):
    return {k:v for k,v in stages[game+'Combat'].items() if v['pick']}
def run(settings,pad_max=76):
    lua=LuaRuntime()
    lua.globals().cfg=lua.table_from(settings,recursive=True)
    lua.globals().padMax=pad_max
    lua.execute(shim)
    lua.execute(program)
    return lua
for c in ({},{'enabled':False},{'enabled':True},{'enabled':True,'turns':{'wp03.cMikiriSlash':-100}}):
    run(c).execute('assert(not next(events))')
lua=run({'enabled':True,'turns':{'wp03.cMikiriSlash':100,'wp03.cIaiWpOff':65,'wp03.cIaiSlash':-90}})
lua.execute("""
tick()
begin(mik,true);masked(true)
for i=1,10 do tick() end
call('app.Wp03Action.cMikiriSlash.doUpdate',mik,nil,function()assert(not aim.get_IsAim)end)
call('app.Wp03Action.cMikiriSlash.doExit',mik);masked(false)
begin(iai,true);layer.get_Frame=129;call('app.Wp03Action.cIaiWpOff.doUpdate',iai);masked(true)
layer.get_Frame=130;call('app.Wp03Action.cIaiWpOff.doUpdate',iai);masked(false)
layer.get_Frame=12;begin(iai,true);call('app.Wp03Action.cIaiWpOff.doUpdate',iai);layer.get_MotionID=45
call('app.Wp03Action.cIaiWpOff.doUpdate',iai);masked(false)
begin(mik,true);begin(other,false);masked(false)
guide.get_IsPlayerAim=false;begin(mik,false);masked(false);guide.get_IsPlayerAim=true
pad.get_LStickMagnitude=.02;begin(mik,false);masked(false);pad.get_LStickMagnitude=1
begin(mik,true);ctrl.get_CurrentAction=other;tick();masked(false)
begin(mik,true);hunter.get_WeaponType=6;tick();masked(false)
hunter.get_WeaponType=3;for i=1,12 do tick() end
mik.get_ActionGuideID=777;begin(mik,false);masked(false)
mik.get_ActionGuideID=456426976;begin(mik,true);reset();masked(false)
assert(#warnings==0,warnings[1])
""")
lua.execute('function check(k,cat,idx,mode,id) local info=registryCheck[k];assert(info and info[1]==cat and info[2]==idx and info[3]==mode and info[4]==id,k) end')
lua.execute(program.replace('local slots={}', 'registryCheck=registry;local slots={}'))
for key,m in moves.items():lua.globals().check(key,m['cat'],m['idx'],m['mode'],m['id'])
print('PASS: %d action metadata entries, scope restoration, 65/100%%, exit, stick, identity, chain, swap, reset, opt-out'%len(moves))
# Every enrolled weapon class. Include classes that share a name but use
# distinct indices, and make sure a sibling never matches the wrong slot.
lua=run({'enabled':True,'turns':{k:100 for k in moves}})
lua.execute("""
function exerciseSlot(k,cat,idx,mode,id,visible)
 local w,kind=k:match("^wp(%d%d)%.(c[%w_]+)")
 local name='app.Wp'..w..'Action.'..kind
 local a=action(kind,id,mode)
 a.get_type_definition=function()return {get_full_name=function()return name end}end
 ctrl['getAction(System.Int32,System.Int32)']=function(x,y)if x==cat and y==idx then return a else return other end end
 hunter.get_WeaponType=tonumber(w)
 for i=1,12 do tick() end
 begin(a,visible);masked(visible)
 if visible then call(name..'.doExit',a);masked(false) end
 a.get_ActionGuideID=id+1;begin(a,false);masked(false)
 assert(#warnings==0,warnings[1])
end
""")
for key,m in moves.items():
    lua.globals().exerciseSlot(key,m['cat'],m['idx'],m['mode'],m['id'],key in allowed('Wilds' if m is moves.get(key) else 'Ascendance'))
print('PASS: all catalog selectors, same-class variants, changed guide IDs and per-weapon routing')
# Unclassified actions must not enter the combat survey. Only local
# training mode should produce data. A missing stick input must still be inert.
lua=run({'enabled':True,'learnTurns':True})
lua.execute("""
json.dump_file=function(name,v)stored=v end
local extra=action('cExtra',78,2)
extra.get_StartTurnInfo.get_TurnParam=obj{get_ComboTurnParam=obj{get_TurnMaxDeg=33}}
guide.get_CurrentActionGuideParam=false
guide._IsTrainingArea=false
pad.get_LStickMagnitude=0
tick();begin(extra,false);reset()
assert(not stored)
guide._IsTrainingArea=true;begin(extra,false);reset()
assert(not stored)
local q={x=0,y=0,z=0,w=1}
local pos={x=0,z=0}
hunter.get_GameObject=obj{get_Transform=obj{get_Rotation=q,get_Position=pos}}
guide.get_IsPlayerAim=false;pad.get_LStickMagnitude=1;begin(mik,false)
tick();pos.x=-.5;tick();pos.x=-1;tick()
pos.x=-.7;tick()
q.y=math.sin(math.pi/4);q.w=math.cos(math.pi/4)
tick();tick();reset()
local row=stored.weapons.wp03.reach['wp03.cMikiriSlash']
assert(row.slidefree==90 and row.backfree==90 and not row.free)
assert(#warnings==0,warnings[1])
""")
# Reversal with a neutral crossing and a 120-degree request stopped at 60.
lua=run({'enabled':True,'learnTurns':True})
lua.execute("""
json.dump_file=function(n,v)if n:find("moves") then stored=v end end
guide.get_CurrentActionGuideParam=false;guide._IsTrainingArea=true;guide.get_IsPlayerAim=false
local q={x=0,y=0,z=0,w=1}
local pos={x=0,z=0}
hunter.get_GameObject=obj{get_Transform=obj{get_Rotation=q,get_Position=pos}}
mik.get_field=function(_,name)assert(name=="_MikiriTurnDeg");return 60 end
pad.get_ActionInputWorldDir={x=0,z=-1}
tick();begin(mik,false);tick();pos.z=.7;tick();pos.z=1;tick()
pad.get_LStickMagnitude=0;pos.z=.8;tick();tick()
pad.get_ActionInputWorldDir={x=math.sin(math.rad(120)),z=math.cos(math.rad(120))}
pad.get_LStickMagnitude=1
q.y=math.sin(math.rad(30));q.w=math.cos(math.rad(30))
for i=1,6 do tick() end
reset()
local rec=stored.weapons.wp03
local row=rec.reach["wp03.cMikiriSlash"]
assert(row.slidefree==180 and row.backfree==60 and not row.free)
assert(rec.stageDegrees["wp03.cMikiriSlash"]==60 and #warnings==0)
""")
print('PASS: explicit training capture, neutral crossing, separate slide and capped return')
beta=json.loads((root.parent/'src/MovesBeta.json').read_text(encoding='utf-8-sig'))
cfg={'enabled':True,'edition':'Ascendance','turns':{k:100 for k in beta}}
run(cfg).execute("assert(not next(events))")
run({'enabled':True,'learnTurns':True},86).execute("assert(not next(events))")
lua=run(cfg,86)
lua.execute("""
function exerciseSlot(k,cat,idx,mode,id,visible)
 local w,kind=k:match("^wp(%d%d)%.(c[%w_]+)")
 local name='app.Wp'..w..'Action.'..kind
 local a=action(kind,id,mode)
 a.get_type_definition=function()return {get_full_name=function()return name end}end
 ctrl['getAction(System.Int32,System.Int32)']=function(x,y)if x==cat and y==idx then return a else return other end end
 hunter.get_WeaponType=tonumber(w)
 for i=1,12 do tick() end
 begin(a,visible);masked(visible)
 if visible then call(name..'.doExit',a);masked(false) end
 a.get_ActionGuideID=id+1;begin(a,false);masked(false)
 assert(#warnings==0,warnings[1])
end
""")
for key,m in beta.items():
    lua.globals().exerciseSlot(key,m['cat'],m['idx'],m['mode'],m['id'],key in allowed('Wilds' if m is moves.get(key) else 'Ascendance'))
print('PASS: %d Ascendance selectors, cross-edition rejection'%len(beta))
for edition,size in [('Wilds',76),('Ascendance',86)]:
    lua=run(dict(enabled=False,edition=edition),size)
    lua.execute("""
    local counter=0
    os.clock=function()counter=counter+1;return counter end
    local oldhook=sdk.hook
    sdk.hook=function(k,...)assert(not events[k],"duplicate hook");oldhook(k,...)end
    local report={state="active",edition=cfg.edition}
    json.load_file=function(n)if n=="WildsInputManager.json" then return cfg end return report end
    json.dump_file=function(n,t)assert(n=="WildsInputManager.turns.status.json");ack=t end
    local function advance()for i=1,25 do tick() end end
    local key="wp03.cMikiriSlash"
    cfg.enabled=true;cfg.turns={[key]=100};cfg.revision="A"
    advance();assert(not next(events))
    report.revision="A";advance();assert(ack.state=="active")
    begin(mik,true);masked(true)
    cfg.turns={[key]=50};cfg.revision="B";report.revision="B";advance()
    layer.get_Frame=101;call("app.Wp03Action.cMikiriSlash.doUpdate",mik);masked(true)
    begin(mik,true);call("app.Wp03Action.cMikiriSlash.doUpdate",mik);masked(false)
    begin(mik,true);cfg.turns={[key]=-50};cfg.revision="C";report.revision="C";advance()
    masked(false);begin(mik,false)
    cfg.turns={[key]=100};cfg.revision="D";report.revision="D";advance()
    begin(mik,true);masked(true)
    cfg.enabled=false;cfg.revision="E";report.revision="E";report.state="off";advance()
    masked(false);begin(mik,false);assert(ack.state=="off" and ack.revision=="E")
    assert(#warnings==0,warnings[1])
    """)
    print("PASS: live turn settings, input acknowledgement, no stacked hooks, disable",edition)


# Test stage requests against a mocked native return value. These checks
# verify selection and timing, not whether a particular move will rotate.
stages=json.loads((root.parent/'src/StageTurns.json').read_bytes())
stageShim=r"""
local native="turnDirectionInputDir(System.Single)"
function fresh(key,cat,idx,id)
 local w,kind=key:match("^wp(%d%d)%.(c[%w_]+)")
 local full='app.Wp'..w..'Action.'..kind
 local a=action(kind,id,0)
 a.get_type_definition=function()return {get_full_name=function()return full end}end
 ctrl['getAction(System.Int32,System.Int32)']=function(x,y)if x==cat and y==idx then return a else return other end end
 hunter.get_WeaponType=tonumber(w)
 a[native]=function(t)assert(t>0);requests=requests+1;return acceptTurn end
 requests=0;acceptTurn=true
 ctrl.get_CurrentAction=other
 tick()
 return a,full
end
function step(a)ctrl.get_CurrentAction=a;tick() end
function entry(key,cat,idx,id)
 local a,full=fresh(key,cat,idx,id)
 step(a)
 if not selectable[key] then assert(requests==0,key);masked(false);step(other);return end
 assert(requests==1,key);masked(true)
 step(a);assert(requests==1,key)
 call(full..'.doUpdate',a,nil,function()assert(not aim.get_IsAim)end)
 call(full..'.doExit',a);masked(false)
 step(other);a.get_ActionGuideID=id+1;step(a)
 assert(requests==1,key);masked(false)
 step(other);a.get_ActionGuideID=id;a.get_StartTurnInfo.get_StartTurnType=2;step(a)
 assert(requests==1,key);masked(false)
 assert(#warnings==0,warnings[1])
end
"""
for game,size,count in [('Wilds',76,480),('Ascendance',86,721)]:
    model=stages[game]
    assert len(model)==count
    lua=run(dict(enabled=True,edition=game,turns={k:100 for k in model}),size)
    lua.globals().selectable=lua.table_from(allowed(game),recursive=True)
    lua.execute(stageShim)
    for k,m in model.items():
        lua.globals().entry(k,m['cat'],m['idx'],m['id'])
    print("PASS: %d extra selectors, slot, ID, mode, single request and exit"%len(model),game)
extra='wp03.cBoostRenzokuSlash.2.50'
assert stages['Ascendance'][extra]['id']==4084
assert len([k for k in stages['Ascendance'] if k.startswith('wp07.') and 'Boost' in k])==15
lua=run(dict(enabled=True,edition='Ascendance',turns={extra:65}),86)
lua.execute(stageShim+r"""
local k="wp03.cBoostRenzokuSlash.2.50"
tick()
local a,name=fresh(k,2,50,4084)
pad.get_LStickMagnitude=.01;step(a);masked(false);step(other)
pad.get_LStickMagnitude=1;guide.get_IsPlayerAim=false;step(a);masked(false);step(other)
guide.get_IsPlayerAim=true;pad.get_IsEnableInputWorldDir=false;step(a);masked(false);step(other)
pad.get_IsEnableInputWorldDir=true;a.get_Chara=other;step(a);masked(false);step(other)
a.get_Chara=hunter
local slot=ctrl['getAction(System.Int32,System.Int32)']
ctrl['getAction(System.Int32,System.Int32)']=function()return other end
step(a);masked(false);step(other);assert(requests==0)
ctrl['getAction(System.Int32,System.Int32)']=slot
acceptTurn=false;step(a);masked(false);step(a);assert(requests==1);step(other)
acceptTurn=true;step(a);masked(true);assert(requests==2)
layer.get_Frame=129;call(name..'.doUpdate',a);masked(true)
layer.get_Frame=130;call(name..'.doUpdate',a);masked(false)
step(a);assert(requests==2);step(other);step(a);masked(true)
hunter.get_WeaponType=7;tick();masked(false)
hunter.get_WeaponType=3;for i=1,15 do tick() end
assert(requests==3);masked(false)
assert(#warnings==0,warnings[1])
""")
lua=run(dict(enabled=True,edition='Ascendance',turns={extra:-65},learnTurns=True),86)
lua.execute(stageShim+r"""
guide.get_CurrentActionGuideParam=false
json.dump_file=function(name,v)stored=v end
local a=fresh('wp03.cBoostRenzokuSlash.2.50',2,50,4084)
local q={x=0,y=0,z=0,w=1}
hunter.get_GameObject=obj{get_Transform=obj{get_Rotation=q}}
step(a);assert(requests==0);step(other)
guide.get_IsPlayerAim=false
step(a);q.y=math.sin(math.pi/4);q.w=math.cos(math.pi/4);tick();tick();reset()
assert(stored.weapons.wp03.reach['wp03.cBoostRenzokuSlash.2.50'].free==90)
assert(requests==0 and #warnings==0,warnings[1])
""")
lua=run(dict(enabled=False,edition='Ascendance'),86)
lua.execute(stageShim+r"""
local k="wp03.cBoostRenzokuSlash.2.50"
local a=fresh(k,2,50,4084)
local report={edition=cfg.edition,state="active"}
json.load_file=function(n)if n=="WildsInputManager.json" then return cfg end return report end
json.dump_file=function(n,v)ack=v end
local t=0;os.clock=function()t=t+1;return t end
cfg.turns={[k]=100};cfg.revision="r1";cfg.enabled=true;report.revision="r1"
step(a);for i=1,20 do tick() end
assert(ack.state=='active' and requests==0)
step(other);step(a);masked(true);assert(requests==1)
cfg.turns={};cfg.revision="r2";report.revision="r2"
for i=1,20 do tick() end
masked(false);step(other);step(a);assert(requests==1)
assert(#warnings==0,warnings[1])
""")
print('PASS: opt-in stage timing, rejection, focus, learning, hot activation and removal')

for game,size in [('Wilds',76),('Ascendance',86)]:
    model=stages[game+'Fields']
    # Only a stable local weapon inside training should be queried. Do not
    # let two identically named stages overwrite each other's angle.
    lua=run(dict(enabled=True,edition=game,learnTurns=True),size)
    lua.globals().expected=lua.table_from(model,recursive=True)
    lua.execute(r"""
    guide.get_CurrentActionGuideParam=false
    guide._IsTrainingArea=false
    local count=0
    local values={}
    json.dump_file=function(n,v)stored=v end
    local function inactive(cat,idx)
     for k,m in pairs(expected) do
      local w,kind=k:match("^wp(%d%d)%.(c[%w_]+)")
      if tonumber(w)==hunter.get_WeaponType and m.cat==cat and m.idx==idx then
       local a=action(kind,m.id,m.mode)
       a.get_type_definition=function()return {get_full_name=function()return 'app.Wp'..w..'Action.'..kind end}end
       a.get_field=function(self,id)
        assert(id==m.field)
        count=count+1;values[k]=idx
        return idx
       end
       return a
      end
     end
     error("unlisted field")
    end
    ctrl._ActionList=obj{get_Count=3,get_Item=function(cat)
     return setmetatable({get_size=function()return 500 end},{__index=function(_,idx)
      local a=inactive(cat,idx);a.get_Chara=nil;return a
     end})
    end}
    for i=1,350 do tick() end
    assert(count==0)
    guide._IsTrainingArea=true
    for w=0,13 do
     hunter.get_WeaponType=w
     local n=count
     for i=1,200 do tick() end
     assert(count==n)
     for i=1,200 do tick() end
    end
    reset()
    local seen=0
    for k,m in pairs(expected) do
     local r=stored.weapons[k:sub(1,4)]
     assert(r.stageDegrees[k]==m.idx and r.peaks[k]==nil,k);seen=seen+1
    end
    assert(seen==count and #warnings==0,warnings[1])
    """)
    print('PASS: stable training field capture, per-slot isolation and separate peaks',game,len(model))

# Partial turns, delayed responses and mode isolation. Actual game caps
# cannot be inferred from these synthetic orientations.
for game,size in [('Wilds',76),('Ascendance',86)]:
    for focus,assist,kind in [(False,False,"free"),(True,False,"focus"),(True,True,"assist")]:
        key="wp03.cIaiSlash"
        lua=run(dict(enabled=True,edition=game,learnTurns=True,turns={key:100} if assist else {}),size)
        g=lua.globals();g.mode=kind;g.assist=assist;g.focus=focus
        lua.execute("""
        local files={}
        json.dump_file=function(n,v)files[n]=v;return true end
        guide.get_CurrentActionGuideParam=false
        guide.get_IsPlayerAim=focus
        local q={x=0,y=0,z=0,w=1}
        local function turn(v)q.y=math.sin(math.rad(v)/2);q.w=math.cos(math.rad(v)/2)end
        hunter.get_GameObject=obj{get_Transform=obj{get_Rotation=q}}
        tick();begin(other,assist)
        turn(35);tick();tick();tick()
        ctrl.get_CurrentAction=mik;tick();reset()
        local key='wp03.cIaiSlash'
        local entries=files['WildsInputManager.turn-samples.json'].rows[key]
        assert(entries[1].peak==35 and entries[1].request==90 and not entries[1].reached)
        assert(not files['WildsInputManager.moves.json'])
        turn(0);begin(other,assist);turn(15);tick();turn(40);tick();turn(90);tick();tick();reset()
        local row=files['WildsInputManager.moves.json'].weapons.wp03.reach[key]
        assert(row[mode]==90 and entries[2].reached==90 and entries[2].mode==mode)
        for k in pairs(row)do assert(k==mode)end
        for i=1,28 do turn(0);begin(other,assist);tick() end
        assert(#entries==24)
        guide._IsTrainingArea=false;turn(90);tick();tick();reset()
        assert(not entries[24].reached and #warnings==0,warnings[1])
        """)
    print("PASS: partial turn, delayed response, separate free/focus/assist, session bounds",game)

# All combat slots must be identifiable by the opt-in observer, independently
# of which ones are selected for correction. Synthetic yaw is not game data.
for game,size,basic in [('Wilds',76,moves),('Ascendance',86,beta)]:
    lua=run(dict(enabled=True,edition=game,learnTurns=True),size)
    lua.execute(stageShim+r"""
    guide.get_CurrentActionGuideParam=false
    guide.get_IsPlayerAim=false
    local q={x=0,y=0,z=0,w=1}
    local pos={x=0,z=0}
    hunter.get_GameObject=obj{get_Transform=obj{get_Rotation=q,get_Position=pos}}
    local data
    json.dump_file=function(n,v)if n=='WildsInputManager.moves.json' then data=v end;return true end
    function sampleSlot(k,cat,idx,id,mode)
     local a=fresh(k,cat,idx,id)
     a.get_StartTurnInfo.get_StartTurnType=mode
     a.get_field=function()return nil end
     q.y=0;q.w=1;pos.x=0
     if mode==0 then step(a) else begin(a,false) end
     local phase=k=='wp03.cMikiriSlash'
     if phase then pos.x=-1;tick();pos.x=-.7;tick() end
     q.y=math.sin(math.pi/4);q.w=math.cos(math.pi/4)
     tick();tick();step(other);reset()
     local w=data and data.weapons[k:sub(1,4)]
     local rec=w and w.reach and w.reach[k]
     if not combat[k] then assert(not rec,k);return end
     assert(rec and (phase and rec.slidefree==90 and rec.backfree==90 or not phase and rec.free==90),k)
     assert(requests==0 and #warnings==0,warnings[1])
    end
    """)
    lua.globals().combat=lua.table_from(allowed(game),recursive=True)
    for k,m in {**basic,**stages[game]}.items():
        lua.globals().sampleSlot(k,m['cat'],m['idx'],m['id'],m['mode'])
    print('PASS: simulated training routing',game,len(basic)+len(stages[game]))

# Only match controlled responses from the same motion and phase.
for game,size in [('Wilds',76),('Ascendance',86)]:
    lua=run(dict(enabled=True,edition=game,learnTurns=True),size)
    lua.execute("""
    local out
    json.dump_file=function(n,v)if n:find('turn%-samples') then out=v end;return true end
    guide.get_CurrentActionGuideParam=false;guide._IsTrainingArea=true;guide.get_IsPlayerAim=false
    local q={x=0,y=0,z=0,w=1}
    hunter.get_GameObject=obj{get_Transform=obj{get_Rotation=q}}
    local function trial(which)
     layer.get_MotionID=44;layer.get_Frame=0;q.y=0;q.w=1
     pad.get_ActionInputWorldDir={x=1,z=0}
     tick();begin(other,false)
     for j=1,10 do
      layer.get_Frame=j
      q.y=math.sin(math.rad(4*j));q.w=math.cos(math.rad(4*j))
      if j==6 and which=='clip' then layer.get_MotionID=100 end
      if j==6 and which=='drift' then pad.get_ActionInputWorldDir={x=-1,z=0} end
      tick()
     end
     reset()
     local a=out.rows['wp03.cIaiSlash'];return a[#a].compare
    end
    local t=trial('normal')
    assert(t and t.motion==44 and t.phase==-1 and t.first==1 and t.last==10 and t.signed==90 and t.response==80)
    assert(not trial('clip') and not trial('drift') and #warnings==0,warnings[1])
    """)
    print('PASS: matched 10-update window, reject changed motion or input',game)
# A legacy capture must never inject an Ascendance-only slot into Wilds.
lua=LuaRuntime()
lua.execute(shim)
lua.execute("""
padMax=76
local key='wp03.cIaiMoveWpOffSlash'
cfg={enabled=true,edition='Wilds',turns={[key]=100},learnTurns=true}
json.load_file=function(n)
 if n=='WildsInputManager.json' then return cfg end
 if n=='WildsInputManager.moves.json' then
  return {schema=1,edition='Wilds',weapons={wp03={actors={[key]={id=100,mode=1}}}}}
 end
end
""")
lua.execute(program)
lua.execute("assert(not events['app.Wp03Action.cIaiMoveWpOffSlash.doUpdate'])")
print('PASS: local legacy cache cannot expand Wilds with Ascendance-only actions')
