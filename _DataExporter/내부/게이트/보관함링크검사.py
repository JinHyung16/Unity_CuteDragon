# -*- coding: utf-8 -*-
import os, re, sys, io, collections

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
def _vault():
    p = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'CLAUDE.md')
    with open(p, encoding='utf-8-sig') as f:
        m = re.search(r'^볼트 경로:[ \t]*(\S.*?)[ \t]*$', f.read(), re.M)
    return os.path.join(m.group(1).strip('`"'), '10 프로젝트', 'DragonGirls') if m else ''


VAULT = _vault()
if not VAULT:
    sys.exit('CLAUDE.md 의 「볼트 경로:」 가 비어 있다')

VAULT_ROOT = os.path.dirname(os.path.dirname(VAULT))
MEMORY = os.path.expanduser(os.path.join('~', '.claude', 'projects', 'C--jinhyeong-project-Unity-CuteDragon', 'memory'))
SKIP_DIRS = {'APK', '.obsidian', '.git', '.trash', '_도구'}
VAULT_TOPS = ('구현/', '결정/', '기획/', '작업/', '레퍼런스/', '세션/')
LINK = re.compile(r'!?\[\[([^\]|#]+)(?:#[^\]|]*)?(?:\\?\|[^\]]*)?\]\]')
TICK = re.compile(r'`([^`\n]+)`')
SEC = re.compile(r'!?\[\[([^\]|#]+)(?:#[^\]|]*)?(?:\\?\|[^\]]*)?\]\]((?:[ \t]*「[^」\n]+」)+)')
HEAD = re.compile(r'^#{1,6}[ \t]+(.+?)[ \t]*$', re.M)
CELL = re.compile(r'(?<=\|)[ \t]*([^|\n]+?)[ \t]*(?=\|)')
BOLD = re.compile(r'\*\*([^*\n]+)\*\*')
OUT_PATH = re.compile(r'(?<![\w/])(?:' + '|'.join(re.escape(t) for t in VAULT_TOPS) + r')[^`\n」)]*')
GNUM = re.compile(r'(?<![A-Za-z0-9_])G\d+(?![A-Za-z0-9_])')
QA_LIST = 'QA 리스트.md'

if hasattr(sys.stdout, 'reconfigure'):
    sys.stdout.reconfigure(encoding='utf-8')


def walk(base):
    for d, ds, fs in os.walk(base):
        ds[:] = [x for x in ds if x not in SKIP_DIRS]
        for f in fs:
            yield os.path.join(d, f)


def read(p):
    with io.open(p, encoding='utf-8', errors='ignore') as f:
        return f.read()


def rel(p, base):
    return os.path.relpath(p, base).replace('\\', '/')


notes = {}
for p in walk(VAULT):
    if p.endswith('.md'):
        notes[rel(p, VAULT)] = p
by_name = collections.defaultdict(list)
for r in notes:
    by_name[os.path.splitext(os.path.basename(r))[0]].append(r)
inside_files = {os.path.basename(p) for p in walk(VAULT)}
apk_files = set()
for d, ds, fs in os.walk(VAULT):
    ds[:] = [x for x in ds if x not in ('.obsidian', '.git', '.trash')]
    if os.sep + 'APK' in d:
        apk_files.update(fs)
outside_files = {os.path.basename(p) for p in walk(VAULT_ROOT) if not os.path.abspath(p).startswith(VAULT + os.sep)}
memory_names = {os.path.splitext(f)[0] for f in os.listdir(MEMORY)} if os.path.isdir(MEMORY) else set()
for pointer in ('AGENTS', 'CLAUDE'):
    by_name.pop(pointer, None)
shared_names = {os.path.splitext(os.path.basename(p))[0] for p in walk(VAULT_ROOT) if p.endswith('.md')}

errors, warns = [], []
incoming = collections.Counter()

for name, rels in by_name.items():
    if len(rels) > 1:
        errors.append(f'이름 겹침 [[{name}]]: ' + ', '.join(rels))

