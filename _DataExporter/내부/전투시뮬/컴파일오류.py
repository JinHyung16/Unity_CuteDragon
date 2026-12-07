import re, subprocess, sys
out = subprocess.run(['dotnet', 'build', '--no-restore'], capture_output=True, text=True, encoding='utf8', errors='replace').stdout
skip = sys.argv[1:]
seen = set()
for l in out.splitlines():
    m = re.match(r'.*?(?:Scripts|Packages|전투시뮬)[\\/](.*?)\((\d+),\d+\): error (CS\d+): (.*?) \[', l)
    if not m:
        continue
    f, ln, c, msg = m.groups()
    if any(s in msg for s in skip):
        continue
    k = (f, ln, msg)
    if k in seen:
        continue
    seen.add(k)
    print(f, ln, c, msg[:110])
print(len(seen), 'unique')
