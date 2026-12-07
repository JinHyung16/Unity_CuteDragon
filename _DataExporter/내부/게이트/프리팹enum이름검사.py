import glob
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
ENUM_FILES = ['Assets/Scripts/DataLoader/GameEnum.cs', 'Assets/Scripts/Localization/LocalKey.cs']
FIELD = re.compile(r'SearchableEnum\(typeof\((\w+)\)\)\][^;]*?\bstring(?:\[\])?\s+(\w+)\s*[;=]')


def read(path):
    with open(path, encoding='utf-8', errors='ignore') as f:
        return f.read()


def enum_names():
    names = {}
    for rel in ENUM_FILES:
        source = re.sub(r'//.*', '', read(os.path.join(ROOT, rel)))
        for m in re.finditer(r'enum (\w+)\s*\{(.*?)\}', source, re.S):
            names[m.group(1)] = set(re.findall(r'^\s*(\w+)\s*(?:=[^,\n]*)?,?\s*$', m.group(2), re.M))
    return names


def script_fields():
    fields = {}
    for path in glob.glob(os.path.join(ROOT, 'Assets/Scripts/**/*.cs'), recursive=True):
        found = FIELD.findall(read(path))
        if not found:
            continue
        guid = re.search(r'^guid: (\w+)', read(path + '.meta'), re.M).group(1)
        fields[guid] = {name: enum for enum, name in found}
    return fields


def main():
    sys.stdout.reconfigure(encoding='utf-8')
    names = enum_names()
    fields = script_fields()
    errors = []
    for ext in ('prefab', 'unity', 'asset'):
        for path in glob.glob(os.path.join(ROOT, 'Assets/**/*.' + ext), recursive=True):
            text = read(path)
            if not any(g in text for g in fields):
                continue
            current = None
            in_list = None
            for no, line in enumerate(text.split('\n'), 1):
                line = line.rstrip('\r')
                if line.startswith('--- '):
                    current = None
                guid = re.search(r'm_Script: \{fileID: \d+, guid: (\w+)', line)
                if guid:
                    current = fields.get(guid.group(1))
                if current is None:
                    continue
                item = re.match(r'^(\s*)- (\w+)$', line)
                if in_list and item and item.group(1) == in_list[0]:
                    values = [item.group(2)]
                    enum = in_list[1]
                else:
                    in_list = None
                    m = re.match(r'^(\s*)(\w+):\s?(.*)$', line)
                    if not m or m.group(2) not in current:
                        continue
                    enum = current[m.group(2)]
                    if m.group(3) == '':
                        in_list = (m.group(1), enum)
                        continue
                    values = [] if m.group(3) == '[]' else [m.group(3)]
                for value in values:
                    if value not in names.get(enum, ()):
                        errors.append(f'{os.path.relpath(path, ROOT)}:{no} {enum} 에 없는 이름 {value}')
    for e in errors:
        print(e)
    print(f'프리팹 enum 이름 검사: 오류 {len(errors)}')
    return 1 if errors else 0


if __name__ == '__main__':
    sys.exit(main())
