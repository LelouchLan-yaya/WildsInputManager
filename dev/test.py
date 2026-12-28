"""Offline regression against controller rows observed from this local game version."""
import json,sys,random,pathlib
root=pathlib.Path(__file__).resolve().parent
sys.path.insert(0,str(root/'lib'))
from lupa.lua54 import LuaRuntime
base=root.parent/'dist'/'reframework'
program=(base/'autorun/WildsInputManager.lua').read_text(encoding='utf-8-sig')
cfg=json.loads((root/'fixtures/legacy-preset.json').read_text(encoding='utf-8-sig'))
obs=json.loads((root/'fixtures'/'original.json').read_text(encoding='utf-8-sig'))
enums={int(x.split('=')[1]):x.split()[0] for x in (root/'app.PlayerKey.PAD.txt').read_text(encoding='utf-8-sig').splitlines() if '=' in x}
def table(group):
    return [list(map(int,x.split()[:2])) for x in obs[group]]
def compare_defaults(snapshot, by_number):
    import re
    source=(root.parent/'src/Actions.cs').read_text(encoding='utf-8-sig')
    names,original=[re.search(k+'="([^"]+)"',source)[1].split() for k in ('actionIds','native')]
    buttons="UP DOWN LEFT RIGHT N S W E L1 L2 L3 R1 R2 R3 CREATE OPTIONS TOUCH RS LU LD LL LR".split()
    rows={}
    for entry in snapshot['Player']:
        slot,key=map(int,entry.split()[:2])
        if by_number[slot] in ('DUMMY_MOVE','DUMMY_CAMERA','PC_WP_ON_ACTIVE_SKILL','PC_BOOST_ACTION'):continue
        rows.setdefault(by_number[slot],[]).append(key)
    for name,values in rows.items():
        expected='BOTH' if sorted(values)==[14,16] else buttons[values[0]]
        assert original[names.index(name)]==expected,(name,values)
    assert len(rows) in (73,82)
    print('PASS: native physical sources for',len(rows),'actions')
compare_defaults(obs,enums)
lua=LuaRuntime()
lua.globals().playerCount=76
shim="""
local function collection(t)
 t.get_size=function()return #t+1 end
 return t
end
local function value(n) return {k=n,call=function(self) return ({[18]="3782a01a",[19]="119e35cd",[20]="08d4db1c",[21]="61184a9b",[22]="a54574bd",[14]="c713a01f",[16]="cbda6211",[-1]="00000000-0000-0000-0000-000000000000"})[self.k] or tostring(self.k) end} end
local function array(n)
 local a=collection({[0]=value(n),value(-1),value(-1),value(-1)})
 a.call=function(self,s) assert(s=="Clone()");local b=array(self[0].k);b[1]=value(self[1].k);return b end
 return a
end
local function rows()
 local r={call=function(self,k,id) if k=='get_Item' then return self[id] end return playerCount end}
 for i=0,playerCount-1 do
  r[i]={_Define=i,_Key=array(-1),call=function(self,s,a)assert(s=='set_Key');self._Key=a end}
 end
 for _,entry in ipairs(player) do r[entry[1]]._Key=array(entry[2]) end
 r[13]._Key=array(14);r[13]._Key[1]=value(16)
 r[34]._Key=array(14);r[34]._Key[1]=value(16)
 return {_Values=r}
end
local function cache(entries,def)
 local r=collection({})
 local j=0
 for i,entry in ipairs(entries) do
    local id=entry[1]
    local n=def and (id==34 or id==13) and def._Values[id]._Key[entry[2]==14 and 0 or 1].k or def and def._Values[id]._Key[0].k or entry[2]
    if n~=-1 then r[j]={_InputIndex=id,_KeyIndex=n};j=j+1 end
 end
 return r
end
local fields={}
for id,n in pairs(names) do fields[#fields+1]={is_literal=function()return true end,get_data=function()return id end,get_name=function()return n end} end
local default=rows()
local p={_GameKeyDefData=rows(),_GameKeyInfoArray=cache(player),call=function(self,s) assert(s=='clearCachePadGameKey');self._GameKeyInfoArray=cache(player,self._GameKeyDefData) end}
u={_GameKeyDefData={},_GameKeyInfoArray=cache(ui)}
local manager={call=function(self,s)
 return ({get_PlayerInput=p,get_UIInput=u,get_DefaultPadPlayerGameKeyDefData=default,get_PadPlayerGameKeyDefData=p._GameKeyDefData})[s]
end}
local gui={call=function(self,s,a,b) if s=='createIconSettingFromPlayerFunc' then return a end return p._GameKeyDefData._Values[b]._Key[0].k end}
local method={get_name=function()return "Copy" end,is_static=function()return true end,
 get_param_types=function() local a={};for _,s in ipairs({"System.Array","System.Int32","System.Array","System.Int32","System.Int32"}) do a[#a+1]={get_full_name=function()return s end} end;return a end,
 call=function(_,_,src,i,dest,j,n) assert(n==1);dest[j]=value(src[i].k) end}
local pm={call=function(self,s)
 if s=="getMasterPlayer" or s=="get_Character" then return self end
 assert(s=="get_WeaponType");return equipped
end}
sdk={find_type_definition=function(n)if n=="System.Array" then return {get_methods=function() return {method} end} end;return {get_fields=function()return fields end}end,get_managed_singleton=function(n)if n=="app.PlayerManager" then return pm end;if n=='app.GameInputManager' then return manager end return gui end}
re={on_draw_ui=function()end,on_pre_application_entry=function(n,f) tick=f end}
json={load_file=function()return cfg end,dump_file=function(n,t)report=t end}
log={info=function()end}
-- Dedicated HUD slots and the original gamepad cache. Forbid any write
-- to the UI binding table or cache, even while changing profiles.
local funcs={[83]="ITEM_LEFT",[84]="ITEM_RIGHT",[93]="BULLET_ITEM_UP",[94]="BULLET_ITEM_DOWN",
 [110]="PALLET_LEFT",[111]="PALLET_RIGHT",[112]="PALLET_UP",[113]="PALLET_DOWN",
 [551]="PALLET_LEFT_ON",[552]="PALLET_RIGHT_ON",[553]="PALLET_UP_ON",[554]="PALLET_DOWN_ON"}
local cacheIdentity=u._GameKeyInfoArray
u._Keys=collection({})
local uiMax=569
for _,entry in ipairs(ui) do uiMax=math.max(uiMax,entry[1]) end
for id=0,uiMax do
 u._Keys[id]={call=function(self,method,val)
  if method=="set_Success" then self.success=val;return end
  if method=="get_Success" then return self.success or false end
  if method=="get_OnTrigger" then return self.trigger or false end
  if method=="get_On" then return self.down or false end
  if method=="get_Repeat" then return self.rep or false end
  error(method)
 end}
end
local lookup=sdk.find_type_definition
sdk.find_type_definition=function(n)
 if n=="app.GUI020006PartsSlider" or n=="app.GameInputManager" then
  local function typeOf(name)return {get_full_name=function()return name end} end
  return {get_method=function(t,k)return {name=k,
   get_param_types=function()return k=="callbackOther" and {typeOf("ace.GUIDef.BUTTON_SLOT"),1,2,3} or {} end,
   get_return_type=function()return typeOf("System.Void")end} end}
 end
 if n~="app.GUIFunc.TYPE" then return lookup(n) end
 local fields={}
 for id,name in pairs(funcs) do
  fields[#fields+1]={is_literal=function()return true end,get_data=function()return id end,get_name=function()return name end}
 end
 return {get_fields=function()return fields end}
end
local getManager,getGui=manager.call,gui.call
manager.call=function(self,name,...)
 if name=="get_DeviceStyle" then return self.style or 2 end
 return getManager(self,name,...)
end
gui.call=function(self,name,...)
 if name=="isSliderOpenMode" then return self.open end
 return getGui(self,name,...)
end
sdk.hook=function(method,pre,post)
 if method.name=="callbackOther" then blockBar=pre
 elseif method.name=="updateUIInput" then endInput=post
 else error(method.name) end
end
sdk.to_int64=function(x)return x end
sdk.PreHookResult={SKIP_ORIGINAL=15}
blockBar=nil;endInput=nil
function barFrame(open,button,edge,pc,sealed,expect,skip)
 gui.open=open;manager.style=pc and 1 or 2;u._SealAll=sealed
 assert(cacheIdentity==u._GameKeyInfoArray)
 for i=0,uiMax do
  local k=u._Keys[i]; k.trigger=false;k.down=false;k.rep=false;k.success=false
 end
 local original={}
 for i,entry in ipairs(ui) do
  local row=cacheIdentity[i-1]
  assert(row._InputIndex==entry[1] and row._KeyIndex==entry[2])
  if entry[2]==button then
   local k=u._Keys[entry[1]]
   k.down=true;k.trigger=edge=="press";k.rep=edge=="repeat"
   k.success=edge~="hold";original[entry[1]]=k.success
  end
 end
 if endInput then assert(endInput(11)==11) end
 for i=0,uiMax do
  local want=expect[i]
  if want==nil then want=original[i] or false end
  assert(u._Keys[i].success==want,"unexpected pulse "..i.." "..tostring(report.barError))
 end
 for slot=0,2 do
  local ignored=blockBar and blockBar({[3]=slot})==15 or false
  assert(ignored==(skip==slot),"unexpected item event "..slot)
 end
 gui.open=false;manager.style=2;u._SealAll=false
end
time=0
os.clock=function()return time end
function check_native_map()
 for j=0,1 do assert(p._GameKeyDefData._Values[34]._Key[j].k==default._Values[34]._Key[j].k) end
end
function exercise()
 for i=1,800 do
    time=i/10
    if i==310 then u._GameKeyInfoArray[4]._KeyIndex=98 end
    tick()
 end
 assert(report.uiTransitions==1 and u._GameKeyInfoArray[4]._KeyIndex==98)
 assert(report.actions.PT_DISMOUNT.physical==cfg.bindings.S)
 assert(report.actions.PT_DISMOUNT.physical~=report.actions.ITEM.physical)
 assert(report.unchanged.FACILITY=="S" and report.unchanged.UI_DECIDE=="S")
 assert(report.state=="active" and report.rechecked,report.note)
 assert(report.checked==(cfg.share and 29 or 28) and report.uiEntries==412)
 for i=0,52 do
  local b=default._Values[i]._Key[0].k
  local l=p._GameKeyDefData._Values[i]._Key[0].k
  if i==34 and cfg.share then assert(l==16)
  elseif i==14 and cfg.share then assert(l==14)
  elseif (i>=15 and i<=17) or (i>=19 and i<=24) or i==13 or i==26 or i==27 or i==30 or i==32 or i==33 or i==34 or i==36 or (i>=40 and i<=43) or (i>=48 and i~=50) then assert(l==b,names[i])
  else assert(l==expected[b],names[i]) end
 end
 -- simulate game repopulating current rows in place
 for i=0,52 do p._GameKeyDefData._Values[i]._Key=rows()._Values[i]._Key end
 p:call("clearCachePadGameKey")
 for i=801,1400 do time=i/10;tick() end
 assert(report.state=="active" and report.rechecked,report.note)
end
"""
g=lua.globals()
g.names=lua.table_from(enums)
g.player=lua.table_from(table('Player'),recursive=True)
g.ui=lua.table_from(table('UI'),recursive=True)
keys="UP DOWN LEFT RIGHT N S W E L1 L2 L3 R1 R2 R3".split()
rng=random.Random(24)
for test in range(36):
    cfg['share']=test%2==0
    if test==1:cfg['bindings']=dict(zip(keys,keys))
    if test>1:
        while True:
            cfg['bindings']=dict(zip(keys,keys[:4]+rng.sample(keys[4:],10)))
            if cfg['share'] or cfg['bindings']['L1'] in ('L1','L2','R1','R2','L3'):break
    g.cfg=lua.table_from(cfg,recursive=True)
    g.expected=lua.table_from({i:keys.index(cfg['bindings'][k]) for i,k in enumerate(keys)})
    lua.execute(shim);lua.execute(program);g.exercise()
