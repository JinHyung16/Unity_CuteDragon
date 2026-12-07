import json, os, re, sys

def _vault():
    p = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'CLAUDE.md')
    with open(p, encoding='utf-8-sig') as f:
        m = re.search(r'^볼트 경로:[ \t]*(\S.*?)[ \t]*$', f.read(), re.M)
    return os.path.join(m.group(1).strip('`"'), '10 프로젝트', 'DragonGirls') if m else ''


VAULT = _vault()
if not VAULT:
    sys.stdout.buffer.write(json.dumps({'hookSpecificOutput': {'hookEventName': 'SessionStart', 'additionalContext': 'CLAUDE.md 의 「볼트 경로:」 가 비어 있다. 사용자에게 경로를 묻는다.'}}, ensure_ascii=False).encode('utf-8'))
    sys.exit(0)

SESSION_DIR = os.path.join(VAULT, '세션')

try:
    data = json.loads(sys.stdin.buffer.read().decode('utf-8') or '{}')
except ValueError:
    data = {}
transcript = os.path.expanduser(data.get('transcript_path') or '')
if not transcript and os.environ.get('CLAUDE_CODE_SESSION_ID'):
    transcript = os.path.expanduser(os.path.join('~', '.claude', 'projects', 'C--jinhyeong-project-Unity-CuteDragon', os.environ['CLAUDE_CODE_SESSION_ID'] + '.jsonl'))
title = ''
if transcript and os.path.exists(transcript):
    with open(transcript, encoding='utf-8', errors='ignore') as f:
        for line in f:
            if '"custom-title"' in line:
                try:
                    title = json.loads(line).get('customTitle') or title
                except ValueError:
                    pass


def note(name):
    p = os.path.join(SESSION_DIR, name + '.md')
    if not os.path.exists(p):
        return ''
    with open(p, encoding='utf-8') as f:
        return f.read()


def aliases():
    m = re.search(r'^### 명단\n(.*?)(?=^#)', note('세션 운영'), re.S | re.M)
    out = {}
    for line in (m.group(1) if m else '').splitlines():
        cells = [c.strip() for c in line.strip().strip('|').split('|')]
        if len(cells) >= 3 and cells[2].startswith('[['):
            for alt in cells[1].split(','):
                if alt.strip():
                    out[alt.strip()] = cells[0]
    return out


title = aliases().get(title, title)
roles = sorted(f[:-3] for f in os.listdir(SESSION_DIR) if f.endswith(' 세션.md')) if os.path.isdir(SESSION_DIR) else []
role_note = title.replace('/', '') + ' 세션' if title else ''
parts = []
if role_note and role_note in roles:
    parts.append(f'이 세션의 제목은 「{title}」 이다. 너는 {title} 세션이다. 아래 세션 운영과 「{role_note}」 낱장이 이 역할의 정본이다. 역할을 메모리에 적지 않는다.')
    parts.append(note(role_note))
elif title:
    parts.append(f'이 세션의 제목 「{title}」 에 맞는 역할 낱장이 없다. 사용자가 역할을 정하면 아래 세션 운영의 새 역할 절차대로 낱장을 만든다. 메모리에 역할을 적지 않는다. 있는 역할: ' + ', '.join(roles))
else:
    parts.append('이 세션은 아직 제목이 없다. 사용자가 역할을 정하면 아래 세션 운영의 명단에서 역할 낱장을 연다. 메모리에 역할을 적지 않는다.')
parts.append(note('세션 운영'))
text = '\n\n'.join(p for p in parts if p)
sys.stdout.buffer.write(json.dumps({'hookSpecificOutput': {'hookEventName': 'SessionStart', 'additionalContext': text}}, ensure_ascii=False).encode('utf-8'))
