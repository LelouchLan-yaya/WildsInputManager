"""Compile validated per-edition stage selectors into the standalone Lua file."""
from pathlib import Path
import json
import re
import sys

root = Path(__file__).resolve().parent.parent
lua = root / 'dist/reframework/autorun/WildsDirection.lua'
data = json.loads((root / 'src/StageTurns.json').read_bytes())
def selection(key, move, rule, fields):
    """0 hidden, 1 available manually, 2 worth trying. Never enable a move."""
    action = key.split('.')[1][1:]
    signal = rule['signal']
    # No independent choice in routine transitions, reactions and directional
    # dodge variants. Do not infer anything from the combo turn parameter.
    if re.search(r'(End|Stop|ToMove|ToStand|ToWalk|ToIdle|AfterReaction|Reaction|Land(?:Super)?|Hit|Walk|Fall[s]?Land)$|Dodge|GuardReaction|^Wp.*On$|^DownFace|^ASkill|^StepUp|IdleTo|^Guard$|^AttackCancelGuard$',action):
        return 0
    field = fields.get(key,{})
    explicit = field.get('deg',-1)
    if explicit == 0 and signal not in ('reviewAim','reviewStick'):
        return 0
    if move['mode'] == 0:
        # A non-standard entry gets no automatic recommendation. Keep
        # deliberate expansion attacks available for manual experimentation.
        attack = 'Boost' in action and move['id'] != -1 and re.search('Slash|Attack|Stab|Shot|Shoot|Swing|Charge', action)
        return int(signal != 'reviewOther' or bool(attack))
    special = re.search('Wall|Fly|Jump|Sliding|StepUp|Finish|Guard|BoostAction$',action)
    # Focus always uses the reticle, even when a class has no aim-specific method.
    # Look for native direction selection or a substantial dedicated parameter.
    native=bool(re.search(r'(?m)^(checkTurn|doUpdateNoAimTurn|turnInputDirection|getTurnTargetDir|getInputDir)$',rule.get('evidence','').replace('\\n','\n')))
    if not special and (native or explicit>=45):
        return 2
    return 1

# One generated allowlist serves the editor and the input script.
for game in ('Ascendance','Wilds'):
    model = {**json.loads((root/'src'/('MovesBeta.json' if game=='Ascendance' else 'Moves.json')).read_bytes()), **data[game]}
    for key,rule in data[game+'Combat'].items():
        rule['pick']=selection(key,model[key],rule,data[game+'Fields'])
stageFile=root/'src/StageTurns.json'
old=stageFile.read_bytes()
prefix=old[:old.index(b'"WildsCombat":')]
def section(name):
    rows=',\n'.join(json.dumps(k)+':'+json.dumps(v,ensure_ascii=False,separators=(',',':')) for k,v in data[name].items())
    return json.dumps(name)+':{\n'+rows+'\n}'
updated=prefix+(section('WildsCombat')+',\n'+section('AscendanceCombat')+'\n}\n').encode()
assert json.loads(updated)==data
if old!=updated:
    if '--check' in sys.argv:sys.exit('Selection rules out of date')
    stageFile.write_bytes(updated)

start = '-- BEGIN GENERATED STAGES'
end = '-- END GENERATED STAGES'
lines = [start, 'local stageRegistry=beta and {']
for game in ('Ascendance', 'Wilds'):
    if game == 'Wilds':
        lines.append('} or {')
    for key, row in sorted(data[game].items()):
        cat, idx, ident = (row[k] for k in ('cat', 'idx', 'id'))
        assert row['mode'] == 0 and isinstance(ident, int)
        assert 0 <= idx <= 9999 and (cat == 2 or (cat == 1 and game == 'Ascendance' and 'Boost' in key))
        assert re.fullmatch(r'wp(?:0\d|1[0-3])\.c[a-zA-Z0-9_]+\.' + str(cat) + r'\.' + str(idx), key)
        lines.append(f' ["{key}"]={{{cat},{idx},0,{ident}}},')
lines.extend(['}', 'local fieldSlots=beta and {'])
for game in ('Ascendance', 'Wilds'):
    if game == 'Wilds':
        lines.append('} or {')
    native = 'MovesBeta.json' if game == 'Ascendance' else 'Moves.json'
    model = {**json.loads((root / 'src' / native).read_bytes()), **data[game]}
    for key, row in sorted(data[game+'Fields'].items()):
        cat, idx, mode, ident, field = (row[k] for k in ('cat','idx','mode','id','field'))
        assert all(row[k] == model[key][k] for k in ('cat','idx','mode','id'))
        assert field in {'_TurnAngleMax','_MaxTurnDeg','_AttackTurnDegMax','_RotationMaxDeg','_MikiriTurnDeg',
                         '_IaiTurnDegMax','_ChargeTurnLimitDegree'}
        lines.append(f' {{"{key}",{cat},{idx},{mode},{ident},"{field}"}},')
lines.extend(['}', 'local combatSlots=beta and {'])
for game in ('Ascendance','Wilds'):
    if game == 'Wilds':
        lines.append('} or {')
    model = {**json.loads((root/'src'/('MovesBeta.json' if game=='Ascendance' else 'Moves.json')).read_bytes()), **data[game]}
    assert set(data[game+'Fields']) <= set(data[game+'Combat'])
    for key, rule in sorted(data[game+'Combat'].items()):
        assert key in model and re.fullmatch(r'wp\d\d\.c\w+(?:\.\d+\.\d+)?',key)
        field=rule.get('phase','')
        assert not field or field=='multi' or re.fullmatch(r'_\w+Phase|_Phase',field)
        if rule['pick']:
            lines.append(f' ["{key}"]="{field}",')
lines.extend(['}', end])
text = lua.read_bytes().decode('utf8')
assert text.count(start) == text.count(end) == 1
new = text[:text.index(start)] + '\n'.join(lines) + text[text.index(end)+len(end):]
if '--check' in sys.argv:
    if text != new:
        sys.exit('Stage selectors out of date. Run python dev/compile_stages.py')
elif text != new:
    lua.write_bytes(new.encode('utf8'))
