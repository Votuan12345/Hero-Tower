import sys, re
path, ids = sys.argv[1], set(sys.argv[2].split(','))
lines = open(path, encoding='utf-8').read().split('\n')
out, i, section, removed = [], 0, None, 0
def block_end(j):
    k = j + 1
    while k < len(lines) and lines[k].startswith('    '):
        k += 1
    return k
while i < len(lines):
    l = lines[i]
    m = re.match(r'^  (\w+):', l)
    if m: section = m.group(1)
    m = re.match(r'^  - (id|nodeId|fromId): (\S+)$', l)
    if m:
        e = block_end(i)
        key = m.group(2)
        to = re.search(r'toId: (\S+)', '\n'.join(lines[i:e]))
        if key in ids or (m.group(1) == 'fromId' and to and to.group(1) in ids):
            removed += 1; i = e; continue
    if section == 'nodes':
        m = re.match(r'^    - (Node_\d+)$', l)
        if m and m.group(1) in ids:
            i += 1; continue
    out.append(l); i += 1
open(path, 'w', encoding='utf-8', newline='\n').write('\n'.join(out))
print(path, 'removed blocks', removed)
