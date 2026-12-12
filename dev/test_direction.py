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
function exerciseSlot(k,cat,idx,mode,id)
 local w,kind=k:match("^wp(%d%d)%.(c[%w_]+)")
 local name='app.Wp'..w..'Action.'..kind
 local a=action(kind,id,mode)
 a.get_type_definition=function()return {get_full_name=function()return name end}end
 ctrl['getAction(System.Int32,System.Int32)']=function(x,y)if x==cat and y==idx then return a else return other end end
 hunter.get_WeaponType=tonumber(w)
 for i=1,12 do tick() end
 begin(a,true);masked(true)
 call(name..'.doExit',a);masked(false)
 a.get_ActionGuideID=id+1;begin(a,false);masked(false)
 assert(#warnings==0,warnings[1])
end
""")
for key,m in moves.items():
    lua.globals().exerciseSlot(key,m['cat'],m['idx'],m['mode'],m['id'])
print('PASS: all catalog selectors, same-class variants, changed guide IDs and per-weapon routing')
# Opt-in capture works on an action that has no bundled metadata. Only local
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
assert(stored.weapons.wp03.actors['wp03.cExtra'].id==78)
assert(stored.weapons.wp03.actors['wp03.cExtra'].deg==33)
local q={x=0,y=0,z=0,w=1}
hunter.get_GameObject=obj{get_Transform=obj{get_Rotation=q}}
guide.get_IsPlayerAim=false;pad.get_LStickMagnitude=1;begin(mik,false)
q.y=math.sin(math.pi/4);q.w=math.cos(math.pi/4)
tick();reset();assert(stored.weapons.wp03.peaks['wp03.cMikiriSlash']>=89)
assert(#warnings==0,warnings[1])
""")
print('PASS: explicit training capture, no combat capture, angle sample and move registration')
beta=json.loads((root.parent/'src/MovesBeta.json').read_text(encoding='utf-8-sig'))
cfg={'enabled':True,'edition':'Ascendance','turns':{k:100 for k in beta}}
run(cfg).execute("assert(not next(events))")
run({'enabled':True,'learnTurns':True},86).execute("assert(not next(events))")
lua=run(cfg,86)
lua.execute("""
function exerciseSlot(k,cat,idx,mode,id)
 local w,kind=k:match("^wp(%d%d)%.(c[%w_]+)")
 local name='app.Wp'..w..'Action.'..kind
 local a=action(kind,id,mode)
 a.get_type_definition=function()return {get_full_name=function()return name end}end
 ctrl['getAction(System.Int32,System.Int32)']=function(x,y)if x==cat and y==idx then return a else return other end end
 hunter.get_WeaponType=tonumber(w)
 for i=1,12 do tick() end
 begin(a,true);masked(true)
 call(name..'.doExit',a);masked(false)
 a.get_ActionGuideID=id+1;begin(a,false);masked(false)
 assert(#warnings==0,warnings[1])
end
""")
for key,m in beta.items():
    lua.globals().exerciseSlot(key,m['cat'],m['idx'],m['mode'],m['id'])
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