lua.execute(shim);lua.execute(program)
lua.execute('for i=1,260 do time=i/10;if i==250 then u._GameKeyInfoArray[4]._KeyIndex=98 end;tick() end;assert(report.state=="waiting" and report.uiTransitions==1);for i=261,720 do time=i/10;tick() end;assert(report.state=="active" and report.rechecked and u._GameKeyInfoArray[4]._KeyIndex==98)')
lua.execute(shim);lua.execute(program)
lua.execute('local p=sdk.get_managed_singleton("app.GameInputManager"):call("get_PlayerInput");local prev=p.call; p.call=function(self,s,...) local v=prev(self,s,...); if s=="clearCachePadGameKey" then u._GameKeyInfoArray[4]._KeyIndex=99 end; return v end; for i=1,300 do time=i/10;tick() end; assert(report.state=="error" and report.note:find("UI table changed during write"))')
cfg['bindings']['UP']=cfg['bindings']['DOWN']
g.cfg=lua.table_from(cfg,recursive=True)
lua.execute(shim);lua.execute(program)
assert g.report.state=='error'
print('36 layouts and settings refresh passed in simulated REFramework. Duplicate rejected.')
# Schema 2: test every exposed action as a single override. Compare all 412 UI
# rows and re-enter the common layout after a temporary invalid weapon sample.
import copy
basecfg=json.loads((root/'fixtures/legacy-preset.json').read_text(encoding='utf-8-sig'))
basecfg.update(schema=2,actions={},weapons={})
def start(c):
    g.equipped=None
    g.cfg=lua.table_from(c,recursive=True)
    lua.execute(shim);lua.execute(program)
    lua.execute('function advance(n) for i=1,n do time=time+0.1;tick() end end;advance(700)')
    assert g.report.state=='active',g.report.note
    assert g.report.uiEntries==(521 if c.get('edition')=='Ascendance' else 412) and g.report.rechecked
for i in range(76):
    if i in [30,66,67]:continue
    c=copy.deepcopy(basecfg)
    c["actions"][enums[i]]="CREATE" if i%2 else "LU"
    start(c)
    assert g.report.actions[enums[i]].physical==c["actions"][enums[i]]
c=copy.deepcopy(basecfg)
c['actions']={'ATTACK_01':'W','ITEM':'L1','CAMERA_HUNT_SKIP':'TOUCH','MAP_CHANGE':'BOTH'}
c['weapons']={'wp03':{'PT_DISMOUNT':'N','FACILITY':'W','MAP_CHANGE':'CREATE','ATTACK_00':'S'},'wp00':{'ITEM':'R2','ATTACK_01':'N','CAMERA_HUNT_SKIP':'BOTH'}}
start(c)
for wp in [3,0,6,3,13,0,3,6]:
    g.equipped=wp
    g.advance(420)
    assert g.report.state=='active',g.report.note
    r=g.report.actions
    assert r.MAP_CHANGE.physical==('CREATE' if wp==3 else 'BOTH')
    assert r.FACILITY.physical==('W' if wp==3 else 'S')
    assert r.PT_DISMOUNT.physical==('N' if wp==3 else 'W')
    assert r.CAMERA_HUNT_SKIP.physical==('BOTH' if wp==0 else 'TOUCH')
    assert r.ITEM.physical==('R2' if wp==0 else 'L1')
    assert r.ATTACK_01.physical==('N' if wp==0 else 'W')
    assert r.ATTACK_00.physical==('S' if wp==3 else 'R1')
    g.equipped=None;g.advance(40)
    assert g.report.weapon==wp
for bad in ({"UI_FAKE":"S"},{"DUMMY_CAMERA":"N"},{"ATTACK_00":"BOTH"},{"ITEM":"OPTIONS"}):
    c['actions']=bad
    g.cfg=lua.table_from(c,recursive=True)
    lua.execute(shim);lua.execute(program)
    assert g.report.state=='error'
print('73 detailed overrides, map alternatives, weapon changes, invalid action rejection passed.')

for axis in ('LU','LD','LL','LR'):
    c=copy.deepcopy(basecfg);c['actions']={'ATTACK_00':axis};start(c)
    assert g.report.actions.ATTACK_00.physical==axis
def hot_cases(base):
    import uuid
    base=copy.deepcopy(base)
    base.update(schema=2,share=True,actions={'FACILITY':'W'},weapons={})
    start(base)
    def save(**kw):
        c=copy.deepcopy(base)
        c.update(revision=uuid.uuid4().hex,**kw)
        g.cfg=lua.table_from(c,recursive=True)
        g.advance(100)
        return c['revision']
    def applied(rev,state='active'):
        assert g.report.state==state and g.report.revision==rev,(g.report.state,g.report.note)
    applied(save(actions={'ITEM':'R2'},weapons={'wp03':{'ATTACK_00':'S'}}))
    assert g.report.actions.FACILITY.physical=='S'
    g.equipped=3;g.advance(120)
    assert g.report.actions.ATTACK_00.physical=='S'
    applied(save(share=False,bindings=dict(zip(keys,keys)),actions={},weapons={},turns={'wp03.cMikiriSlash':-65}))
    g.check_native_map()
    assert g.report.actions.ITEM_SLIDER_OPEN.physical=='L1'
    assert g.report.actions.ATTACK_00.physical=='N'
    old=g.report.revision
    err=save(actions={'UI_FAKE':'L1'})
    assert g.report.rejectedRevision==err
    applied(old)
    applied(save(enabled=False),'off')
    assert g.report.actions.ATTACK_00.physical=='N' and g.report.actions.DODGE.physical=='S'
    g.check_native_map()
    applied(save())
    assert g.report.actions.MAP_CHANGE.physical=='TOUCH'
    # Late verification failure must reacquire rows and revert to the last good profile.
    old=g.report.revision
    lua.execute("""
    local p=sdk.get_managed_singleton("app.GameInputManager"):call("get_PlayerInput")
    local original=p.call
    p.call=function(self,s,...)
     local v=original(self,s,...)
     if s=="clearCachePadGameKey" then
      self.call=original
      self._GameKeyInfoArray[0]._KeyIndex=99
     end
     return v
    end
    """)
    err=save(actions={'ATTACK_00':'W'})
    assert g.report.rejectedRevision==err,(g.report.state,g.report.note)
    applied(old)
    assert g.report.actions.ATTACK_00.physical=='R1'
    applied(save(actions={'ATTACK_00':'W'}))
    off=copy.deepcopy(base);off['enabled']=False
    g.cfg=lua.table_from(off,recursive=True)
    lua.execute(shim);lua.execute(program)
    assert g.report.state=='off'
    g.advance(260)  # respect the game's initial warm-up
    applied(save())
    g.cfg=lua.table_from(dict(base,revision='quick1',actions={'ITEM':'N'}),recursive=True)
    g.advance(20)
    applied(save(actions={'ITEM':'R3'}))
    assert g.report.actions.ITEM.physical=='R3'
    print('PASS: live saves, delayed recovery, dropped overrides, disable, re-enable, latest revision',g.report.edition)