for r, p in notes.items():
    for m in LINK.finditer(read(p)):
        target = m.group(1).strip().rstrip('\\')
        base = os.path.basename(target)
        if base in by_name:
            if by_name[base][0] != r:
                incoming[by_name[base][0]] += 1
        elif base in inside_files or base in shared_names:
            continue
        elif base in apk_files:
            warns.append(f'{r}: [[{target}]] git 에 안 올라가는 APK 폴더 그림이다, 첨부/ 로 복사하면 다른 PC 에서도 보인다')
        elif base in outside_files:
            warns.append(f'{r}: [[{target}]] 첨부가 DragonGirls 폴더 밖에 있다')
        else:
            errors.append(f'{r}: [[{target}]] 없는 대상')

heads = {}


def headings(name):
    if name not in heads:
        t = read(notes[by_name[name][0]])
        heads[name] = {plain(h) for h in HEAD.findall(t) + CELL.findall(t) + BOLD.findall(t)}
    return heads[name]


def plain_text(name):
    return re.sub(r'[*`]', '', read(notes[by_name[name][0]]))


def plain(s):
    return re.sub(r'[*`]', '', s).strip().rstrip('.')


def has_section(name, s):
    hs = headings(name)
    for part in s.split(' ~ '):
        key = plain(part)
        if key not in hs and not any(h.startswith(key + ' ') for h in hs) and key not in plain_text(name):
            return False
    return True


def check_sections(label, text):
    for m in SEC.finditer(text):
        target = m.group(1).strip().rstrip('\\')
        if target not in by_name:
            continue
        for s in re.findall(r'「([^」\n]+)」', m.group(2)):
            if not has_section(target, s):
                errors.append(f'{label}: [[{target}]] 「{s}」 그 낱장에 이 제목의 절이 없다')


def check_gnum(label, text):
    for m in GNUM.finditer(TICK.sub('', text)):
        errors.append(f'{label}: {m.group(0)} QA 리스트 밖에서 G 번호로 항목을 가리킨다')


def check_outside(label, text):
    for m in OUT_PATH.finditer(text):
        errors.append(f'{label}: {m.group(0).strip()} 보관함 바깥에서 보관함 경로를 쓴다, [[낱장 이름]] 으로 가리킨다')
    for m in TICK.finditer(text):
        name = os.path.splitext(os.path.basename(m.group(1).strip()))[0]
        if name in by_name:
            errors.append(f'{label}: `{m.group(1)}` 보관함 낱장을 백틱으로 가리킨다, [[{name}]] 으로 가리킨다')


def body(text):
    if text.startswith('---'):
        parts = text.split('---', 2)
        if len(parts) == 3:
            return parts[2]
    return text


for r, p in notes.items():
    t = read(p)
    check_sections(r, t)
    if os.path.basename(r) != QA_LIST:
        check_gnum(r, t)

ALLOWED_TOPS = {'구현', '결정', '기획', '작업', '레퍼런스', '세션', '첨부'}
LAYER_BY_PLACE = (('기획/분석/', {'실측'}), ('기획/', {'기획'}), ('구현/함정/', {'함정'}), ('레퍼런스/', {'레퍼런스'}),
                  ('결정/', {'결정'}), ('구현/', {'방법', '원칙', '실측'}), ('세션/', {'방법', '원칙', '실측'}))
for name in os.listdir(VAULT):
    if os.path.isdir(os.path.join(VAULT, name)) and name not in ALLOWED_TOPS and name not in SKIP_DIRS:
        errors.append(f'{name}/: 원칙 「낱장의 자리」 표에 없는 폴더다')
for r, p in notes.items():
    for place, layers in LAYER_BY_PLACE:
        if r.startswith(place):
            m = re.search(r'^층:\s*(\S+)', read(p), re.M)
            if not m or m.group(1) not in layers:
                errors.append(f'{r}: 이 자리의 층은 {"/".join(sorted(layers))} 여야 한다')
            break

