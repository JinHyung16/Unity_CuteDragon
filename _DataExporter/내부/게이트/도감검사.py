# -*- coding: utf-8 -*-
import ast
import os
import re
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import 도감굽기 as bake

ENEMY_ART = re.compile(r'^(Normal|Elite|Boss|Supply)_')


def template(html, page):
    m = re.search(r'<template id="' + page + r'">(.*?)</template>', html, re.S)
    return m.group(1) if m else ''


def section(text, sec):
    ls = text.split('\n')
    if not sec:
        k = next((i for i, l in enumerate(ls) if i > 0 and l.startswith('---')), -1)
        return '\n'.join(ls[k + 1:]).strip()
    deep = sec.startswith('###')
    name = re.sub(r'^### ', '', sec)
    i = next((i for i, l in enumerate(ls) if l.startswith(('### ' if deep else '## ') + name)), -1)
    if i < 0:
        return ''
    stop = re.compile(r'^#{2,3} ' if deep else r'^## ')
    j = i + 1
    while j < len(ls) and not stop.match(ls[j]):
        j += 1
    return '\n'.join(ls[i + 1:j]).strip()


def check(data=None):
    errors = []
    with open(bake.PAGE, encoding='utf-8') as f:
        html = f.read()
    md = data['md'] if data else bake.md_files()
    elpis = data['elpis'] if data else bake.load('ElpisData.json')
    art = [a[0] for a in (data['art'] if data else bake.art_files())]

    chars = template(html, 'page-chars')
    keys = set(elpis[0]) if elpis else set()
    for field in sorted(set(re.findall(r'\br\.([A-Z]\w*)', chars))):
        if field not in keys:
            errors.append('엘피스 도감이 ElpisData 의 ' + field + ' 를 읽는데 JSON 에 그 컬럼이 없다')
    if not elpis:
        errors.append('ElpisData 가 비어 있어 엘피스 도감이 0명이다')
    for e in elpis:
        if md.get('기획/엘피스/엘피스 목록/' + e['Name'] + '.md') is None:
            errors.append('캐릭터 ' + e['Name'] + ' 의 기획서 낱장이 없다')
        for k in ('IllustrationPath', 'UpperBodyIllustrationPath', 'CutinIllustrationPath'):
            base = (e.get(k) or '').split('/')[-1].lower() + '.png'
            if not any(a.lower().endswith('/' + base) or a.lower() == base for a in art):
                errors.append('캐릭터 ' + e['Name'] + ' 의 ' + k + ' 그림 ' + base + ' 이 _Art 에 없다')

    mon = template(html, 'page-mon')
    m = re.search(r'const E=\[(.*?)\]\.map\(', mon, re.S)
    rows = ast.literal_eval('[' + m.group(1) + ']') if m else []
    if not rows:
        errors.append('몬스터 도감 목록 E 를 html 에서 못 읽었다')
    used = set()
    for r in rows:
        name, dirs, file, sec = r[1], r[2], r[3], r[4]
        used.update(dirs)
        text = md.get('기획/몬스터/' + file)
        if text is None:
            errors.append('몬스터 ' + name + ' 의 기획서 ' + file + ' 이 없다')
        elif not section(text, sec):
            errors.append('몬스터 ' + name + ' 의 기획서 절 「' + sec + '」 이 ' + file + ' 에 없거나 비었다')
        for d in dirs:
            if not any(a.startswith('Enemy/' + d + '/') for a in art):
                errors.append('몬스터 ' + name + ' 의 그림 폴더 Enemy/' + d + ' 가 _Art 에 없다')
    enemy_root = os.path.join(bake.ART, 'Enemy')
    for d in sorted(os.listdir(enemy_root)):
        if ENEMY_ART.match(d) and os.path.isdir(os.path.join(enemy_root, d)) and d not in used:
            errors.append('그림 폴더 Enemy/' + d + ' 가 몬스터 도감 목록에 없다')
    return errors


if __name__ == '__main__':
    errs = check()
    for e in errs:
        print('도감 검사 실패:', e)
    print('도감 검사 오류', len(errs))
    sys.exit(1 if errs else 0)