hot_cases(basecfg)
def bar_cases(base):
    import uuid
    start(base)
    def change(bar=None,enabled=True):
        layout=dict(base,revision=uuid.uuid4().hex,enabled=enabled,actions={'DASH':'E','DODGE':'E','SIT':'E'})
        if bar is not None:layout['itemBar']=bar
        g.cfg=lua.table_from(layout,recursive=True)
        g.advance(260)
        return layout['revision']
    def check(key=7,edge="press",want=None,skip=None,opened=True,pc=False,sealed=False):
        g.barFrame(opened,key,edge,pc,sealed,lua.table_from(want or {}),skip)
        assert not g.report.barError,g.report.barError
    check()
    rev=change({'ITEM_RIGHT':'NONE'})
    assert g.report.revision==rev and g.report.itemBar.ITEM_RIGHT=='NONE' and g.report.actions.DASH.physical=='E'
    for edge in ('press','repeat','hold'):
        check(edge=edge,skip=1)
        check(edge=edge,opened=False)
        check(edge=edge,pc=True)
        check(edge=edge,sealed=True)
        check(6,edge)
    for bad in ({'DECIDE':'S'},{'ITEM_RIGHT_DIRECT':'NONE'},{'PALLET_UP_ON':'S'},{'ITEM_LEFT':'BOTH'},{'ITEM_RIGHT':'LU'}):
        assert change(bad)==g.report.rejectedRevision
        check(skip=1)
    change({'ITEM_LEFT':'NONE'})
    check(6,skip=0)
    check()
    target={'ITEM_LEFT':'L2','ITEM_RIGHT':'R2','BULLET_ITEM_UP':'LEFT','BULLET_ITEM_DOWN':'L3',
            'PALLET_UP':'N','PALLET_DOWN':'NONE','PALLET_RIGHT':'R3','PALLET_LEFT':'W'}
    change(target)
    dest={83:9,84:12,93:2,94:10,110:6,111:13,112:4,113:-1,551:6,552:13,553:4,554:-1}
    for key in range(14):
        check(key,want={i:key==k for i,k in dest.items()})
        check(key,'hold',want={i:i>=551 and key==k for i,k in dest.items()})
        check(key,'repeat',want={i:(i<110 or i>=551) and key==k for i,k in dest.items()})
        check(key,opened=False)
        check(key,pc=True)
        check(key,sealed=True)
    change(enabled=False)
    check()
    assert g.report.state=='off' and not g.report.itemBar
    change({'PALLET_UP':'DOWN'})
    check(1,want={112:True,553:True})
    change()
    check()
    print("PASS: 8 radial actions, hold aliases, protected direct/menu, closed, PC, seal, reset, unchanged cache",g.report.edition)