entry = 'DG 보관함 입구.md'
NO_INCOMING = {'DragonGirls 경로.md', 'AGENTS.md', 'CLAUDE.md', 'DragonGirls.md', '아이디어 낙서장.md'}
for r in notes:
    if r != entry and r not in NO_INCOMING and incoming[r] == 0:
        errors.append(f'{r}: 들어오는 링크가 없다')


def check_paths(label, text):
    for m in TICK.finditer(text):
        s = m.group(1).strip()
        if s.startswith('bc/'):
            errors.append(f'{label}: `{s}` 옛 접두 bc/, 지금은 skills/')
            continue
        if not s.startswith(VAULT_TOPS) or '<' in s or '*' in s:
            continue
        for part in s.split(' · '):
            part = part.strip()
            if part.startswith(VAULT_TOPS) and not os.path.exists(os.path.join(VAULT, part)):
                errors.append(f'{label}: `{part}` 보관함에 없다')


def check_links(label, text, allow_memory):
    for m in LINK.finditer(text):
        target = m.group(1).strip().rstrip('\\')
        if target in by_name or (allow_memory and target in memory_names):
            continue
        errors.append(f'{label}: [[{target}]] 없는 대상')


claude_md = os.path.join(ROOT, 'CLAUDE.md')
if os.path.exists(claude_md):
    check_paths('CLAUDE.md', read(claude_md))
agents_md = os.path.join(ROOT, 'AGENTS.md')
if os.path.exists(agents_md):
    t = read(agents_md)
    check_paths('AGENTS.md', t)
    check_links('AGENTS.md', t, False)
    check_sections('AGENTS.md', t)
    check_gnum('AGENTS.md', t)
    check_outside('AGENTS.md', t)
agents = os.path.join(ROOT, '.claude', 'agents')
if os.path.isdir(agents):
    for f in os.listdir(agents):
        if f.endswith('.md'):
            t = read(os.path.join(agents, f))
            check_paths(f'agents/{f}', t)
            check_links(f'agents/{f}', t, False)
            check_sections(f'agents/{f}', t)
            check_gnum(f'agents/{f}', t)
            check_outside(f'agents/{f}', body(t))
if os.path.isdir(MEMORY):
    for f in sorted(os.listdir(MEMORY)):
        if f.endswith('.md'):
            t = read(os.path.join(MEMORY, f))
            check_paths(f'memory/{f}', t)
            check_links(f'memory/{f}', t, True)
            check_sections(f'memory/{f}', t)
            check_gnum(f'memory/{f}', t)
            check_outside(f'memory/{f}', body(t))
    index = read(os.path.join(MEMORY, 'MEMORY.md')) if os.path.exists(os.path.join(MEMORY, 'MEMORY.md')) else ''
    for n in sorted(memory_names - {'MEMORY'}):
        if f'({n}.md)' not in index:
            errors.append(f'memory/MEMORY.md: {n}.md 색인 줄이 없다')
    for n in re.findall(r'\(([^()]+)\.md\)', index):
        if n not in memory_names:
            errors.append(f'memory/MEMORY.md: {n}.md 파일이 없다')

if '--only' in sys.argv:
    target = os.path.abspath(sys.argv[sys.argv.index('--only') + 1])
    stem = os.path.splitext(os.path.basename(target))[0]
    keys = [os.path.basename(target)]
    if target.startswith(VAULT + os.sep):
        keys += [rel(target, VAULT), f'[[{stem}]]']
    keys = tuple(keys)
    warns = [w for w in warns if any(k in w for k in keys)]
    errors = [e for e in errors if any(k in e for k in keys)]
    for line in warns + errors:
        print(line, file=sys.stderr)
    sys.exit(2 if errors else 0)

for w in warns:
    print('WARNING ' + w)
for e in errors:
    print('ERROR ' + e)
print(f'낱장 {len(notes)}, 메모리 {len(memory_names)}, 경고 {len(warns)}, 오류 {len(errors)}')
sys.exit(1 if errors else 0)
