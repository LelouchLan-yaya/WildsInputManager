"""Offline regression against controller rows observed from this local game version."""
import json,sys,random,pathlib
root=pathlib.Path(__file__).resolve().parent
sys.path.insert(0,str(root/'lib'))
from lupa.lua54 import LuaRuntime
base=root.parent/'dist'/'reframework'
program=(base/'autorun/WildsInputManager.lua').read_text(encoding='utf-8-sig')
cfg=json.loads((base/'data/WildsInputManager.json').read_text(encoding='utf-8-sig'))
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
basecfg=json.loads((base/'data/WildsInputManager.json').read_text(encoding='utf-8-sig'))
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
    sdk.hook=function(method,before,after)
     count=count+1;assert(method=="mergeAndUpdateInput" and count==1)
     preChord=before;postChord=after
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
    update(comboBuffer=True)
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
        assert(diveFlags(v._Keys[7])==evade and diveFlags(raw._Keys[9])==run)
        postChord(1)
        assert(diveFlags(v._Keys[9])==run and v._Keys[9]._RawOn==v._Keys[9]._On)
        h.sheathed=false;h.ride=false;m.style=2;v._SealAll=false;v._Keys[14]._On=false
        v._Keys[0]._OnTrigger=false
    end
    slide(5,"R","T","R")
    slide(10,"T",".","T");slide(10,"H",".","H");slide(10,"R",".","H")
    slide(85,".","T","H");slide(10,".","H","R");slide(5,".",".",".")
    slide(10,"H",".","H");slide(10,"R","T","H");slide(10,".",".","R")
    slide(10,"H",".","H");slide(10,"R",".","H");slide(119,".",".","H")
    slide(1,".","T","R");slide(1,".","T",".")
    slide(5,"H",".","H");slide(5,"R",".","H");slide(10,"T",".","T")
    slide(10,"H","T","H");slide(5,"R",".","R")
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
    for ms in (30,120,250):
        update(comboBuffer=True,comboMs=85,diveGrace=True,diveMs=ms)
        assert g.report.diveMs==ms and g.report.comboMs==85
        g.slide(10,"H",".","H");g.slide(10,"R",".","H")
        for _ in range(ms//10-1):g.slide(10,".",".","H")
        g.slide(10,".","T","R")
        g.edge(10,"T.","..");g.edge(77,"HT","TT");g.edge(10,"RR","RR")
    for ms in (20,121,260,'120'):
        assert update(diveGrace=True,diveMs=ms)==g.report.rejectedRevision
    g.slide(5,"H",".","H");g.slide(5,"R",".","H")
    update(diveGrace=False)
    assert g.report.diveMs==0
    g.slide(5,".","T",".");g.slide(5,"H",".","H");g.slide(5,"R",".","R")
    print("PASS: sprint continuity, release, slide, expiry, guards, combo isolation, hot toggle",g.report.edition)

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
    print('PASS: simultaneous outputs, trigger priority, source policy, weapon, phase, guards and removal',g.report.edition)
    print('PASS: frame pairing, tap release, restoration, input guards, hot reload and fault handling',g.report.edition)
buffer_cases(basecfg)
def betaCase(c):
    g.equipped=None
    g.tick=None
    g.report=None
    g.cfg=lua.table_from(c,recursive=True)
    lua.execute(shim);lua.execute(program)
    lua.execute('if tick then for i=1,750 do time=i/10;tick() end end')
    return g.report
def exported_presets(edition):
    if len(sys.argv)<2: return
    for style in range(1,6):
        path=pathlib.Path(sys.argv[1])/f'new-{edition}-{style}.json'
        layout=json.loads(path.read_text(encoding='utf-8-sig'))
        assert not layout.get('turns') and not layout.get('weapons')
        result=betaCase(layout)
        assert result.state=='active' and result.rechecked,(style,result.note)
        for action,key in dict(ATTACK_00='R1',ATTACK_01='L1',ITEM='S',DODGE='W',DASH_TOGGLE='L3',
                               PT_DISMOUNT='W',ITEM_SLIDER_OPEN='CREATE' if style in [3,4] else 'E').items():
            assert result.actions[action].physical==key,(edition,style,action)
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