bar_cases(basecfg)
def buffer_cases(layout):
    start(layout)
    assert g.report.comboMs == 0
    lua.execute("""
    local store={}
    thread={get_hook_storage=function()return store end}
    local find=sdk.find_type_definition
    sdk.find_type_definition=function(n)
     if n=="app.cPlayerCommandController" or n=="ace.cKeyBase" then
      return {get_method=function(self,k)return k end}
     end
     return find(n)
    end
    local count=0
    local hookUI=sdk.hook
    sdk.hook=function(method,before,after)
     if type(method)=="table" then return hookUI(method,before,after) end
     count=count+1
     if method=="updateCommand" then
         assert(count==2)
         preCommand=before;postCommand=after
     else
         assert(method=="mergeAndUpdateInput" and count==1)
         preChord=before;postChord=after
     end
    end
    sdk.to_managed_object=function(x)return x end
    local pm=sdk.get_managed_singleton("app.PlayerManager")
    local m=sdk.get_managed_singleton("app.GameInputManager")
    local raw=m:call("get_PlayerInput")
    local function array()
     return {get_size=function()return 88 end}
    end
    local function key()
     return {_On=false,_OnTrigger=false,_RawOn=false,_Repeat=false,_AnalogValue=0,_OffTrigger=false,
       get_field=function(self,name)return self[name] end,
       set_field=function(self,name,value)
        self[name]=value
        if self.fail then self.fail=false;error("failed write") end
       end,
       call=function(self,n)
        if n=="get_OnTrigger" then return self._OnTrigger end
        if n=="get_On" then return self._On end
        error(n)
       end}
    end
    raw._Keys=array()
    local v={_Keys=array()}
    local merged={_Keys=array()}
    for i=0,85 do raw._Keys[i]=key();v._Keys[i]=key();merged._Keys[i]=key() end

    local old=m.call
    m.call=function(self,n,...)
     if n=="get_DeviceStyle" then return self.style or 2 end
     return old(self,n,...)
    end
    local original=pm.call
    pm.call=function(self,n,...)
     if n=="get_IsWeaponOn" then return not self.sheathed end
     if n=="get_IsPorterRiding" then return self.ride==true end
     return original(self,n,...)
    end
    local c={_ItemSliderOpenTimer=.2,call=function(self,n)
     if n=="get_Character" then return self.owner or pm end
     if n=="get_VirtualInput" then return v end
     if n=="get_MergedVirtualInput" then return merged end
     error(n)
    end}
    local function flags(k)
        return (k._OnTrigger and "T" or k._OffTrigger and "R" or k._On and "H" or ".")
    end
    diveCtrl,diveHunter,diveManager,diveVirtual,diveRaw=c,pm,m,v,raw
    diveKey,diveFlags=key,flags
    function edge(dt,input,want,opt)
     time=time+dt/1000
     for i=0,1 do
      local ch=input:sub(i+1,i+1)
      for _,keys in ipairs({v._Keys,raw._Keys}) do
       local k=key()
       keys[i]=k;k._On=ch=="T" or ch=="H";k._OnTrigger=ch=="T";k._RawOn=k._On
       k._AnalogValue=k._On and 1 or 0;k._OffTrigger=ch=="R"
      end
     end
     if opt then opt(c,pm,m,v,raw) end
     preChord({[2]=c})
     local got=flags(v._Keys[0])..flags(v._Keys[1])
     assert(got==want,got.." wanted "..want.." after "..dt.." ms. "..tostring(report.bufferError))
     assert(postChord(97)==97 and not store.edge)
     for i=0,1 do
      local k=v._Keys[i]
      assert(flags(k)==input:sub(i+1,i+1) and k._RawOn==k._On and k._AnalogValue==(k._On and 1 or 0))
     end
     c.owner=nil;pm.sheathed=false;pm.ride=false;m.style=2;v._SealAll=false;v._Keys[14].down=false;v._Keys[14]._On=false
    end
    """)
    def update(**kw):
        import uuid
        config=dict(layout,revision=uuid.uuid4().hex,**kw)
        g.cfg=lua.table_from(config,recursive=True)
        g.advance(140)
        return config["revision"]
    g.equipped=3
    update(holdAttack=True,holdGather=True,holdItem=True)
    assert g.report.holdAttack and g.report.holdGather and g.report.holdItem
    lua.execute("""
        local c,h=diveCtrl,diveHunter
        local m=c:call("get_MergedVirtualInput")
        local keys=m._Keys
        function checkHeld(want)
            preCommand({[2]=diveCtrl})
            local got=""
            for _,id in ipairs({0,1,19,31,20,23}) do
                if keys[id]._OnTrigger then got=got..id.."," end
            end
            assert(got==want,got.." vs "..want)
            assert(postCommand(11)==11 and not keys[0]._OnTrigger and not keys[1]._OnTrigger)
            assert(not keys[19]._OnTrigger and not keys[31]._OnTrigger)
        end
        for _,id in ipairs({0,1,19,31,20,23}) do keys[id]._On=true end
        checkHeld("0,1,");checkHeld("0,1,")
        keys[0]._On=false;checkHeld("1,")
        keys[1]._IsSealed=true;checkHeld("");keys[1]._IsSealed=false
        keys[2]._On=true;checkHeld("");keys[2]._On=false
        h.sheathed=true;checkHeld("19,31,")
        diveManager.style=1;checkHeld("19,31,");diveManager.style=2
        for _,layer in ipairs({m,diveVirtual,diveRaw}) do
            layer._SealAll=true;checkHeld("");layer._SealAll=false
            layer._Keys[14]._On=true;checkHeld("");layer._Keys[14]._On=false
        end
        h.ride=true;checkHeld("");h.ride=false
        c.owner={};checkHeld("");c.owner=nil
        keys[31].fail=true;checkHeld("");assert(report.bufferError)
    """)
    update(holdGather=True)
    lua.execute('checkHeld("19,")')
    update(holdItem=True)
    lua.execute('checkHeld("31,")')
    update(comboBuffer=True)
    lua.execute("""
        checkHeld("")
        diveHunter.sheathed=false
        local keys=diveCtrl:call("get_MergedVirtualInput")._Keys
        for _,id in ipairs({0,1,19,31,20,23}) do keys[id]=diveKey() end
        checkHeld("")
        checkHeld=nil
    """)
    print("PASS: held actions, scope, rollback and hot reload",g.report.edition)
    assert g.report.comboMs==40 and not g.report.bufferError
    lua.execute("""
        edge(5,"T.","..");edge(20,"H.","..");edge(15,"HT","TT")
        edge(12,"HH","HH");edge(12,"RR","RR")
        edge(1,".T","..");edge(39,"TH","TT")
        edge(1,"T.","..");edge(20,"H.","..");edge(21,"H.","T.");edge(1,"R.","R.")
        edge(1,".T","..");edge(9,".R",".T");edge(9,"..",".R");edge(10,"..","..")
        edge(5,"TT","TT");edge(3,"HT","HT")
        edge(2,"T.","T.",function(c)c.owner={} end)
        edge(2,"T.","T.",function(c,h)h.ride=true end)
        edge(1,".T",".T",function(c,h)h.sheathed=true end)
        edge(1,".T",".T",function(c,h,m)m.style=1 end)
        edge(1,".T",".T",function(c,h,m,v,r)r._Keys[1]._OnTrigger=false end)
        edge(2,"T.","T.",function(c,h,m,v)v._SealAll=true end)
        edge(2,"T.","T.",function(c,h,m,v)v._Keys[14]._On=true end)
        edge(1,".T",".T",function(c,h,m,v)v._Keys[1]._IsSealed=true end)
        edge(1,".T","..");edge(190,"..","..")
        edge(1,".T","..");edge(20,"..","..",function(c,h)h.ride=true end);edge(10,"..","..")
    """)
    for ms in (10,65,85,100):
        update(comboBuffer=True,comboMs=ms)
        g.edge(1,'T.','..');g.edge(ms-2,'H.','..');g.edge(3,'H.','T.')
    for ms in (10,40,85,100):
        update(comboBuffer=True,comboMs=ms)
        for _ in range(3):
            g.edge(1,"T.","..");g.edge(ms-0.1,"H.","..")
            g.edge(0.1,"H.","T.");g.edge(8,"R.","R.")
    for ms in (5,41,105,'50'):
        assert update(comboBuffer=True,comboMs=ms)==g.report.rejectedRevision
        g.edge(1,'.T','..');g.edge(90,'TH','TT')
    g.edge(1,'T.','..')
    update(comboBuffer=False)
    g.edge(1,'..','..');g.edge(10,'T.','T.')
    update(enabled=False,comboBuffer=True)
    g.edge(1,'.T','.T')
    update(comboBuffer=True)
    lua.execute('edge(1,".T",".T",function(c,h,m,v)v._Keys[1].fail=true end)')
    assert g.report.bufferError and g.report.comboMs==0
    g.edge(1,'T.','T.')
    update(comboBuffer=True,comboMs=35)
    g.edge(1,'T.','..');g.edge(10,'HT','TT')
    update(diveGrace=True)
    assert g.report.diveMs==120 and g.report.comboMs==0 and not g.report.bufferError
    lua.execute("""
    local function mk(ch)
        local k=diveKey()
        k._On=ch=="T" or ch=="H";k._OnTrigger=ch=="T";k._OffTrigger=ch=="R"
        k._AnalogValue=k._On and .89 or 0
        k._RawOn=k._On
        return k
    end
    function slide(dt,run,evade,want,condition)
        local c,h,m,v,raw=diveCtrl,diveHunter,diveManager,diveVirtual,diveRaw
        time=time+dt/1000
        h.sheathed=true
        v._Keys[0]=mk(".");v._Keys[1]=mk(".")
        v._Keys[9]=mk(run);v._Keys[7]=mk(evade)
        raw._Keys[9]=mk(run);raw._Keys[7]=mk(evade)
        if condition then condition(c,h,m,v,raw) end
        preChord({[2]=c})
        local got=diveFlags(v._Keys[9])
        assert(got==want,run..evade.." got "..got.." wanted "..want.." dt "..dt.." "..tostring(report.bufferError))
        if want=="H" then assert(v._Keys[9]._AnalogValue==.89 and v._Keys[9]._RawOn) end
        assert(diveFlags(v._Keys[7])==evade)
        local r=diveFlags(raw._Keys[9])
        local merged=c:call("get_MergedVirtualInput")._Keys
        merged[9]=mk(c.loseHold and "." or got)
        merged[7]=mk(evade)
        local prior=diveFlags(merged[9])
        postChord(1)
        assert(diveFlags(v._Keys[9])==run and v._Keys[9]._RawOn==v._Keys[9]._On)
        if preCommand then
            if c.commandFail then merged[9].fail=true end
            preCommand({[2]=c})
            if want=="H" and r~="H" and not c.commandFail then
                assert(diveFlags(merged[9])=="H" and diveFlags(v._Keys[9])=="H","sprint lost at command")
            end
            assert(diveFlags(merged[7])==evade and diveFlags(raw._Keys[9])==r)
            assert(postCommand(17)==17)
            assert(diveFlags(merged[9])==prior and diveFlags(v._Keys[9])==run)
        end
        c.loseHold,c.commandFail=nil,nil
        h.sheathed=false;h.ride=false;m.style=2;v._SealAll=false;v._Keys[14]._On=false
        v._Keys[0]._OnTrigger=false
    end
    slide(5,"R","T","R")
    slide(10,"T",".","T");slide(10,"H",".","H");slide(10,"R",".","H")
    slide(85,".","T","H");slide(10,".","H","H");slide(25,".",".","R");slide(5,".",".",".")
    slide(10,"H",".","H");slide(10,"R","T","H");slide(10,".",".","H");slide(110,".",".","R")
    -- Asynchronous releases and a command-stage merge that lost its hold.
    slide(5,"H",".","H");slide(5,"R",".","H",function(c,h,m,v,raw)raw._Keys[9]=mk(".") end)
    slide(20,".","T","H",function(c)c.loseHold=true end);slide(100,".",".","R")
    assert(report.dive.repaired==1 and report.dive.commandEvades>=3 and report.dive.lastEvadeMs==20)
    slide(5,"H",".","H");slide(5,".",".","H",function(c,h,m,v,raw)raw._Keys[9]=mk("R") end)
    slide(5,".","T","H");slide(115,".",".","R")
    slide(5,"H",".","H");slide(5,".",".","H");slide(120,".",".","R")
    slide(10,"H",".","H");slide(10,"R",".","H");slide(119,".",".","H")
    slide(1,".","T","R");slide(1,".","T",".")
    slide(5,"H",".","H");slide(5,"R",".","H");slide(10,"T",".","T")
    slide(10,"H","T","H");slide(5,"R",".","H");slide(120,".",".","R")
    for _,test in ipairs({
      function(_,h)h.sheathed=false end,
      function(_,h)h.ride=true end,
      function(_,h,m)m.style=1 end,
      function(_,h,m,v)v._SealAll=true end,
      function(_,h,m,v)v._Keys[14]._On=true end,
      function(_,h,m,v)v._Keys[7]._IsSealed=true end,
      function(_,h,m,v)v._Keys[0]._OnTrigger=true end,
      function(_,h,m,v,raw)raw._Keys[9]._IsSealed=true end
    }) do
      slide(5,"H",".","H");slide(5,"R",".","R",test);slide(10,".","T",".")
    end
    slide(5,"H",".","H");slide(5,"R",".","H");slide(195,".","T",".")
    """)
    for ms in (30,120,250,260,490,500):
        update(comboBuffer=True,comboMs=85,diveGrace=True,diveMs=ms)
        assert g.report.diveMs==ms and g.report.comboMs==85
        g.slide(10,"H",".","H");g.slide(10,"R",".","H")
        for _ in range(ms//10-1):g.slide(10,".",".","H")
        g.slide(10,".","T","R")
        g.slide(10,"H",".","H");g.slide(10,"R",".","H")
        for i in range(1,ms//10):
            g.slide(10,".","T" if i==1 else ".","H")
        g.slide(10,".",".","R");g.slide(10,".",".",".")
        g.edge(10,"T.","..");g.edge(77,"HT","TT");g.edge(10,"RR","RR")
    # A late evade at 350 ms should only overlap sprint in the longer window.
    for ms in (250,500):
        update(diveGrace=True,diveMs=ms)
        g.slide(10,"H",".","H");g.slide(10,"R",".","H")
        for t in range(10,511,10):
            g.slide(10,".","T" if t==350 else ".", "H" if t<ms else "R" if t==ms else ".")
        assert g.report.dive.commandEvades==(1 if ms==500 else 0)
        if ms==500: assert g.report.dive.lastEvadeMs==350
    # Read-only diagnostics: use synthetic enum values, not numeric assumptions.
    lua.execute("""
        local dump=json.dump_file
        testLog=nil
        json.dump_file=function(path,t)
            if path=="WildsInputManager.dive.json" then testLog=t;return true end
            return dump(path,t)
        end
        local oldFind=sdk.find_type_definition
        local function enum(values)
            local result={}
            for name,id in pairs(values) do
                result[#result+1]={is_literal=function()return true end,get_name=function()return name end,get_data=function()return id end}
            end
            return {get_fields=function()return result end}
        end
        sdk.find_type_definition=function(name)
            if name=="app.HunterDef.ACTION_ATTR" then return enum({DASH=101,RUN=102,DODGE=103}) end
            if name=="app.HunterDef.DODGE_TYPE" then return enum({TEST_DODGE=17}) end
            if name=="app.HunterCharacter" then
                return {get_method=function(self,n)
                    assert(n=="beginDodgeNoHit")
                    return {get_param_types=function()return {{get_full_name=function()return "app.HunterDef.DODGE_TYPE" end}} end}
                end}
            end
            return oldFind(name)
        end
        local hook=sdk.hook
        testNative=nil
        sdk.hook=function(m,pre,post)
            if type(m)=="table" and not m.name then assert(not testNative);testNative=pre;return end
            return hook(m,pre,post)
        end
        sdk.to_int64=function(x)return x end
        local orig=diveHunter.call
        diveHunter.call=function(self,name,id)
            if name=="get_BaseActionController" then
                return {call=function()return {get_type_definition=function()return {get_full_name=function()return "app.TestAction" end} end,
                    call=function()return 777 end}end}
            end
            if name=="isActionAttrCurrentAction(app.HunterDef.ACTION_ATTR)" then return id==102 end
            return orig(self,name,id)
        end
    """)
    assert update(diveTrace="true")==g.report.rejectedRevision
    for ms in (0,500):
        rev=update(diveTrace=True,diveGrace=ms>0,diveMs=ms or 120)
        assert g.report.diveTrace and not g.report.traceError and not g.report.bufferError
        g.slide(10,"H",".","H")
        g.slide(10,"R",".","H" if ms else "R")
        for _ in range(2):g.slide(100,".",".","H" if ms else ".")
        g.slide(100,".","T","H" if ms else ".")
        lua.execute('testNative({[2]={},[3]=17});testNative({[2]=diveHunter,[3]=17})')
        g.slide(60,".",".","H" if ms else ".")
        g.advance(12)
        assert g.testLog.edition==g.report.edition and not g.testLog.error
        rows=[r for r in g.testLog.rows.values() if r.revision==rev]
        assert [r.event for r in rows]==['settings','dash','release','evade','nativeDodge','follow']
        event=rows[3]
        assert event.afterReleaseMs==300 and event.graceMs==ms
        assert event.rawEvade and not event.rawDash and event.commandEvade
        assert event.mergeDash==event.commandDash==event.commandVirtual==event.extended==bool(ms)
        assert event.RUN and not event.DASH and event.guideId==777 and event.action=="app.TestAction"
        assert rows[4].type=="TEST_DODGE" and rows[4].afterEvadeMs==0
    update(diveTrace=False,diveGrace=False)
    assert [r.graceMs for r in g.testLog.rows.values() if r.event=="evade"]==[0,500]
    before=len(g.testLog.rows)
    g.slide(10,"H","T","H")
    g.advance(15)
    assert len(g.testLog.rows)==before and not g.report.diveTrace
    # A real hold is the positive control, and a sealed key must be distinguishable.
    update(diveTrace=True,diveGrace=True,diveMs=500)
    g.slide(10,"H",".","H")
    g.slide(10,"H","T","H")
    lua.execute('slide(10,"R",".","R",function(c,h,m,v)v._Keys[7]._IsSealed=true end)')
    g.advance(10)
    n=len(g.testLog.rows)
    held,blocked=g.testLog.rows[n-1],g.testLog.rows[n]
    assert held.event=="evade" and held.rawDash and held.commandDash and not held.extended and held.afterReleaseMs is None
    assert blocked.stop=="evade-or-wheel-blocked" and not blocked.mergeDash
    # Optional actor metadata may be unavailable. Never turn unknown into false.
    lua.execute("""
        local orig=diveHunter.call
        diveHunter.call=function(self,n,...)
            if n=="get_BaseActionController" or n:find("isActionAttr") then error("not available") end
            return orig(self,n,...)
        end
    """)
    update(diveTrace=True)
    g.slide(10,".","T",".")
    g.advance(10)
    absent=g.testLog.rows[len(g.testLog.rows)]
    assert absent.event=="evade" and absent.DASH is None and absent.action is None and not g.report.bufferError
    for _ in range(54):
        g.slide(10,"H",".","H");g.slide(10,"R",".","R")
    g.advance(10)
    assert len(g.testLog.rows)==96 and g.testLog.rows[96].event=="release"
    update(diveTrace=False,diveGrace=True,diveMs=500)
    print("PASS: independent dive A/B records, actual action signals, input restoration, isolation, retention and bounds",g.report.edition)
    # A failed second write must restore both layers and leave the physical pad intact.
    lua.execute("""
    slide(5,"H",".","H")
    slide(5,"R","T","H",function(c)c.loseHold=true;c.commandFail=true end)
    assert(report.bufferError and report.diveMs==0)
    slide(10,".","T",".")
    """)
    update(diveGrace=True,diveMs=250)
    assert not g.report.bufferError and g.report.dive.windows==0
    for ms in (20,121,495,501,510,'120'):
        assert update(diveGrace=True,diveMs=ms)==g.report.rejectedRevision
    g.slide(5,"H",".","H");g.slide(5,"R",".","H")
    update(diveGrace=False)
    assert g.report.diveMs==0
    g.slide(5,".","T",".");g.slide(5,"H",".","H");g.slide(5,"R",".","R")
    print("PASS: sprint continuity, release, slide, expiry, guards, combo isolation, hot toggle",g.report.edition)

    # Synthetic actors deliberately differ from staged inputs. A paired command
    # must not be treated as proof that a particular game action occurred.
    lua.execute("""
        local priorDump=json.dump_file
        pairLog=nil;pairWrites=0
        json.dump_file=function(path,t)
            if path=="WildsInputManager.combo.json" then
                pairWrites=pairWrites+1;pairLog=t
                return true
            end
            return priorDump(path,t)
        end
        local prev=diveHunter.call
        currentMove="cIdle"
        diveHunter.call=function(self,name,...)
            if name=="get_BaseActionController" then
                return {call=function()return {
                    get_type_definition=function()return {get_full_name=function()return "app.Wp03Action."..currentMove end}end,
                    call=function()return currentMove=="cBackSlash" and -37508024 or 111 end}end}
            end
            return prev(self,name,...)
        end
        local m=diveCtrl:call("get_MergedVirtualInput")
        local function lag()
            local worker={[0]={_LagTimer=.037},get_size=function()return 1 end}
            return {call=function(self,name)
                if name=="get_LagWorker" then return worker end
                return ({get_LagTime=.05,get_LagFrame=3,get_LastRawTriggerIndex=2})[name]
            end}
        end
        lagArray={[0]=lag(),lag(),get_size=function()return 2 end}
        m._LaggedKeys=lagArray
        function attack(dt,input,want,command,act,during,setup)
            currentMove=act or "cIdle"
            edge(dt,input,want)
            command=command or want
            for i=0,1 do
                local k=diveKey();local f=command:sub(i+1,i+1)
                k._On=f=="T" or f=="H";k._OnTrigger=f=="T";k._OffTrigger=f=="R"
                m._Keys[i]=k
            end
            if setup then setup(m) end
            preCommand({[2]=diveCtrl})
            local flags=diveFlags(m._Keys[0])..diveFlags(m._Keys[1])
            assert(flags==(during or command),"command stage "..flags.." wanted "..(during or command).." "..tostring(report.bufferError))
            assert(postCommand(99)==99)
            assert(diveFlags(m._Keys[0])..diveFlags(m._Keys[1])==command,"command restoration")
        end
    """)
    assert update(comboTrace="true")==g.report.rejectedRevision
    for ms in (0,40,85):
        rev=update(comboTrace=True,comboBuffer=ms>0,comboMs=ms or 40)
        assert g.report.comboTrace and not g.report.bufferError
        g.attack(10,"T.",".." if ms else "T.")
        g.attack(40,"H.",".." if ms==85 else "T." if ms else "H.")
        g.attack(20,"HT","TT" if ms==85 else "HT")
        g.attack(20,"RR","RR",None,"cBackSlash" if ms==85 else "cUSlash")
        g.advance(14)
        assert g.pairLog.edition==g.report.edition and not g.pairLog.error
        t=g.pairLog.rows[len(g.pairLog.rows)]
        assert t.revision==rev and t.bufferMs==ms and t.first==1 and t.gapMs==60 and t.firstStillDown
        assert t.waitMs==t.commandMs==min(ms,60) and bool(t.commandTogether)==(ms==85)
        assert t.samples[1].lag1.ms==50 and t.samples[1].lag2.frames==3 and t.samples[1].lag1.workers[1]==.037
        assert t.actions[2].name==('app.Wp03Action.cBackSlash' if ms==85 else 'app.Wp03Action.cUSlash')
    assert [r.bufferMs for r in g.pairLog.rows.values()]==[0,40,85]
    g.attack(5,".T","..");g.attack(55,"TH","TT","T.",None,"TT")
    g.attack(10,"RR","RR",None,"cRightStepSlash")
    g.advance(14)
    t=g.pairLog.rows[4]
    assert t.first==2 and t.gapMs==55 and t.waitMs==55 and t.sentTogether and t.commandTogether
    assert t.commandMs==55 and t.actions[2].name.endswith("cRightStepSlash")
    assert any(s.beforeRepair=="T." and s.repaired and s.command=="TT" for s in t.samples.values())
    g.attack(5,"TT","TT");g.attack(10,"RR","RR")
    g.attack(10,"T.","..");g.attack(30,"R.","T.");g.attack(15,".T","RT");g.attack(10,".R",".R")
    g.attack(10,"T.","..");g.attack(50,"H.","..");g.attack(50,"H.","T.");g.attack(10,"R.","R.")
    g.advance(14)
    assert g.pairLog.rows[5].gapMs==0 and g.pairLog.rows[5].waitMs==0
    assert g.pairLog.rows[6].waitMs==30 and g.pairLog.rows[6].gapMs==45 and not g.pairLog.rows[6].firstStillDown
    assert g.pairLog.rows[7].waitMs==100 and g.pairLog.rows[7].gapMs is None
    update(comboTrace=True,comboBuffer=False)
    lua.execute("""
        for _,fn in ipairs({
            function(c,h,m)m.style=1 end,function(c,h)h.sheathed=true end,
            function(c,h)h.ride=true end,function(c,h,m,v)v._SealAll=true end,
            function(c,h,m,v)v._Keys[14]._On=true end,function(c)c.owner={} end
        }) do edge(5,"T.","T.",fn) end
        diveCtrl:call("get_MergedVirtualInput")._LaggedKeys=nil
    """)
    g.attack(10,'T.','T.');g.advance(14)
    assert len(g.pairLog.rows)==8 and g.pairLog.rows[8].samples[1].lag1 is None
    for _ in range(50):
        g.attack(5,'TT','TT');g.attack(5,'RR','RR')
    g.advance(14)
    assert len(g.pairLog.rows)==48 and g.pairLog.rows[48].seq==58
    update(comboTrace=False,comboBuffer=False)
    writes=g.pairWrites
    g.attack(5,"TT","TT");g.advance(14)
    assert writes==g.pairWrites and not g.report.comboTrace
    update(comboTrace=False,comboBuffer=True,comboMs=40)
    for ms,cmd,want in ((20,".T","TT"),(40,"HT","TT"),(20,"..",".."),(20,"RT","RT"),(42,".T",".T")):
        g.attack(5,"T.","..");g.attack(ms,"HT","TT",cmd,None,want);g.attack(5,"RR","RR")
    g.attack(5,"TT","TT",".T");g.attack(5,"RR","RR")
    lua.execute("""
        for _,setup in ipairs({
            function(m)m._Keys[0]._IsSealed=true end,function(m)m._Keys[1]._IsSealed=true end,
            function(m)diveRaw._Keys[0]._On=false end,function(m)diveRaw._Keys[1]._OnTrigger=false end
        }) do
            attack(5,"T.","..");attack(20,"HT","TT",".T",nil,nil,setup);attack(5,"RR","RR")
        end
        for _,id in ipairs({2,3}) do
            local function modifier(c,h,m,v,raw)v._Keys[id]._On=true;raw._Keys[id]._On=true end
            edge(5,"T.","T.",modifier)
            diveRaw._Keys[id]=diveKey();diveVirtual._Keys[id]=diveKey();edge(5,"R.","R.")
            edge(5,"T.","..");edge(5,"H.","T.",modifier)
            diveRaw._Keys[id]=diveKey();diveVirtual._Keys[id]=diveKey();edge(5,"R.","R.")
        end
    """)
    assert not g.report.bufferError and writes==g.pairWrites
    update(comboBuffer=False,comboTrace=False)
    print("PASS: same-frame pair repair, restoration, sealed/released input and guard bypass")
    if layout.get("edition")=="Ascendance":
        # Two synthetic guard follow-ups. These test observation, not game semantics.
        g.equipped=9
        update(comboTrace=True,comboBuffer=False,schema=2,actions={"ATTACK_SP_B":"L1","DASH":"L1","BOOST_TRIGGER":"L1"})
        lua.execute("""
        local prior=sdk.get_managed_singleton
        local function arr(...)local v={...};local t={get_size=function()return #v end};for i,x in ipairs(v)do t[i-1]=x end;return t end
        local guide={_IsTrainingArea=true,call=function(self,n)
            if n=="get_CurrentActionGuideBoostParam" then
                return {ActionGuideID=999,PadKeys=arr(58,-1),PadKeyInputTypes=arr(0),ExPadKey=3,MultiInputType=0,IsBoost=true}
            end
            if n=="get_IsPlEnableTriggerBoost" then return true end
            return {WeaponType=9,ActionGuideID=-888161664,TransitionActionParams=arr(
                {ActionGuideID=-1598306688,PadKeys=arr(0,-1),PadKeyInputTypes=arr(0),MultiInputType=0})}
        end}
        sdk.get_managed_singleton=function(n)
            if n=="app.GUIManager" then return {call=function()return guide end} end
            return prior(n)
        end
        local orig=diveHunter.call
        diveHunter.call=function(self,n,...)
            if n=="get_WeaponHandling" then return {call=function()return currentMove=="cBoostGuard" end} end
            if n=="get_BaseActionController" then return {call=function()return {
                get_type_definition=function()return {get_full_name=function()return "app.Wp09Action."..currentMove end}end,
                call=function()return 999 end}end} end
            return orig(self,n,...)
        end
        local function buttons(press)
            for _,v in ipairs({diveRaw,diveVirtual,diveCtrl:call("get_MergedVirtualInput")}) do
                for _,i in ipairs({2,3,9,58}) do
                    local k=diveKey();k._OnTrigger=press and i~=2;k._On=i==2 or press;v._Keys[i]=k
                end
            end
        end
        buttons(true);guide._IsTrainingArea=false;attack(5,"..","..",nil,"cGuard")
        guide._IsTrainingArea=true;attack(5,"..","..",nil,"cGuard")
        buttons(false);attack(20,"..","..",nil,"cBoostGuard")
        attack(10,"T.","T.",nil,"cGuard");attack(25,"R.","R.",nil,"cChangeSwordToAxeAttack")
        for i=0,13 do
            equipped=i
            attack(10,"T.","T.",nil,"cGuard")
            attack(10,"R.","R.",nil,"cEnd")
        end
        equipped=9
        diveHunter.sheathed=true
        attack(10,"..","..",nil,"cIdle")
        edge(5,"..","..",function(c,h,m,v,raw)
            h.sheathed=true
            for _,x in ipairs({v,raw}) do
                for _,id in ipairs({54,55}) do x._Keys[id]._OnTrigger=true;x._Keys[id]._On=true end
            end
        end)
        for _,x in ipairs({diveVirtual,diveRaw})do x._Keys[54]=diveKey();x._Keys[55]=diveKey()end
        sdk.get_managed_singleton=prior;diveHunter.call=orig
        for _,v in ipairs({diveRaw,diveVirtual,diveCtrl:call("get_MergedVirtualInput")})do v._Keys[2]=diveKey() end
        """)
        g.advance(14)
        assert not g.pairLog.error and len(g.pairLog.guides)==17,g.pairLog.error
        assert not g.pairLog.guides[17].drawn and g.pairLog.guides[17].samples[1].raw[6:8]=='TT'
        assert [g.pairLog.guides[i+3].wp for i in range(14)]==list(range(14))
        assert not g.pairLog.guides[3].transitions and g.pairLog.guides[12].transitions and not g.pairLog.guideError
        guard1,guard2=g.pairLog.guides[1],g.pairLog.guides[2]
        assert guard1.bindings.BOOST_TRIGGER=='L1' and guard1.guideId==-888161664
        assert guard1.transitions[1].pad[1]==0 and guard1.boost.pad[1]==58 and guard1.boost.extra==3 and guard1.IsPlEnableTriggerBoost
        assert guard1.samples[1].raw==guard1.samples[1].command=="H..TTT"+"."*10
        assert guard1.samples[2].triggerSuccess and guard2.samples[1].command=="HT"+"."*14
        assert guard1.actions[2].name.endswith("cBoostGuard") and guard2.actions[2].name.endswith("cChangeSwordToAxeAttack")
        g.equipped=3
        update(comboTrace=False,comboBuffer=False)
        print("PASS: simulated Charge Blade guard guide, raw and command inputs, actions and training restriction")
    print("PASS: attack log off/40/85, native lag, both orders, action changes, solo delay, guards, bounded retention",g.report.edition)

    action=dict(title="test",on=True,keep=False,scope="all",phase="drawn",input=["L3"],output=["ATTACK_00","ATTACK_01"])
    update(routes=[action])
    assert g.report.routeCount==1 and not g.report.routeMissing and not g.report.bufferError
    lua.execute("""
    function mapped(source,expect,option)
        time=time+.012
        local c,h,m,v,raw=diveCtrl,diveHunter,diveManager,diveVirtual,diveRaw
        local function put(id,flag)
            for _,keys in ipairs({v._Keys,raw._Keys}) do
                local k=diveKey()
                keys[id]=k
                k._On=flag=="T" or flag=="H";k._RawOn=k._On;k._OnTrigger=flag=="T"
                k._OffTrigger=flag=="R";k._AnalogValue=k._On and 1 or 0
            end
        end
        for i=0,85 do put(i,source[i]) end
        if option then option(c,h,m,v,raw) end
        preChord({[2]=c})
        for id,flag in pairs(expect) do
            assert(diveFlags(v._Keys[id])==flag, id.." got "..diveFlags(v._Keys[id]).." expected "..flag.." "..tostring(report.bufferError))
        end
        assert(postChord(97)==97)
        for i=0,85 do
            assert(diveFlags(v._Keys[i])==(source[i] or ".") and diveFlags(raw._Keys[i])==(source[i] or "."))
        end
        c.owner=nil;h.sheathed=false;h.ride=false;m.style=2;v._SealAll=false
    end
    mapped({[10]="T"},{[0]="T",[1]="T",[10]="."})
    mapped({[10]="H"},{[0]="H",[1]="H",[10]="."})
    mapped({[10]="R"},{[0]="R",[1]="R"})
    for _,fn in ipairs({
        function(c,h)h.sheathed=true end, function(c,h)h.ride=true end,
        function(c,h,m)m.style=1 end, function(c,h,m,v)v._SealAll=true end,
        function(c,h,m,v)v._Keys[1]._IsSealed=true end,
        function(c)c.owner={} end
    }) do mapped({[10]="T"},{[0]=".",[10]="T"},fn) end
    mapped({[10]="T",[14]="H"},{[0]=".",[10]="T"})
    """)
    # Replay the same cases against both PAD enums. mapped also checks
    # that all original virtual and physical flags are restored on return.
    update(schema=2,actions={"CAMERA_RESET":"NONE","PT_CALL":"NONE"})
    assert g.report.state=="active" and g.report.actions.CAMERA_RESET.physical=="NONE",g.report.note
    assert g.report.actions.PT_CALL.physical=="NONE"
    update(schema=2,actions={"PT_CALL":"UP","CAMERA_RESET":"R3"})
    assert g.report.actions.CAMERA_RESET.physical=="R3" and g.report.actions.PT_CALL.physical=="UP",g.report.note
    for banned in ["UI_DECIDE","UI_CANCEL","ITEM_SLIDER_OPEN","MAP_CHANGE"]:
        bad=update(schema=2,actions={banned:"NONE"})
        assert g.report.rejectedRevision==bad
    for key in ["F12","F25","H1234ABCD.129","EDGE_BAD"]:
        bad=update(routes=[dict(action,input=[key])])
        assert g.report.rejectedRevision==bad
    bad=update(routes=[dict(action,output=["ITEM_SLIDER_OPEN","DODGE"])])
    assert g.report.rejectedRevision==bad
    wheelRule=dict(action,input=["L3","R1"],output=["ITEM_SLIDER_OPEN"],phase="both")
    update(routes=[wheelRule])
    assert g.report.routeCount==1 and not g.report.routeMissing,g.report.note
    lua.execute("""
        mapped({[10]="T"},{[14]=".",[10]="T"})
        mapped({[10]="H",[0]="T"},{[14]="T",[10]=".",[0]="."})
        mapped({[10]="H",[0]="H"},{[14]="H",[10]=".",[0]="."})
        mapped({[10]="R",[0]="H"},{[14]="R",[0]="."})
        mapped({[0]="H"},{[14]=".",[0]="."})
        mapped({[0]="R"},{[14]=".",[0]="."})
        mapped({[0]="T"},{[14]=".",[0]="T"})
        mapped({[10]="T",[0]="T"},{[14]="T"},function(c,h) h.sheathed=true end)
        mapped({},{[14]="R"},function(c,h) h.sheathed=true end)
        reframework={is_key_down=function(self,n) assert(n==124);return keyF end}
        local load=json.load_file
        json.load_file=function(path)
            if path=="WildsInputManager.paddles.json" then return packet end
            return load(path)
        end
    """)
    update(routes=[dict(action,input=["F13"])])
    lua.execute("""
        keyF=true;tick();mapped({},{[0]="T",[1]="T"},function(c,h,m)m.style=1 end)
        tick();mapped({},{[0]="H"})
        keyF=false;tick();mapped({},{[0]="R"})
    """)
    for code in ("EDGE_L","EDGE_R","H1234ABCD.17"):
        revision=update(routes=[dict(wheelRule,input=[code])])
        g.packet=lua.table_from(dict(edition=g.report.edition,revision="wrong",seq="1",down="|"+code+"|"))
        lua.execute('tick();mapped({},{[14]="."})')
        g.packet.revision=revision
        lua.execute("""
            packet.seq="2";tick();mapped({},{[14]="T"})
            tick();mapped({},{[14]="H"})
            packet.seq="3";packet.down="";tick();mapped({},{[14]="R"})
        """)
        g.packet.down="|"+code+"|"
        lua.execute("""
            packet.seq="4";tick();mapped({},{[14]="T"})
            for i=1,4 do time=time+.08;tick();mapped({},{[14]=i<4 and "H" or "R"}) end
            tick();mapped({},{[14]="."})
        """)
        g.packet.presses=lua.table_from({code:0})
        lua.execute('packet.down="";packet.seq="5";tick();mapped({},{[14]="."})')
        g.packet.presses[code]=1
        lua.execute('packet.seq="6";tick();mapped({},{[14]="T"});tick();mapped({},{[14]="R"})')
    update(schema=2,actions={"DASH":"E","DODGE":"E","SIT":"E"},tapDash=True,dashMs=180,diveGrace=True)
    assert g.report.dashMs==180 and not g.report.bufferError,g.report.note
    lua.execute("""
        function tapFrame(dt,src,run,evade,fn)
            time=time+(dt-12)/1000
            mapped({[7]=src,[8]=src,[9]=src},{[7]=evade,[8]=evade,[9]=run},
                function(c,h,m,v)h.sheathed=true;if fn then fn(v) end end)
        end
        tapFrame(10,"T",".",".");tapFrame(100,"H",".",".");tapFrame(79,"R",".","T");tapFrame(10,".",".","R")
        tapFrame(10,"T",".",".");tapFrame(100,"H",".",".");tapFrame(80,"H","T",".")
        tapFrame(10,"H","H",".");tapFrame(10,"R","R",".");tapFrame(10,".",".",".")
        tapFrame(10,"T",".",".");tapFrame(10,"H","H","H",function(v)v._SealAll=true end)
        tapFrame(10,"R",".",".")
        tapFrame(10,"T",".",".");tapFrame(300,"R",".",".")
    """)
    for mode in ('hold','toggle'):
        update(schema=2,actions={"DASH":"E","DODGE":"E","SIT":"E"},tapDash=True,dashMs=180,
               wheelMode=mode,itemBar={"ITEM_RIGHT":"NONE"})
        assert not g.report.barError and g.report.itemBar.ITEM_RIGHT=="NONE",(g.report.barError,g.report.note,g.report.rejection)
        g.toggle=mode=='toggle'
        lua.execute("""
            local function run(dt,src,wheel,run)
                time=time+(dt-12)/1000
                mapped({[7]=src,[8]=src,[9]=src,[14]=wheel},{[7]=".",[8]=".",[9]=run},
                    function(c,h)h.sheathed=true end)
            end
            local open=toggle and "." or "H"
            local close=toggle and "T" or "R"
            run(10,"T",".",".");run(100,"H",".",".");run(90,"H",".","T")
            run(10,"H","T","H");run(12,"H",toggle and "R" or "H","H");run(12,"H",open,"H")
            run(10,"H",close,"H");run(10,"H",toggle and "R" or ".","H");run(10,"R",".","R")
            run(10,".","T",".");run(12,"T",toggle and "R" or "H",".");run(12,"R",open,".")
            run(10,"T",open,".");run(100,"H",open,".");run(90,"H",open,"T")
            run(10,"R",open,"R");run(10,".",close,".")
        """)
    print("PASS: sprint before and after radial, hold and toggle, no late dodge",g.report.edition)
    update(schema=2,actions={"DASH":"E","DODGE":"E","SIT":"E"})
    assert g.report.dashMs==0
    update(routes=[action])
    print("PASS: unbinding, radial chords, F13, Edge and HID relay, tap/hold",g.report.edition)
    scoped=dict(action,keep=True,scope="wp03",output=["ATTACK_00","ATTACK_01","@R2"])
    multi=dict(action,input=["L3","R1","L1"],output=["DODGE"])
    update(routes=json.loads(json.dumps([action,scoped,multi])))
    assert g.report.routeCount==3 and not g.report.routeMissing,(g.report.routeCount,g.report.note,g.report.rejectedRevision,g.report.rejection,g.report.bufferError,g.report.routeMissing)
    lua.execute("""
    mapped({[10]="T"},{[0]="T",[1]="T",[2]="T",[10]="T"})
    mapped({[10]="H",[0]="H",[1]="T"},{[0]=".",[1]=".",[7]="T",[10]="."})
    mapped({},{[7]="R"})
    """)
    # Physical Xbox 360 inputs on the unmodified layout, not named-action aliases.
    chord=["@R1","@N","@E","@R2","@L2"]
    for size in (3,4,5):
        for keep in (False,True):
            update(bindings=dict(zip(keys,keys)),style=4,share=False,routes=[dict(action,keep=keep,output=chord[:size])])
            assert g.report.routeCount==1 and not g.report.routeMissing
            ids=[3,0,1,2,18][:size]
            for flag in "THR":
                want={k:flag for k in ids}
                if flag!="R":want[10]=flag if keep else "."
                g.mapped(lua.table_from({10:flag}),lua.table_from(want))
            lua.execute('mapped({[10]="T"},{[0]=".",[1]=".",[10]="T"},function(c,h,m,v)v._Keys[%d]._IsSealed=true end)'%ids[-1])
    for bad in ([dict(action,output=chord+["@S"])],[dict(action,input=["L3","R3","R1","R2"])]):
        assert update(routes=bad)==g.report.rejectedRevision
    print("PASS: LSB to 3/4/5 simultaneous buttons, hold/release, source policy and bounds",g.report.edition)
    for bad in ([action,action],[dict(action,input=['LU'])],[dict(action,output=['UI_DECIDE'])],[dict(action,output=['DODGE']*2)]):
        assert update(routes=bad)==g.report.rejectedRevision
    update(routes=[dict(action,phase='free')])
    lua.execute('mapped({[10]="T"},{[0]="T"},function(c,h)h.sheathed=true end)')
    update(routes=[])
    lua.execute('mapped({[10]="T"},{[0]=".",[10]="T"})')
    # Same physical input for the two independent game actions on View / Back / Minus.
    cfgwheel=dict(bindings=dict(zip(keys,keys)),actions={"ITEM_SLIDER_OPEN":"CREATE"},style=1,share=False,wheelMode="split")
    update(**cfgwheel)
    assert g.report.wheelMode=="split" and g.report.wheelMs==180 and not g.report.bufferError
    lua.execute("""
    function wheel(dt,src,want,opt)
        time=time+(dt-12)/1000
        local source={[14]=src:sub(1,1),[34]=src:sub(2,2)}
        local expect={[14]=want:sub(1,1),[34]=want:sub(2,2)}
        -- All four faces, the d-pad actions and camera axes must pass through.
        for _,i in ipairs({0,1,7,31,40,42,43,48,72,73,74,75}) do source[i]="H";expect[i]="H" end
        mapped(source,expect,opt)
    end
    wheel(10,"TT","..");wheel(100,"HH","..");wheel(79,"RR",".T");wheel(10,"..",".R")
    wheel(10,"TT","..");wheel(100,"HH","..");wheel(80,"HH","T.");wheel(20,"HH","H.")
    wheel(12,"RR","R.");wheel(12,"..","..")
    wheel(10,"TT","..");wheel(100,"HH","..");wheel(80,"RR","T.");wheel(10,"..","R.")
    wheel(10,"TT","..");wheel(250,"HH","..");wheel(10,"RR","..")
    wheel(10,"TT","..");wheel(10,"HH","HH",function(c,h,m,v)v._SealAll=true end)
    wheel(10,"RR","..")
    wheel(10,"TT","TT",function(c,h,m)m.style=1 end)
    wheel(10,"TT","TT",function(c)c.owner={} end)
    wheel(10,"TT","..")
    """)
    update(**cfgwheel,wheelMs=500)
    assert g.report.wheelMs==500
    lua.execute('wheel(10,"RR","..");wheel(10,"TT","..");for i=1,4 do wheel(100,"HH","..") end;wheel(100,"HH","T.");wheel(15,"RR","R.")')
    for bad in (90,181,510,"180",False):
        assert update(wheelMs=bad)==g.report.rejectedRevision
    assert update(wheelMode='invalid')==g.report.rejectedRevision
    update(wheelMode="split",share=True)
    lua.execute("""
        wheel(1,"T.","..");wheel(10,"R.",".T");wheel(10,".T",".T")
        wheel(1,"T.","..");wheel(10,"RT",".T");wheel(10,".H",".H")
        local function sealed(c,h,m,v)v._Keys[34]._IsSealed=true end
        wheel(1,"T.","..",sealed);wheel(100,"H.","..",sealed);wheel(80,"H.","T.",sealed)
        wheel(10,"R.","R.",sealed)
        wheel(1,"T.","..",sealed);wheel(10,"R.","..",sealed)
    """)
    tap=dict(cfgwheel,wheelMode="tapWheel")
    update(**tap)
    assert g.report.wheelMode=="tapWheel" and g.report.wheelMs==1000 and not g.report.bufferError
    lua.execute("""
        function waitMap(n)
            for i=1,n do wheel(100,"HH","..") end
        end
        -- Tap toggles immediately on release. Keep the native wheel held hands-free.
        wheel(10,"TT","..");wheel(35,"RR","T.");wheel(5,"..","H.");wheel(100,"..","H.")
        wheel(10,"TT","R.");wheel(15,"RR","..");wheel(15,"..","..")
        -- 999 ms is still a tap. A hold from an open wheel closes it first.
        wheel(10,"TT","..");waitMap(9);wheel(99,"RR","T.");wheel(10,"..","H.")
        wheel(10,"TT","R.");waitMap(9);wheel(100,"HH",".T");wheel(10,"HH",".R")
        waitMap(4);wheel(10,"RR","..");wheel(10,"..","..")
        -- Closed to map, with no wheel frame, even on release at the boundary.
        wheel(10,"TT","..");waitMap(9);wheel(100,"RR",".T");wheel(12,"..",".R")
        wheel(10,"TT","..");waitMap(9);wheel(100,"HH",".T");wheel(10,"RR",".R")
        wheel(10,"TT","..");waitMap(5);wheel(200,"HH","..");wheel(10,"RR","..")
        wheel(10,"TT","..");wheel(10,"RR","T.");wheel(10,"..","..",function(c,h,m,v)v._SealAll=true end)
        wheel(12,"..","..")
        wheel(10,"TT","TT",function(c,h,m)m.style=1 end)
        wheel(10,"TT","TT",function(c)c.owner={} end)
        wheel(10,"TT","..");waitMap(9)
        wheel(100,"H.","..",function(c,h,m,v)v._Keys[34]._IsSealed=true end)
        wheel(10,"RR","..")
        wheel(10,"TT","..");waitMap(4)
    """)
    for threshold in (500,850,1500):
        update(**tap,mapHoldMs=threshold,wheelMs=280)
        assert g.report.wheelMs==threshold
        g.wheel(10,"RR","..")
        g.wheel(10,"TT","..")
        g.waitMap((threshold-1)//100)
        g.wheel(threshold%100 or 100,"HH",".T")
        g.wheel(15,"HH",".R")
        g.wheel(10,"RR","..")
    for bad in (450,510,1550,"1000",False):
        assert update(**tap,mapHoldMs=bad)==g.report.rejectedRevision
    update(**tap,comboBuffer=True,diveGrace=True,routes=[action])
    lua.execute("""
        wheel(12,"TT","..");wheel(12,"RR","T.")
        mapped({[10]="T"},{[0]=".",[14]="H",[10]="T"})
        wheel(12,"..","H.")
    """)
    update(**tap,enabled=False)
    lua.execute('wheel(10,"..","..");wheel(10,"TT","TT");wheel(10,"RR","RR")')
    print("PASS: tap wheel, second press, map hold, timing boundaries, guards and disable",g.report.edition)
    update(wheelMode="toggle",comboBuffer=True,diveGrace=True,routes=[action])
    assert g.report.wheelMode=="toggle" and not g.report.bufferError
    lua.execute("""
        wheel(1,"T.","T.");wheel(10,"H.","H.");wheel(10,"R.","H.")
        mapped({[10]="T"},{[0]=".",[14]="H",[10]="T"})
        wheel(10,"..","H.");wheel(10,"T.","R.");wheel(10,"H.","..");wheel(10,"R.","..")
        wheel(1,"T.","T.");wheel(10,"R.","H.");wheel(200,"..","..")
        wheel(1,"T.","T.");wheel(10,"R.","H.");wheel(10,"..","..",function(c,h,m,v)v._SealAll=true end)
        wheel(10,"..","..");wheel(10,"T.","T.");wheel(10,"R.","H.")
    """)
    update(wheelMode="hold")
    lua.execute('wheel(12,"..","..");wheel(1,"T.","T.");wheel(10,"R.","R.")')
    print("PASS: split timing, toggle, input isolation, stale holds and restoration",g.report.edition)
    print('PASS: simultaneous outputs, trigger priority, source policy, weapon, phase, guards and removal',g.report.edition)
    print('PASS: frame pairing, tap release, restoration, input guards, hot reload and fault handling',g.report.edition)
buffer_cases(basecfg)
def betaCase(c):
    g.equipped=None
    g.tick=None
    g.report=None
    g.cfg=lua.table_from(c,recursive=True)
    lua.execute(shim)
    if c.get('wheelMode') in ('split','toggle','tapWheel'):
        lua.execute("""
        local find=sdk.find_type_definition
        sdk.find_type_definition=function(n)
            if n=="app.cPlayerCommandController" or n=="ace.cKeyBase" then return {get_method=function(self,k)return k end} end
            return find(n)
        end
        thread={get_hook_storage=function()return {} end}
        sdk.hook=function(method,before,after)assert(method=="mergeAndUpdateInput")end
        """)
    lua.execute(program)
    lua.execute('if tick then for i=1,750 do time=i/10;tick() end end')
    return g.report
example=json.loads((base/'data/WildsInputManager.json').read_text(encoding='utf-8-sig'))
checked=betaCase(example)
assert checked.state=='active' and checked.rechecked and checked.actions.ITEM_SLIDER_OPEN.physical=='CREATE'
def exported_presets(edition):
    if len(sys.argv)<2: return
    for style in range(1,6):
        path=pathlib.Path(sys.argv[1])/f'new-{edition}-{style}.json'
        layout=json.loads(path.read_text(encoding='utf-8-sig'))
        if edition==0 and style==3:
            assert all(layout[k]==v for k,v in example.items()),'bundled example differs from editor'
        assert not layout.get('turns') and not layout.get('weapons')
        result=betaCase(layout)
        assert result.state=='active' and result.rechecked,(style,result.note)
        ps=style in [3,4]
        assert result.wheelMode==('toggle' if ps else 'tapWheel') and not result.bufferError
        assert result.wheelMs==(0 if ps else 1000)
        for action,key in dict(ATTACK_00='R1',ATTACK_01='N',ATTACK_SP_B='L1',
                               DASH='L1',CAMERA_RESET='E',PT_CALL_KEEP='E',
                               ITEM='W',DODGE='S',DASH_TOGGLE='L3',PT_DISMOUNT='S',WEAPON_OFF='W',
                               PT_CALL='UP',
                               ITEM_SLIDER_OPEN='CREATE').items():
            actual=result.actions[action].physical if result.actions[action] else result.unchanged[action]
            assert actual==key,(edition,style,action,actual)
        if edition==1:
            assert result.unchanged.BOOST_WEAPON_OFF=='R1' and result.unchanged.BOOST_WEAPON_OFF_DASH=='R1'
            for key in ('BOOST_TRIGGER',):
                row=result.actions[key]
                assert row.physical=='L1' and row.icon==result.actions.ATTACK_SP_B.icon,(style,key,row)
                assert row.icon!=result.actions.ATTACK_00.icon
            assert result.unchanged.BOOST_ONOFF_L=='L3' and result.unchanged.BOOST_ONOFF_R=='R3'
        else:
            assert not any(key.startswith('BOOST_') for key in layout['actions'])
        assert result.unchanged.FACILITY=='S' and result.unchanged.UI_DECIDE=='S'
        if style in [3,4]:
            assert result.actions.MAP_CHANGE.physical=='TOUCH'
        else:
            g.check_native_map()
        print('PASS: exported preset',edition,style)
exported_presets(0)
b=copy.deepcopy(basecfg);b.update(edition="Ascendance",share=True)
assert betaCase(b).state=='error'
obs=json.loads((root/'asc-original.json').read_text(encoding='utf-8-sig'))
betaNames=json.loads((root/'WIM_Asc_PAD.json').read_text(encoding='utf-8-sig'))
enums={v:k for k,v in betaNames.items()}
compare_defaults(obs,enums)
g.names=lua.table_from(enums);g.playerCount=86
g.player=lua.table_from(table('Player'),recursive=True)
g.ui=lua.table_from(table('UI'),recursive=True)
assert betaCase(basecfg).state=='error'
exported_presets(1)
hot_cases(b)
bar_cases(b)
buffer_cases(b)
r=betaCase(b)
assert r.state=='active' and r.checked==29 and r.rechecked and r.uiEntries==521,r.note
assert r.unchanged.PT_GLIDE_JUMP=='E' and r.actions.PT_DISMOUNT.physical=='W'
for i in range(86):
    c=copy.deepcopy(b)
    c['actions']={enums[i]:'CREATE' if i%2 else 'LR'}
    r=betaCase(c)
    if i in (30,59,76,77):
        assert r.state=='error',i
        continue
    assert r.state=='active' and r.uiEntries==521 and r.rechecked,(i,r.note)
    assert r.actions[enums[i]].physical==c['actions'][enums[i]]
print("PASS: both editions, 4 axes, 82 Ascendance overrides, 4 protected slots, 521 UI entries, misrouted profiles rejected")

