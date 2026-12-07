import json, os, subprocess, sys

data = json.loads(sys.stdin.buffer.read().decode('utf-8') or '{}')
path = (data.get('tool_input') or {}).get('file_path') or ''
norm = os.path.abspath(path).replace('\\', '/').lower()
watch = ('/.claude/projects/c--jinhyeong-project-unity-cutedragon/memory/', '/jinhyeong_project/unity_cutedragon/claude.md', '/jinhyeong_project/unity_cutedragon/agents.md', '/jinhyeong_project/unity_cutedragon/.claude/agents/')
if not path or not any(w in norm for w in watch + ('/10 프로젝트/dragongirls/',)) or not norm.endswith('.md'):
    sys.exit(0)
root = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
gate = os.path.join(root, '_DataExporter', '내부', '게이트', '보관함링크검사.py')
r = subprocess.run([sys.executable, '-X', 'utf8', gate, '--only', path], capture_output=True)
if r.returncode == 2:
    sys.stderr.buffer.write('보관함 링크 게이트가 방금 고친 파일에서 오류를 찾았다. 이번 회차에 고친다.\n'.encode('utf-8') + r.stderr)
    sys.exit(2)
sys.exit(0)
