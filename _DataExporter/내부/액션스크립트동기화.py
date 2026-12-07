# -*- coding: utf-8 -*-
"""기획이 만지는 .js 원본을 Assets 아래 .txt 사본으로 맞춘다.

없는 것은 만들고, 달라진 것은 덮고, 원본에서 사라진 것은 지운다.
"""

import io
import os
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SOURCE = os.path.join(ROOT, '_DataExporter', 'ActionScript', 'Design')
TARGET = os.path.join(ROOT, 'Assets', 'GameData', 'ActionScripts')

SOURCE_EXTENSION = '.js'
TARGET_EXTENSION = '.txt'


def is_reparse_point(path):
    if not os.path.isdir(path):
        return False
    try:
        return bool(os.lstat(path).st_file_attributes & 0x400)
    except AttributeError:
        return os.path.islink(path)


def source_files():
    found = {}
    for folder, _, names in os.walk(SOURCE):
        for name in names:
            if not name.endswith(SOURCE_EXTENSION):
                continue
            full = os.path.join(folder, name)
            relative = os.path.relpath(full, SOURCE)
            found[relative[:-len(SOURCE_EXTENSION)]] = full
    return found


def target_files():
    found = {}
    if not os.path.isdir(TARGET):
        return found
    for folder, _, names in os.walk(TARGET):
        for name in names:
            if not name.endswith(TARGET_EXTENSION):
                continue
            full = os.path.join(folder, name)
            relative = os.path.relpath(full, TARGET)
            found[relative[:-len(TARGET_EXTENSION)]] = full
    return found


def read_bytes(path):
    with io.open(path, 'rb') as handle:
        return handle.read()


def write_bytes(path, data):
    folder = os.path.dirname(path)
    if not os.path.isdir(folder):
        os.makedirs(folder)
    with io.open(path, 'wb') as handle:
        handle.write(data)


def remove_with_meta(path):
    os.remove(path)
    meta = path + '.meta'
    if os.path.isfile(meta):
        os.remove(meta)


def prune_empty_folders():
    removed = 0
    for folder, _, _ in sorted(os.walk(TARGET), key=lambda item: -len(item[0])):
        if folder == TARGET:
            continue
        leftovers = [n for n in os.listdir(folder) if not n.endswith('.meta')]
        if leftovers:
            continue
        for name in os.listdir(folder):
            os.remove(os.path.join(folder, name))
        os.rmdir(folder)
        meta = folder + '.meta'
        if os.path.isfile(meta):
            os.remove(meta)
        removed += 1
    return removed


def main():
    if not os.path.isdir(SOURCE):
        print('[오류] 원본 폴더가 없다: ' + SOURCE)
        return 1

    if is_reparse_point(TARGET):
        print('[오류] ' + TARGET + ' 이 아직 정션이다.')
        print('       이대로 돌리면 기획 원본 폴더에 덮어쓴다. 정션을 먼저 지워라:')
        print('       rmdir "' + TARGET + '"')
        return 1

    sources = source_files()
    targets = target_files()

    made = 0
    updated = 0
    for key, source_path in sorted(sources.items()):
        target_path = os.path.join(TARGET, key + TARGET_EXTENSION)
        data = read_bytes(source_path)
        if key not in targets:
            write_bytes(target_path, data)
            made += 1
            continue
        if read_bytes(target_path) != data:
            write_bytes(target_path, data)
            updated += 1

    deleted = 0
    for key, target_path in sorted(targets.items()):
        if key in sources:
            continue
        remove_with_meta(target_path)
        deleted += 1

    folders = prune_empty_folders()

    print('원본 %d장 · 생성 %d · 갱신 %d · 삭제 %d · 빈 폴더 정리 %d'
          % (len(sources), made, updated, deleted, folders))
    print('사본 자리: ' + TARGET)
    return 0


if __name__ == '__main__':
    sys.exit(main())
