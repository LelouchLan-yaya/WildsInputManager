"""Compile validated per-edition stage selectors into the standalone Lua file."""
from pathlib import Path
import json
import re
import sys

root = Path(__file__).resolve().parent.parent
lua = root / 'dist/reframework/autorun/WildsDirection.lua'
data = json.loads((root / 'src/StageTurns.json').read_bytes())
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
        assert field in {'_MaxTurnDeg','_AttackTurnDegMax','_RotationMaxDeg','_MikiriTurnDeg',
                         '_IaiTurnDegMax','_ChargeTurnLimitDegree'}
        lines.append(f' {{"{key}",{cat},{idx},{mode},{ident},"{field}"}},')
lines.extend(['}', end])
text = lua.read_bytes().decode('utf8')
assert text.count(start) == text.count(end) == 1
new = text[:text.index(start)] + '\n'.join(lines) + text[text.index(end)+len(end):]
if '--check' in sys.argv:
    if text != new:
        sys.exit('Stage selectors out of date. Run python dev/compile_stages.py')
elif text != new:
    lua.write_bytes(new.encode('utf8'))
